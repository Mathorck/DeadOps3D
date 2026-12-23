using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace DeadOpsArcade3D.Multiplayer;

internal class Server
{
    private const int SENDS_PER_SECOND = 30;
    private const int FIELD_COUNT = 10;
    private const int FIRED_FIELD = 7;

    private class Connection
    {
        public required TcpClient Client;
        public Task Sending = Task.CompletedTask;

        // Protected by lock(this)
        public string[]? State;
        public bool Fired;
    }

    private static readonly ConcurrentDictionary<int, Connection> players = new();
    private static int clientCounter;

    /// <summary>
    ///     Starts the server, in its own threads
    /// </summary>
    /// <param name="port">the port</param>
    /// <param name="name">Name shown in the server list</param>
    /// <exception cref="SocketException">The port is already in use</exception>
    public static void StartServer(int port, string name)
    {
        TcpListener server = new(IPAddress.Any, port);
        server.Start();
        Client.ConsoleSuccess("Server started on port " + port);

        new Thread(() => AcceptClients(server)) { IsBackground = true }.Start();
        new Thread(Broadcast) { IsBackground = true }.Start();
        Discovery.Announce(name, port, () => players.Count);
    }

    private static void AcceptClients(TcpListener server)
    {
        while (true)
        {
            TcpClient client = server.AcceptTcpClient();
            client.NoDelay = true;
            int id = clientCounter++;
            Connection player = new() { Client = client };
            players[id] = player;
            Client.ConsoleSuccess("New client connected: " + id);
            new Thread(() => HandleClient(id, player)) { IsBackground = true }.Start();
        }
    }

    /// <summary>Reads a player's messages and only keeps the latest one</summary>
    private static void HandleClient(int id, Connection player)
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
        Client.ConsoleWarning("Client disconnected: " + id);
        players.TryRemove(id, out _);
        player.Client.Dispose();
    }

    /// <summary>Sends every player the state of all the others, in a single message</summary>
    private static void Broadcast()
    {
        using PeriodicTimer timer = new(TimeSpan.FromSeconds(1.0 / SENDS_PER_SECOND));
        List<(int Id, string Text)> states = new();
        StringBuilder message = new();

        while (timer.WaitForNextTickAsync().AsTask().Result)
        {
            states.Clear();
            foreach ((int id, Connection player) in players)
                lock (player)
                {
                    if (player.State == null) continue;
                    player.State[FIRED_FIELD] = player.Fired ? "1" : "0";
                    player.Fired = false;
                    states.Add((id, id + "," + string.Join(',', player.State) + ";"));
                }

            foreach ((int id, Connection player) in players)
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
