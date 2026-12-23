namespace DeadOpsArcade3D.Services.Network;

using System.Net.WebSockets;
using System.Text;
using DeadOpsArcade3D.Helpers;
using DeadOpsArcade3D.Models.Settings;

/// <summary>Connection by WebSocket: the web version, and the PC version on the online server. Never uses a thread: a browser has only one</summary>
public class WebClientService : ClientServiceBase
{
    // The browser first asks the player for the permission to reach the local network
    private static readonly TimeSpan _connectionTimeout = TimeSpan.FromSeconds(60);

    private ClientWebSocket? _socket; // null if not connected

    /// <inheritdoc />
    public override bool IsConnected => _socket != null;

    /// <inheritdoc />
    public override async Task<bool> Connect(string host, int port)
    {
        Disconnect();
        LogHelper.Warning("Starting client ...");
        ClientWebSocket socket = new();
        try
        {
            using CancellationTokenSource timeout = new(_connectionTimeout);
            await socket.ConnectAsync(GetAddress(host, port), timeout.Token);
        }
        catch (Exception e) when (e is WebSocketException or UriFormatException or OperationCanceledException)
        {
            socket.Dispose();
            LogHelper.Error($"Failed to connect: {e.GetType().Name}"); // the message contains the IP address
            return false;
        }
        LogHelper.Success("Connected to the server");
        Open(message => message.Data != null
            ? socket.SendAsync(message.Data, WebSocketMessageType.Binary, true, CancellationToken.None)
            : socket.SendAsync(Encoding.UTF8.GetBytes(message.Text!), WebSocketMessageType.Text, true, CancellationToken.None), () => Close(socket));
        _socket = socket;
        _ = ReceiveMessages(socket);
        return true;
    }

    /// <inheritdoc />
    public override void Disconnect()
    {
        if (_socket != null) Close(_socket);
    }

    private static Uri GetAddress(string host, int port)
    {
        return new Uri(NetworkHelper.IsOnline(host) ? $"wss://{host}{NetworkSettings.WebPath}" : $"ws://{host}:{port}{NetworkSettings.WebPath}");
    }

    private void Close(ClientWebSocket socket)
    {
        socket.Dispose(); // also stops ReceiveMessages
        if (_socket == socket) _socket = null; // unless another connection has replaced this one
    }

    private async Task ReceiveMessages(ClientWebSocket socket)
    {
        byte[] buffer = new byte[16 * 1024];
        try
        {
            int size = 0;
            while (_socket == socket)
            {
                if (size == buffer.Length) Array.Resize(ref buffer, buffer.Length * 2);
                WebSocketReceiveResult result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer, size, buffer.Length - size), CancellationToken.None);
                if (result.MessageType == WebSocketMessageType.Close) break;
                size += result.Count;
                if (!result.EndOfMessage) continue;
                Receive(result.MessageType == WebSocketMessageType.Binary ? new Message(buffer[..size]) : new Message(Encoding.UTF8.GetString(buffer, 0, size)));
                size = 0;
            }
        }
        catch (Exception e) when (e is WebSocketException or ObjectDisposedException or OperationCanceledException or InvalidOperationException)
        {
        }
        LogHelper.Warning("Disconnected from the server");
        Close(socket);
    }
}
