namespace DeadOpsArcade3D.Services.Network;

using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using DeadOpsArcade3D.Helpers;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Entities;

/// <summary>
///     What the PC and web versions have in common: the messages. The events must all arrive, in order, so they use the main
///     connection (TCP or WebSocket). The states quickly become useless: they use datagrams (UDP) when it is possible
/// </summary>
public abstract class ClientServiceBase : IClientService
{
    // The server sends 30 messages per second: such a silence means that its PC is off or unplugged, or that its game is too old
    private const int SILENCE_TIMEOUT_MS = 5000;

    // Without a datagram for that long, the states also use the main connection
    private const int DATAGRAM_TIMEOUT_MS = 1000;

    // Send is called 30 times per second: such a pause means that the game was loading or frozen
    private const int PAUSE_MS = 1000;

    // The PC version receives in other threads: this queue is also the lock of the fields below
    private readonly Queue<IServerMessage> _received = new();
    private readonly Dictionary<int, int> _sequences = new(); // of the last state of each player
    private ulong? _token;
    private long _lastMessage, _lastDatagram;

    // Only used by the game
    private SendQueue? _output;
    private readonly byte[] _move = new byte[MovementFormat.TOKEN_SIZE + MovementFormat.MOVE_SIZE]; // used again for each one
    private int _sequence;
    private long _lastSend;

    /// <inheritdoc />
    public abstract bool IsConnected { get; }

    /// <inheritdoc />
    public abstract Task<bool> Connect(string host, int port);

    /// <inheritdoc />
    public abstract void Disconnect();

    /// <inheritdoc />
    public bool TryReceive([NotNullWhen(true)] out IServerMessage? message)
    {
        lock (_received) return _received.TryDequeue(out message);
    }

    /// <inheritdoc />
    public void Join(LocalPlayer player)
    {
        SendEvent(ClientMessage.Join(player));
    }

    /// <inheritdoc />
    public void Fire(Vector3 eye, Vector3 direction)
    {
        SendEvent(ClientMessage.Fire(eye, direction));
    }

    /// <inheritdoc />
    public void ReportDeath(int killerId)
    {
        SendEvent(ClientMessage.Death(killerId));
    }

    /// <inheritdoc />
    public void Send(LocalPlayer player)
    {
        if (!IsConnected || _output == null) return;

        long now = Environment.TickCount64;
        ulong? token;
        bool isSilent, hears;
        lock (_received)
        {
            if (now - _lastSend > PAUSE_MS) _lastMessage = now; // a browser could not receive anything during this time
            isSilent = now - _lastMessage > SILENCE_TIMEOUT_MS;
            hears = now - _lastDatagram < DATAGRAM_TIMEOUT_MS;
            token = _token;
        }
        _lastSend = now;
        if (isSilent)
        {
            LogHelper.Warning("The server does not answer any more");
            Disconnect();
            return;
        }

        Span<byte> move = _move.AsSpan(MovementFormat.TOKEN_SIZE);
        MovementFormat.WriteMove(move, player, ++_sequence, hears);
        if (token != null)
        {
            MovementFormat.WriteToken(_move, token.Value);
            SendDatagram(_move);
        }
        if (!hears && _output.IsEmpty) _output.Add(new Message(move.ToArray())); // if the network is slow, skips this one
    }

    /// <summary>Forgets the previous game. Call it once connected, before the first Receive</summary>
    /// <param name="send">Sends one message on the main connection</param>
    /// <param name="close">Closes this connection</param>
    protected void Open(Func<Message, Task> send, Action close)
    {
        long now = Environment.TickCount64;
        lock (_received)
        {
            _received.Clear();
            _sequences.Clear();
            _token = null;
            _lastMessage = now;
            _lastDatagram = now - DATAGRAM_TIMEOUT_MS;
        }
        _sequence = 0;
        _lastSend = now;
        _output = new SendQueue(send, close);
    }

    /// <summary>Sends a message that can be lost. Does nothing in a browser, which has no datagrams</summary>
    protected virtual void SendDatagram(ReadOnlySpan<byte> datagram)
    {
    }

    /// <summary>Call it for each message of the main connection, from any thread. What is not valid is ignored</summary>
    protected void Receive(Message message)
    {
        Receive(message.Data != null ? MovementFormat.ReadSnapshot(message.Data) : ServerMessage.Read(message.Text!), false);
    }

    /// <summary>Call it for each datagram of the server, from any thread. What is not valid is ignored</summary>
    protected void ReceiveDatagram(ReadOnlySpan<byte> datagram)
    {
        Receive(MovementFormat.ReadSnapshot(datagram), true);
    }

    private void Receive(IServerMessage? message, bool isDatagram)
    {
        if (message == null) return;

        lock (_received)
        {
            _lastMessage = Environment.TickCount64;
            if (isDatagram) _lastDatagram = _lastMessage;
            if (message is DtoWelcome welcome) _token = welcome.Token;
            if (message is DtoPlayerLeft left) _sequences.Remove(left.Id);
            if (message is DtoSnapshot { States.Length: > 0 } snapshot)
            {
                message = RemoveOldStates(snapshot);
                if (message == null) return;
            }
            _received.Enqueue(message);
        }
    }

    /// <summary>The same snapshot can arrive by both ways, and datagrams can arrive in the wrong order</summary>
    /// <returns>Null if nothing is left</returns>
    private DtoSnapshot? RemoveOldStates(DtoSnapshot snapshot)
    {
        DtoPlayerState[] states = snapshot.States.Where(state => _sequences.GetValueOrDefault(state.Id) < snapshot.Sequence).ToArray();
        foreach (DtoPlayerState state in states) _sequences[state.Id] = snapshot.Sequence;
        return states.Length == 0 ? null : new DtoSnapshot(snapshot.Sequence, states);
    }

    private void SendEvent(string message)
    {
        if (IsConnected) _output?.Add(new Message(message));
    }
}
