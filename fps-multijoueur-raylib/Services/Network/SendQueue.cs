namespace DeadOpsArcade3D.Services.Network;

using System.Net.Sockets;
using System.Net.WebSockets;

/// <summary>
///     Messages waiting to be sent on a connection, one after the other and in order. Never blocks and never loses a message:
///     if the other side does not read them any more, the connection is closed. Uses no thread, a browser has only one
/// </summary>
internal sealed class SendQueue
{
    private const int MAX_MESSAGES = 1000;

    // The system keeps some data itself: a message only waits that long if nobody reads
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);

    private readonly Queue<Message> _waiting = new(); // also the lock of the two booleans
    private readonly Func<Message, Task> _send;
    private readonly Action _close;
    private bool _isSending;
    private bool _isClosed;

    /// <summary>Creates an empty queue</summary>
    /// <param name="send">Sends one message</param>
    /// <param name="close">Closes the connection, called if sending fails</param>
    public SendQueue(Func<Message, Task> send, Action close)
    {
        _send = send;
        _close = close;
    }

    /// <summary>True if everything is sent</summary>
    public bool IsEmpty
    {
        get
        {
            lock (_waiting) return !_isSending;
        }
    }

    /// <summary>Sends a message after the previous ones</summary>
    public void Add(Message message)
    {
        lock (_waiting)
        {
            if (_isClosed) return;
            _isClosed = _waiting.Count >= MAX_MESSAGES;
            if (!_isClosed)
            {
                _waiting.Enqueue(message);
                if (_isSending) return;
                _isSending = true;
            }
        }
        if (_isClosed) _close();
        else _ = SendAll();
    }

    private async Task SendAll()
    {
        try
        {
            while (true)
            {
                Message message;
                lock (_waiting)
                {
                    _isSending = _waiting.TryDequeue(out message);
                    if (!_isSending) return;
                }
                await _send(message).WaitAsync(_timeout);
            }
        }
        catch (Exception e) when (e is IOException or SocketException or WebSocketException or InvalidOperationException or OperationCanceledException or TimeoutException)
        {
            lock (_waiting) _isClosed = true;
            _close();
        }
    }
}
