namespace DeadOpsArcade3D.Services.Network;

using System.Diagnostics.CodeAnalysis;
using System.Net.WebSockets;
using System.Text;
using DeadOpsArcade3D.Helpers;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Entities;

/// <summary>Connection of the web version to the PC that hosts the game. Never uses a thread: a browser has only one</summary>
public class WebClientService : IClientService
{
    // The browser first asks the player for the permission to reach the local network
    private static readonly TimeSpan _connectionTimeout = TimeSpan.FromSeconds(60);

    // The server sends 30 messages per second: such a silence means that its PC is off or unplugged
    private static readonly TimeSpan _silenceTimeout = TimeSpan.FromSeconds(5);

    private readonly Queue<DtoPlayerState[]> _received = new();
    private ClientWebSocket? _socket; // null if not connected
    private Task _sending = Task.CompletedTask;
    private bool _sendFire;
    private long _lastMessage;

    /// <inheritdoc />
    public bool IsConnected => _socket != null;

    /// <inheritdoc />
    public async Task<bool> Connect(string host, int port)
    {
        Disconnect();
        LogHelper.Warning("Starting client ...");
        ClientWebSocket socket = new();
        try
        {
            using CancellationTokenSource timeout = new(_connectionTimeout);
            await socket.ConnectAsync(new Uri($"ws://{host}:{port}/"), timeout.Token);
        }
        catch (Exception e) when (e is WebSocketException or UriFormatException or OperationCanceledException)
        {
            socket.Dispose();
            LogHelper.Error($"Failed to connect: {e.GetType().Name}"); // the message contains the IP address
            return false;
        }
        LogHelper.Success("Connected to the server");
        _received.Clear(); // nothing must be left from the previous game
        _sendFire = false;
        _sending = Task.CompletedTask;
        _lastMessage = Environment.TickCount64;
        _socket = socket;
        _ = Receive(socket);
        return true;
    }

    /// <inheritdoc />
    public void Disconnect()
    {
        _socket?.Dispose(); // also stops Receive
        _socket = null;
    }

    /// <inheritdoc />
    public bool TryReceive([NotNullWhen(true)] out DtoPlayerState[]? states)
    {
        lock (_received) return _received.TryDequeue(out states);
    }

    /// <inheritdoc />
    public void Fire()
    {
        _sendFire = true;
    }

    /// <inheritdoc />
    public void Send(LocalPlayer player)
    {
        if (_socket is not { } socket) return;
        if (_sending.IsFaulted || Environment.TickCount64 - Volatile.Read(ref _lastMessage) > _silenceTimeout.TotalMilliseconds)
        {
            Disconnect();
            return;
        }
        if (!_sending.IsCompleted) return; // the network is slow: skips this message, but a shot is kept for the next one

        _sending = SendText(socket, PlayerMessage.Write(player, _sendFire));
        _sendFire = false;
    }

    private static async Task SendText(ClientWebSocket socket, string message)
    {
        await socket.SendAsync(Encoding.UTF8.GetBytes(message), WebSocketMessageType.Text, true, CancellationToken.None);
    }

    private async Task Receive(ClientWebSocket socket)
    {
        byte[] buffer = new byte[16 * 1024];
        try
        {
            int size = 0;
            while (true)
            {
                if (size == buffer.Length) Array.Resize(ref buffer, buffer.Length * 2);
                WebSocketReceiveResult result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer, size, buffer.Length - size), CancellationToken.None);
                if (result.MessageType == WebSocketMessageType.Close) break;
                size += result.Count;
                if (!result.EndOfMessage) continue;
                Volatile.Write(ref _lastMessage, Environment.TickCount64);
                lock (_received) _received.Enqueue(PlayerMessage.Read(Encoding.UTF8.GetString(buffer, 0, size)));
                size = 0;
            }
        }
        catch (Exception e) when (e is WebSocketException or ObjectDisposedException or OperationCanceledException or InvalidOperationException)
        {
        }
        LogHelper.Warning("Disconnected from the server");
        if (_socket == socket) _socket = null; // unless another connection has replaced this one
    }
}
