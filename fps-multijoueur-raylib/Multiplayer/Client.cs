using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Sockets;
using System.Numerics;
using System.Text;
using DeadOpsArcade3D.Game;
using DeadOpsArcade3D.Game.GameElement;

namespace DeadOpsArcade3D.Multiplayer;

/// <summary>Another player, as described by the server</summary>
public readonly record struct PlayerState(int Id, Vector3 Position, Vector3 Direction, string Nickname, bool Fired, int Anim, int Frame);

/// <summary>
///     Messages, one per line:
///     client to server: x,y,z,dx,dy,dz,nickname,fired,anim,frame
///     server to client: id,x,y,z,dx,dy,dz,nickname,fired,anim,frame;id,x,y,...
/// </summary>
internal class Client
{
    private static readonly ConcurrentQueue<PlayerState[]> received = new();
    private static readonly StringBuilder message = new();
    private const int CONNECTION_TIMEOUT_MS = 5000;

    private static TcpClient client = new();
    private static StreamWriter? output;
    private static bool sendFire;

    /// <summary>
    ///     Connects to a server, without blocking the window
    /// </summary>
    /// <param name="host">IP address of the server</param>
    /// <param name="port"></param>
    /// <returns>False if the server cannot be reached</returns>
    public static async Task<bool> Connect(string host, int port)
    {
        ConsoleWarning("Starting client ...");
        TcpClient newClient = new() { NoDelay = true };
        try
        {
            using CancellationTokenSource timeout = new(CONNECTION_TIMEOUT_MS);
            await newClient.ConnectAsync(host, port, timeout.Token);
        }
        catch (Exception e)
        {
            newClient.Dispose();
            ConsoleError($"Failed to connect to {host} \n{e}");
            return false;
        }
        ConsoleSuccess("Connected to the server");
        client = newClient;
        output = new StreamWriter(client.GetStream(), new UTF8Encoding(false)) { AutoFlush = false };

        new Thread(ReceiveMessages) { IsBackground = true }.Start();
        return true;
    }

    /// <summary>Reads the server messages in another thread. They are applied by the game logic</summary>
    private static void ReceiveMessages()
    {
        try
        {
            using StreamReader input = new(client.GetStream(), Encoding.UTF8);
            while (input.ReadLine() is { } line)
                received.Enqueue(Parse(line));
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException)
        {
        }
        ConsoleWarning("Disconnected from the server");
        received.Enqueue(Array.Empty<PlayerState>());
    }

    private static PlayerState[] Parse(string line)
    {
        string[] players = line.Split(';', StringSplitOptions.RemoveEmptyEntries);
        List<PlayerState> states = new(players.Length);
        Span<float> n = stackalloc float[6];
        foreach (string player in players)
        {
            string[] p = player.Split(',');
            if (p.Length != 11 || !int.TryParse(p[0], out int id)) continue;

            bool valid = true;
            for (int i = 0; i < 6; i++)
                valid &= float.TryParse(p[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out n[i]) && float.IsFinite(n[i]);
            Vector3 direction = new(n[3], n[4], n[5]);
            if (!valid || direction.LengthSquared() < 0.01f || !int.TryParse(p[9], out int anim) || !int.TryParse(p[10], out int frame)) continue;

            states.Add(new PlayerState(id, new Vector3(n[0], n[1], n[2]), Vector3.Normalize(direction), p[7], p[8] == "1", anim, frame));
        }
        return states.ToArray();
    }

    /// <summary>Gives the next received message, if there is one</summary>
    public static bool TryReceive(out PlayerState[]? states)
    {
        return received.TryDequeue(out states);
    }

    /// <summary>
    ///     Sends the player's state to the server
    /// </summary>
    public static void SendInfo()
    {
        if (output == null) return;

        Vector3 p = GameLogic.Position, d = GameLogic.Direction;
        // InvariantCulture: always a dot in numbers, whatever the language of the PC
        message.Clear().Append(CultureInfo.InvariantCulture,
            $"{p.X:0.###},{p.Y:0.###},{p.Z:0.###},{d.X:0.####},{d.Y:0.####},{d.Z:0.####},{Sanitize(Player.Name)},{(sendFire ? 1 : 0)},{Player.AnimIndex},{Player.AnimFrame}\n");
        sendFire = false;
        try
        {
            output.Write(message);
            output.Flush();
        }
        catch (IOException)
        {
            output = null; // server stopped
        }
    }

    /// <summary>A nickname must not contain the message separators</summary>
    private static string Sanitize(string nickname)
    {
        return nickname.IndexOfAny(separators) < 0 ? nickname : string.Concat(nickname.Split(separators));
    }

    private static readonly char[] separators = { ',', ';', '\n', '\r' };

    /// <summary>
    ///     Sets sendFire to true
    /// </summary>
    public static void Fire()
    {
        sendFire = true;
    }

    #region Console Message

    /// <summary>
    ///     Writes an error message to the console
    /// </summary>
    /// <param name="message"></param>
    public static void ConsoleError(string message)
    {
        Consolelog(message, ConsoleColor.Red);
        try
        {
            File.AppendAllText("Errorlog.txt", message + Environment.NewLine);
        }
        catch (IOException)
        {
            // The game can run without its log file
        }
    }

    /// <summary>
    ///     Writes an information message to the console
    /// </summary>
    /// <param name="message"></param>
    public static void ConsoleInfo(string message)
    {
        Consolelog(message, ConsoleColor.White);
    }

    /// <summary>
    ///     Writes a success message to the console
    /// </summary>
    /// <param name="message"></param>
    public static void ConsoleSuccess(string message)
    {
        Consolelog(message, ConsoleColor.Green);
    }

    /// <summary>
    ///     Writes a warning message to the console
    /// </summary>
    /// <param name="message"></param>
    public static void ConsoleWarning(string message)
    {
        Consolelog(message, ConsoleColor.Yellow);
    }

    private static void Consolelog(string message, ConsoleColor Color)
    {
        ConsoleColor old = Console.ForegroundColor;
        Console.ForegroundColor = Color;
        Console.WriteLine("INFO: GAME: "+message);
        Console.ForegroundColor = old;
    }

    #endregion
}