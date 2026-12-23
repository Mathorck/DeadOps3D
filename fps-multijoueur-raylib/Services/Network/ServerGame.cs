namespace DeadOpsArcade3D.Services.Network;

using System.Net;
using System.Net.Sockets;
using DeadOpsArcade3D.Services.Settings;

/// <summary>What the server knows: the players and their scores. Can be used from any thread</summary>
internal sealed class ServerGame
{
    private const int DATAGRAM_TIMEOUT_MS = 1000;

    private readonly Dictionary<int, ServerPlayer> _players = new(); // also the lock of everything in this class
    private readonly Dictionary<ulong, ServerPlayer> _tokens = new();
    private readonly byte[] _snapshot = new byte[MovementFormat.MAX_SNAPSHOT_SIZE]; // used again for each one
    private int _lastId;
    private int _sequence;

    /// <summary>Number of connected players</summary>
    public int PlayerCount
    {
        get
        {
            lock (_players) return _players.Count;
        }
    }

    /// <summary>Adds a player, who enters the game later with a message</summary>
    public ServerPlayer Add(Connection connection)
    {
        lock (_players)
        {
            ServerPlayer player = new(NextId(), connection);
            _players[player.Id] = player;
            _tokens[player.Token] = player;
            return player;
        }
    }

    /// <summary>Removes a player who has left</summary>
    public void Remove(ServerPlayer player)
    {
        lock (_players)
        {
            _players.Remove(player.Id);
            _tokens.Remove(player.Token);
            if (player.HasJoined) SendToOthers(player, ServerMessage.Left(player.Id));
        }
    }

    /// <summary>Applies a message of the main connection of a player. What is not valid is ignored</summary>
    public void Receive(ServerPlayer player, Message message)
    {
        if (message.Data != null)
        {
            lock (_players) ApplyMove(player, message.Data);
            return;
        }
        if (ClientMessage.Split(message.Text!) is not { } fields) return;
        lock (_players)
        {
            switch (fields[0])
            {
                case ClientMessage.JOIN when !player.HasJoined && fields.Length == 3 && int.TryParse(fields[2], out int skin):
                    Join(player, fields[1], skin);
                    break;
                case ClientMessage.FIRE when player.HasJoined && fields.Length == 7 && ClientMessage.AreNumbers(fields.AsSpan(1)):
                    SendToOthers(player, ServerMessage.Fire(player.Id, fields.AsSpan(1)));
                    break;
                case ClientMessage.DEATH when player.HasJoined && fields.Length == 2 && int.TryParse(fields[1], out int killerId):
                    CountKill(killerId, player);
                    break;
            }
        }
    }

    /// <summary>Applies a datagram: the token of a player, then its move</summary>
    public void ReceiveDatagram(ReadOnlySpan<byte> datagram, IPEndPoint sender)
    {
        if (!MovementFormat.TryReadToken(datagram, out ulong token)) return;
        lock (_players)
        {
            if (!_tokens.TryGetValue(token, out ServerPlayer? player) || !ApplyMove(player, datagram[MovementFormat.TOKEN_SIZE..])) return;
            player.Address = sender;
            player.LastDatagram = Environment.TickCount64;
        }
    }

    /// <summary>Sends every player the states of all the others</summary>
    /// <param name="udp">Null if the server only uses TCP</param>
    public void SendSnapshots(UdpClient? udp)
    {
        lock (_players)
        {
            _sequence++;
            long oldest = Environment.TickCount64 - DATAGRAM_TIMEOUT_MS;
            foreach (ServerPlayer player in _players.Values)
            {
                bool usesUdp = udp != null && player.Address != null && player.LastDatagram > oldest;
                // A player who is too slow skips this one. Also sent to those who are still loading, so they know that the server is there
                bool usesMain = (!usesUdp || !player.Hears) && player.Output.IsEmpty;
                if (usesUdp || usesMain) SendSnapshot(player, usesUdp ? udp : null, usesMain);
            }
        }
    }

    private void Join(ServerPlayer player, string nickname, int skin)
    {
        player.HasJoined = true;
        player.Nickname = nickname.Length > NicknameService.MAX_LENGTH ? nickname[..NicknameService.MAX_LENGTH] : nickname;
        player.Skin = skin;

        player.Output.Add(new Message(ServerMessage.Welcome(player.Id, player.Token)));
        foreach (ServerPlayer other in _players.Values)
            if (other.HasJoined && other != player)
                player.Output.Add(new Message(Describe(other)));
        SendToOthers(player, Describe(player));
    }

    private void CountKill(int killerId, ServerPlayer victim)
    {
        if (killerId == victim.Id || !_players.TryGetValue(killerId, out ServerPlayer? killer) || !killer.HasJoined) return;
        string message = ServerMessage.Kill(killer.Id, victim.Id, ++killer.Kills, ++victim.Deaths);
        SendToOthers(victim, message);
        victim.Output.Add(new Message(message));
    }

    /// <summary>The number must fit in a snapshot. It is used again after 65535 connections, except if its player is still there</summary>
    private int NextId()
    {
        do _lastId = _lastId % MovementFormat.MAX_ID + 1;
        while (_players.ContainsKey(_lastId));
        return _lastId;
    }

    /// <returns>False if this is not a valid move. An old one is valid, but changes nothing</returns>
    private static bool ApplyMove(ServerPlayer player, ReadOnlySpan<byte> move)
    {
        if (!player.HasJoined || !MovementFormat.TryReadMove(move, out int sequence, out bool hears, out ReadOnlySpan<byte> state)) return false;
        if (sequence <= player.Sequence) return true;

        player.Sequence = sequence;
        player.Hears = hears;
        state.CopyTo(player.State);
        return true;
    }

    private void SendToOthers(ServerPlayer player, string message)
    {
        foreach (ServerPlayer other in _players.Values)
            if (other.HasJoined && other != player)
                other.Output.Add(new Message(message));
    }

    private static string Describe(ServerPlayer player)
    {
        return ServerMessage.Joined(player.Id, player.Nickname, player.Skin, player.Kills, player.Deaths);
    }

    /// <summary>Several small messages rather than a big one: each contains different players</summary>
    private void SendSnapshot(ServerPlayer player, UdpClient? udp, bool usesMain)
    {
        int start = MovementFormat.WriteSnapshot(_snapshot, _sequence), size = start;
        foreach (ServerPlayer other in _players.Values)
        {
            if (other == player || other.Sequence == 0) continue;
            if (size + MovementFormat.ENTRY_SIZE > _snapshot.Length)
            {
                Send(player, udp, usesMain, _snapshot.AsSpan(0, size));
                size = start;
            }
            size += MovementFormat.WriteEntry(_snapshot.AsSpan(size), other.Id, other.State);
        }
        Send(player, udp, usesMain, _snapshot.AsSpan(0, size));
    }

    private static void Send(ServerPlayer player, UdpClient? udp, bool usesMain, ReadOnlySpan<byte> snapshot)
    {
        if (usesMain) player.Output.Add(new Message(snapshot.ToArray()));
        try
        {
            udp?.Send(snapshot, player.Address);
        }
        catch (SocketException)
        {
            // This player cannot be reached by UDP for now: TCP takes over
        }
    }
}
