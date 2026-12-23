namespace DeadOpsArcade3D.Services.Network;

using System.Net;
using System.Net.Sockets;
using System.Text;
using DeadOpsArcade3D.Services.Settings;

/// <summary>What the server knows: the players and their scores. Can be used from any thread</summary>
internal sealed class ServerGame
{
    private const int DATAGRAM_TIMEOUT_MS = 1000;

    // A bigger datagram would be cut by the network, and lost if a single piece is lost
    private const int MAX_DATAGRAM_SIZE = 1200;

    private readonly Dictionary<int, ServerPlayer> _players = new(); // also the lock of everything in this class
    private readonly Dictionary<string, ServerPlayer> _tokens = new();
    private int _playerCounter;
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
            ServerPlayer player = new(++_playerCounter, connection);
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
    public void Receive(ServerPlayer player, string message)
    {
        if (ClientMessage.Split(message) is not { } fields) return;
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
                case ClientMessage.STATE:
                    ApplyState(player, fields);
                    break;
            }
        }
    }

    /// <summary>Applies a datagram: the token of a player, then its state</summary>
    public void ReceiveDatagram(string message, IPEndPoint sender)
    {
        int comma = message.IndexOf(',');
        if (comma < 0 || ClientMessage.Split(message[(comma + 1)..]) is not { } fields) return;
        lock (_players)
        {
            if (!_tokens.TryGetValue(message[..comma], out ServerPlayer? player) || !ApplyState(player, fields)) return;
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
            string start = ServerMessage.Snapshot(++_sequence);
            long oldest = Environment.TickCount64 - DATAGRAM_TIMEOUT_MS;
            foreach (ServerPlayer player in _players.Values)
            {
                IEnumerable<string> states = _players.Values.Where(other => other != player && other.State != null).Select(other => other.State!);
                bool usesUdp = udp != null && player.Address != null && player.LastDatagram > oldest;
                if (usesUdp) SendDatagrams(udp!, player.Address!, start, states);
                // A player who is too slow skips this one. Also sent to those who are still loading, so they know that the server is there
                if ((!usesUdp || !player.Hears) && player.Output.IsEmpty) player.Output.Add(start + string.Concat(states));
            }
        }
    }

    private void Join(ServerPlayer player, string nickname, int skin)
    {
        player.HasJoined = true;
        player.Nickname = nickname.Length > NicknameService.MAX_LENGTH ? nickname[..NicknameService.MAX_LENGTH] : nickname;
        player.Skin = skin;

        player.Output.Add(ServerMessage.Welcome(player.Id, player.Token));
        foreach (ServerPlayer other in _players.Values)
            if (other.HasJoined && other != player)
                player.Output.Add(Describe(other));
        SendToOthers(player, Describe(player));
    }

    private void CountKill(int killerId, ServerPlayer victim)
    {
        if (killerId == victim.Id || !_players.TryGetValue(killerId, out ServerPlayer? killer) || !killer.HasJoined) return;
        string message = ServerMessage.Kill(killer.Id, victim.Id, ++killer.Kills, ++victim.Deaths);
        SendToOthers(victim, message);
        victim.Output.Add(message);
    }

    /// <summary>S,seq,hears,x,y,z,dx,dy,dz,anim,frame,feet</summary>
    /// <returns>False if this is not a valid state. An old one is valid, but changes nothing</returns>
    private static bool ApplyState(ServerPlayer player, string[] fields)
    {
        const int FIRST = 3; // position of x
        if (!player.HasJoined || fields.Length != 12 || fields[0] != ClientMessage.STATE || !int.TryParse(fields[1], out int sequence) ||
            !ClientMessage.AreNumbers(fields.AsSpan(FIRST))) return false;
        if (sequence <= player.Sequence) return true;

        player.Sequence = sequence;
        player.Hears = fields[2] == "1";
        player.State = ServerMessage.State(player.Id, fields.AsSpan(FIRST));
        return true;
    }

    private void SendToOthers(ServerPlayer player, string message)
    {
        foreach (ServerPlayer other in _players.Values)
            if (other.HasJoined && other != player)
                other.Output.Add(message);
    }

    private static string Describe(ServerPlayer player)
    {
        return ServerMessage.Joined(player.Id, player.Nickname, player.Skin, player.Kills, player.Deaths);
    }

    /// <summary>Several small datagrams rather than a big one: each contains different players</summary>
    private static void SendDatagrams(UdpClient udp, IPEndPoint address, string start, IEnumerable<string> states)
    {
        StringBuilder message = new(start);
        foreach (string state in states)
        {
            if (message.Length > start.Length && message.Length + state.Length > MAX_DATAGRAM_SIZE)
            {
                SendDatagram(udp, address, message.ToString());
                message.Clear().Append(start);
            }
            message.Append(state);
        }
        SendDatagram(udp, address, message.ToString());
    }

    private static void SendDatagram(UdpClient udp, IPEndPoint address, string message)
    {
        try
        {
            udp.Send(Encoding.UTF8.GetBytes(message), address);
        }
        catch (SocketException)
        {
            // This player cannot be reached by UDP for now: TCP takes over
        }
    }
}
