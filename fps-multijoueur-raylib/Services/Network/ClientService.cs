namespace DeadOpsArcade3D.Services.Network;

using System.Net;
using System.Net.Sockets;
using System.Text;
using DeadOpsArcade3D.Helpers;
using DeadOpsArcade3D.Models.Settings;

/// <summary>Connection of the PC version: TCP with one message per line, and UDP on the same port</summary>
public class ClientService : ClientServiceBase
{
    private const int CONNECTION_TIMEOUT_MS = 5000;

    private volatile TcpClient? _client; // null if not connected
    private volatile Socket? _udp; // null if not connected, or if this PC refuses it

    /// <inheritdoc />
    public override bool IsConnected => _client != null;

    /// <inheritdoc />
    public override async Task<bool> Connect(string host, int port)
    {
        Disconnect();
        LogHelper.Warning("Starting client ...");
        TcpClient client = new() { NoDelay = true };
        IPEndPoint server;
        try
        {
            using CancellationTokenSource timeout = new(CONNECTION_TIMEOUT_MS);
            await client.ConnectAsync(host, port, timeout.Token);
            NetworkStream stream = client.GetStream();
            server = (IPEndPoint)client.Client.RemoteEndPoint!;
            await stream.WriteAsync(Encoding.UTF8.GetBytes(NetworkSettings.PcGreeting + "\n"), timeout.Token);
            Open(message => stream.WriteAsync(Encoding.UTF8.GetBytes(message + "\n")).AsTask(), client.Dispose);
        }
        catch (Exception e)
        {
            client.Dispose();
            // Only the kind of error: the message contains the IP address
            LogHelper.Error($"Failed to connect: {(e is SocketException s ? s.SocketErrorCode : e.GetType().Name)}");
            return false;
        }
        LogHelper.Success("Connected to the server");
        Socket? udp = OpenUdp(server);
        _udp = udp;
        _client = client;

        new Thread(() => ReceiveMessages(client, udp)) { IsBackground = true }.Start();
        if (udp != null) new Thread(() => ReceiveDatagrams(udp)) { IsBackground = true }.Start();
        return true;
    }

    /// <inheritdoc />
    public override void Disconnect()
    {
        _client?.Dispose(); // also stops the threads
        _udp?.Dispose();
        _client = null;
        _udp = null;
    }

    /// <inheritdoc />
    protected override void SendDatagram(string message)
    {
        try
        {
            _udp?.Send(Encoding.UTF8.GetBytes(message));
        }
        catch (Exception e) when (e is SocketException or ObjectDisposedException)
        {
            // The state also uses TCP as long as no datagram arrives
        }
    }

    /// <summary>Only talks to the server: the datagrams of the other PCs are ignored by the system</summary>
    private static Socket? OpenUdp(IPEndPoint server)
    {
        Socket udp = new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        try
        {
            udp.Connect(server.Address.MapToIPv4(), server.Port);
            return udp;
        }
        catch (SocketException e)
        {
            LogHelper.Warning($"The game will only use TCP: {e.SocketErrorCode}");
            udp.Dispose();
            return null;
        }
    }

    /// <summary>Reads the server messages in another thread. They are applied by the game rules</summary>
    private void ReceiveMessages(TcpClient client, Socket? udp)
    {
        try
        {
            using StreamReader input = new(client.GetStream(), Encoding.UTF8);
            while (input.ReadLine() is { } line && _client == client)
                Receive(line, false);
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or InvalidOperationException)
        {
        }
        LogHelper.Warning("Disconnected from the server");
        client.Dispose();
        udp?.Dispose();
        // Unless another connection has replaced this one
        if (_udp == udp) _udp = null;
        if (_client == client) _client = null;
    }

    private void ReceiveDatagrams(Socket udp)
    {
        byte[] buffer = new byte[ushort.MaxValue];
        while (_udp == udp)
            try
            {
                Receive(Encoding.UTF8.GetString(buffer, 0, udp.Receive(buffer)), true);
            }
            catch (SocketException)
            {
                // The server cannot be reached by UDP for now
            }
            catch (ObjectDisposedException)
            {
                return;
            }
    }
}
