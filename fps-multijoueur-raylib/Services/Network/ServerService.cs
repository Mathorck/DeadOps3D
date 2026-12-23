namespace DeadOpsArcade3D.Services.Network;

using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using DeadOpsArcade3D.Interfaces.Services;

/// <summary>The server: receives the state of each player and sends it to all the others</summary>
public class ServerService : IServerService
{
    private const int SENDS_PER_SECOND = 30;
    private const int FIELD_COUNT = 10;
    private const int FIRED_FIELD = 7;

    private readonly ConcurrentDictionary<int, Connection> _players = new();
    private readonly ILogService _log;
    private readonly IDiscoveryService _discovery;
    private int _clientCounter;

    /// <summary>Creates a stopped server</summary>
    public ServerService(ILogService log, IDiscoveryService discovery)
    {
        _log = log;
        _discovery = discovery;
    }

    /// <inheritdoc />
    public void Start(int port, string name)
    {
        TcpListener server = new(IPAddress.Any, port);
        server.Start();
        _log.Success("Server started on port " + port);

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
            int id = _clientCounter++;
            Connection player = new(client);
            _players[id] = player;
            _log.Success("New client connected: " + id);
            new Thread(() => HandleClient(id, player)) { IsBackground = true }.Start();
        }
    }

    /// <summary>Reads a player's messages and only keeps the latest one</summary>
    private void HandleClient(int id, Connection player)
    {
        try
        {
            using StreamReader input = new(player.Client.GetStream(), Encoding.UTF8);
            while (input.ReadLine() is { } line)
            {
                string[] fields = line.Split(',');
                if (fields.Length != FIELD_COUNT || line.Contains(';')) continue;
                lock (player)
                {
                    player.State = fields;
                    player.Fired |= fields[FIRED_FIELD] == "1"; // kept until the next send, otherwise a shot could be lost
                }
            }
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException)
        {
        }
        _log.Warning("Client disconnected: " + id);
        _players.TryRemove(id, out _);
        player.Client.Dispose();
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
                    player.State[FIRED_FIELD] = player.Fired ? "1" : "0";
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
                message.Append('\n');
                player.Sending = SendAsync(player, Encoding.UTF8.GetBytes(message.ToString()));
            }
        }
    }

    private static async Task SendAsync(Connection player, byte[] data)
    {
        try
        {
            await player.Client.GetStream().WriteAsync(data);
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or InvalidOperationException)
        {
            // Disconnection is handled in HandleClient
        }
    }
}
