namespace DeadOpsArcade3D.Services.Network;

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Net.Sockets;
using System.Text;
using DeadOpsArcade3D.Helpers;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Settings;

/// <summary>Connection of the PC version: one message per line, see PlayerMessage</summary>
public class ClientService : IClientService
{
    private const int CONNECTION_TIMEOUT_MS = 5000;

    // The server sends 30 messages per second: such a silence means that its PC is off or unplugged
    private const int SILENCE_TIMEOUT_MS = 5000;

    private readonly ConcurrentQueue<DtoPlayerState[]> _received = new();
    private volatile TcpClient? _client; // null if not connected
    private StreamWriter? _output;
    private bool _sendFire;

    /// <inheritdoc />
    public bool IsConnected => _client != null;

    /// <inheritdoc />
    public async Task<bool> Connect(string host, int port)
    {
        Disconnect();
        LogHelper.Warning("Starting client ...");
        TcpClient client = new() { NoDelay = true };
        try
        {
            using CancellationTokenSource timeout = new(CONNECTION_TIMEOUT_MS);
            await client.ConnectAsync(host, port, timeout.Token);
        }
        catch (Exception e)
        {
            client.Dispose();
            // Only the kind of error: the message contains the IP address
            LogHelper.Error($"Failed to connect: {(e is SocketException s ? s.SocketErrorCode : e.GetType().Name)}");
            return false;
        }
        LogHelper.Success("Connected to the server");
        client.GetStream().ReadTimeout = SILENCE_TIMEOUT_MS;
        _received.Clear(); // nothing must be left from the previous game
        _sendFire = false;
        _output = new StreamWriter(client.GetStream(), new UTF8Encoding(false)) { AutoFlush = false };
        _output.Write(NetworkSettings.PC_GREETING + "\n");
        _output.Flush();
        _client = client;

        new Thread(() => ReceiveMessages(client)) { IsBackground = true }.Start();
        return true;
    }

    /// <inheritdoc />
    public void Disconnect()
    {
        _client?.Dispose(); // also stops ReceiveMessages
        _client = null;
    }

    /// <inheritdoc />
    public bool TryReceive([NotNullWhen(true)] out DtoPlayerState[]? states)
    {
        return _received.TryDequeue(out states);
    }

    /// <inheritdoc />
    public void Fire()
    {
        _sendFire = true;
    }

    /// <inheritdoc />
    public void Send(LocalPlayer player)
    {
        if (_output == null || !IsConnected) return;

        string message = PlayerMessage.Write(player, _sendFire);
        _sendFire = false;
        try
        {
            _output.Write(message + "\n");
            _output.Flush();
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException)
        {
            Disconnect(); // server stopped
        }
    }

    /// <summary>Reads the server messages in another thread. They are applied by the game rules</summary>
    private void ReceiveMessages(TcpClient client)
    {
        try
        {
            using StreamReader input = new(client.GetStream(), Encoding.UTF8);
            while (input.ReadLine() is { } line)
                _received.Enqueue(PlayerMessage.Read(line));
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException)
        {
        }
        LogHelper.Warning("Disconnected from the server");
        if (_client == client) _client = null; // unless another connection has replaced this one
    }
}
