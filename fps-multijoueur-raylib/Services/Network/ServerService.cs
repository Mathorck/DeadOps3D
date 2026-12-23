namespace DeadOpsArcade3D.Services.Network;

using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using DeadOpsArcade3D.Helpers;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Settings;

/// <summary>The server: receives the state of each player and sends it to all the others</summary>
public class ServerService : IServerService
{
    private const int SENDS_PER_SECOND = 30;
    private const int GREETING_TIMEOUT_MS = 5000;
    private const int MAX_REQUEST_SIZE = 8192;

    private readonly ConcurrentDictionary<int, Connection> _players = new();
    private readonly IDiscoveryService _discovery;
    private int _clientCounter;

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
        new Thread(Broadcast) { IsBackground = true }.Start();
        _discovery.Announce(name, port, () => _players.Count);
    }

    private void AcceptClients(TcpListener server)
    {
        while (true)
        {
            TcpClient client = server.AcceptTcpClient();
            client.NoDelay = true;
            new Thread(() => Welcome(client)) { IsBackground = true }.Start();
        }
    }

    /// <summary>Finds out who is calling, a PC or a browser, then listens to this player until the end</summary>
    private void Welcome(TcpClient client)
    {
        Connection? player = null;
        try
        {
            client.GetStream().ReadTimeout = GREETING_TIMEOUT_MS;
            string first = ReadLine(client.GetStream());
            player = first.StartsWith("GET ", StringComparison.Ordinal) ? WebConnection.Accept(client, ReadHeaders(client.GetStream()))
                : first == NetworkSettings.PC_GREETING ? new TcpConnection(client) : null;
            client.GetStream().ReadTimeout = Timeout.Infinite;
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or InvalidOperationException)
        {
        }

        if (player == null) client.Dispose();
        else Listen(player);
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

    /// <summary>Reads a player's messages and only keeps the latest one</summary>
    private void Listen(Connection player)
    {
        int id = Interlocked.Increment(ref _clientCounter);
        _players[id] = player;
        LogHelper.Success($"New client connected: {id}{(player is WebConnection ? " (web)" : "")}");
        try
        {
            while (player.Read() is { } line)
            {
                string[] fields = line.Split(',');
                if (fields.Length != PlayerMessage.FIELD_COUNT || line.Contains(';')) continue;
                lock (player)
                {
                    player.State = fields;
                    player.Fired |= fields[PlayerMessage.FIRED_FIELD] == "1"; // kept until the next send, otherwise a shot could be lost
                }
            }
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or WebSocketException or InvalidOperationException)
        {
        }
        LogHelper.Warning("Client disconnected: " + id);
        _players.TryRemove(id, out _);
        player.Dispose();
    }

    /// <summary>Sends every player the state of all the others, in a single message</summary>
    private void Broadcast()
    {
        using PeriodicTimer timer = new(TimeSpan.FromSeconds(1.0 / SENDS_PER_SECOND));
        List<(int Id, string Text)> states = new();
        StringBuilder message = new();

        while (timer.WaitForNextTickAsync().AsTask().Result)
        {
            states.Clear();
            foreach ((int id, Connection player) in _players)
                lock (player)
                {
                    if (player.State == null) continue;
                    player.State[PlayerMessage.FIRED_FIELD] = player.Fired ? "1" : "0";
                    player.Fired = false;
                    states.Add((id, id + "," + string.Join(',', player.State) + ";"));
                }

            foreach ((int id, Connection player) in _players)
            {
                // A player who is too slow skips this message instead of blocking everyone
                if (!player.Sending.IsCompleted) continue;

                message.Clear();
                foreach ((int otherId, string text) in states)
                    if (otherId != id)
                        message.Append(text);
                player.Sending = Send(player, message.ToString());
            }
        }
    }

    private static async Task Send(Connection player, string message)
    {
        try
        {
            await player.Send(message);
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or InvalidOperationException or WebSocketException)
        {
            // Disconnection is handled in Listen
        }
    }
}
