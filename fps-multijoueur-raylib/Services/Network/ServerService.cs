namespace DeadOpsArcade3D.Services.Network;

using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using DeadOpsArcade3D.Helpers;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Settings;

/// <summary>The server: accepts the players, and gives their messages to ServerGame. TCP for the events, UDP for the movements</summary>
public class ServerService : IServerService
{
    private const int SENDS_PER_SECOND = 30;
    private const int GREETING_TIMEOUT_MS = 5000;
    private const int MAX_REQUEST_SIZE = 8192;
    private const int MAX_PLAYERS = 32;
    private const int MAX_CONNECTIONS = 2 * MAX_PLAYERS; // each one uses a thread, and strangers can reach an online server

    // Small, to notice quickly that a player does not read any more, for example a PC that was unplugged
    private const int SEND_BUFFER_SIZE = 32 * 1024;

    private readonly ServerGame _game = new();
    private readonly IDiscoveryService _discovery;
    private int _connectionCount;

    /// <summary>Creates a stopped server</summary>
    public ServerService(IDiscoveryService discovery)
    {
        _discovery = discovery;
    }

    /// <inheritdoc />
    public void Start(int port, string name)
    {
        TcpListener server = new(IPAddress.Any, port);
        server.Start();
        LogHelper.Success("Server started on port " + port);

        new Thread(() => AcceptClients(server)) { IsBackground = true }.Start();
        UdpClient? udp = OpenUdp(port);
        if (udp != null) new Thread(() => ReceiveDatagrams(udp)) { IsBackground = true }.Start();
        new Thread(() => SendSnapshots(udp)) { IsBackground = true }.Start();
        _discovery.Announce(name, port, () => _game.PlayerCount);
    }

    private void AcceptClients(TcpListener server)
    {
        while (true)
        {
            try
            {
                TcpClient client = server.AcceptTcpClient();
                if (Interlocked.Increment(ref _connectionCount) > MAX_CONNECTIONS)
                {
                    Interlocked.Decrement(ref _connectionCount);
                    client.Dispose();
                    continue;
                }
                new Thread(() => Welcome(client)) { IsBackground = true }.Start();
            }
            catch (SocketException)
            {
                // This player left before being accepted
            }
        }
    }

    /// <summary>Finds out who is calling, a PC or a browser, then listens to this player until the end</summary>
    private void Welcome(TcpClient client)
    {
        Connection? player = null;
        try
        {
            client.NoDelay = true;
            client.SendBufferSize = SEND_BUFFER_SIZE;
            client.GetStream().ReadTimeout = GREETING_TIMEOUT_MS;
            string first = ReadLine(client.GetStream());
            List<string> headers = first.StartsWith("GET ", StringComparison.Ordinal) ? ReadHeaders(client.GetStream()) : new List<string>();
            if (first.StartsWith($"GET {NetworkSettings.STATUS_PATH} ", StringComparison.Ordinal)) SendStatus(client.GetStream());
            else if (_game.PlayerCount < MAX_PLAYERS)
                player = headers.Count > 0 ? WebConnection.Accept(client, first, headers) : first == NetworkSettings.PcGreeting ? new TcpConnection(client) : null;
            client.GetStream().ReadTimeout = Timeout.Infinite;
        }
        catch (Exception e) when (e is IOException or SocketException or ObjectDisposedException or InvalidOperationException)
        {
        }

        if (player == null) client.Dispose();
        else Listen(player);
        Interlocked.Decrement(ref _connectionCount);
    }

    /// <summary>Any web site can read it: the web version is not at the same address as the server</summary>
    private void SendStatus(NetworkStream stream)
    {
        string status = ServerStatusService.Write(_game.PlayerCount);
        stream.Write(Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: text/plain\r\nAccess-Control-Allow-Origin: *\r\nCache-Control: no-store\r\n" +
                                             $"Connection: close\r\nContent-Length: {status.Length}\r\n\r\n{status}"));
    }

    private static List<string> ReadHeaders(NetworkStream stream)
    {
        List<string> headers = new();
        int size = 0;
        while (ReadLine(stream) is { Length: > 0 } line)
        {
            headers.Add(line);
            size += line.Length;
            if (size > MAX_REQUEST_SIZE) throw new IOException("Request too long");
        }
        return headers;
    }

    /// <summary>Reads byte by byte: nothing after the line must be taken from the next reader</summary>
    private static string ReadLine(NetworkStream stream)
    {
        StringBuilder line = new();
        while (stream.ReadByte() is var value and not '\n')
        {
            if (value < 0 || line.Length > MAX_REQUEST_SIZE) throw new IOException("No line received");
            line.Append((char)value);
        }
        return line.ToString().TrimEnd('\r');
    }

    /// <summary>Reads a player's messages until the end</summary>
    private void Listen(Connection connection)
    {
        ServerPlayer player = _game.Add(connection);
        LogHelper.Success($"New client connected: {player.Id}{(connection is WebConnection ? " (web)" : "")}");
        try
        {
            while (player.Read() is { } message) _game.Receive(player, message);
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or WebSocketException or InvalidOperationException)
        {
        }
        LogHelper.Warning("Client disconnected: " + player.Id);
        _game.Remove(player);
        connection.Dispose();
    }

    private static UdpClient? OpenUdp(int port)
    {
        try
        {
            return new UdpClient(new IPEndPoint(IPAddress.Any, port));
        }
        catch (SocketException e)
        {
            LogHelper.Error($"The game will only use TCP: {e.SocketErrorCode}");
            return null;
        }
    }

    private void ReceiveDatagrams(UdpClient udp)
    {
        while (true)
            try
            {
                IPEndPoint sender = new(IPAddress.Any, 0);
                byte[] data = udp.Receive(ref sender);
                _game.ReceiveDatagram(data, sender);
            }
            catch (SocketException)
            {
                // On Windows, a player who has just left causes an error here
            }
    }

    private void SendSnapshots(UdpClient? udp)
    {
        using PeriodicTimer timer = new(TimeSpan.FromSeconds(1.0 / SENDS_PER_SECOND));
        while (timer.WaitForNextTickAsync().AsTask().Result) _game.SendSnapshots(udp);
    }
}
