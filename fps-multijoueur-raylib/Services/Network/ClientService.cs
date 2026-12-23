namespace DeadOpsArcade3D.Services.Network;

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net.Sockets;
using System.Numerics;
using System.Text;
using DeadOpsArcade3D.Helpers;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;

/// <summary>
///     Messages, one per line:
///     client to server: x,y,z,dx,dy,dz,nickname,fired,anim,frame,skin,feet
///     server to client: id,x,y,z,dx,dy,dz,nickname,fired,anim,frame,skin,feet;id,x,y,...
/// </summary>
public class ClientService : IClientService
{
    private const int FIELD_COUNT = 13;
    private const int CONNECTION_TIMEOUT_MS = 5000;

    // The server sends 30 messages per second: such a silence means that its PC is off or unplugged
    private const int SILENCE_TIMEOUT_MS = 5000;

    private static readonly char[] _separators = { ',', ';', '\n', '\r' };

    private readonly ConcurrentQueue<DtoPlayerState[]> _received = new();
    private readonly StringBuilder _message = new();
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

        Vector3 p = player.Position, d = player.Direction;
        // InvariantCulture: always a dot in numbers, whatever the language of the PC
        _message.Clear().Append(CultureInfo.InvariantCulture,
            $"{p.X:0.###},{p.Y:0.###},{p.Z:0.###},{d.X:0.####},{d.Y:0.####},{d.Z:0.####},{Sanitize(player.Name)},{(_sendFire ? 1 : 0)},{(int)player.Animation},{player.AnimationFrame},{(int)player.Skin},{player.Feet:0.###}\n");
        _sendFire = false;
        try
        {
            _output.Write(_message);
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
                _received.Enqueue(Parse(line));
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException)
        {
        }
        LogHelper.Warning("Disconnected from the server");
        if (_client == client) _client = null; // unless another connection has replaced this one
    }

    private static DtoPlayerState[] Parse(string line)
    {
        string[] players = line.Split(';', StringSplitOptions.RemoveEmptyEntries);
        List<DtoPlayerState> states = new(players.Length);
        Span<float> n = stackalloc float[6];
        foreach (string player in players)
        {
            string[] p = player.Split(',');
            if (p.Length != FIELD_COUNT || !int.TryParse(p[0], out int id)) continue;

            bool valid = true;
            for (int i = 0; i < 6; i++)
                valid &= float.TryParse(p[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out n[i]) && float.IsFinite(n[i]);
            Vector3 direction = new(n[3], n[4], n[5]);
            if (!valid || direction.LengthSquared() < 0.01f || !int.TryParse(p[9], out int animation) || !int.TryParse(p[10], out int frame) || !int.TryParse(p[11], out int skin) ||
                !float.TryParse(p[12], NumberStyles.Float, CultureInfo.InvariantCulture, out float feet) || !float.IsFinite(feet)) continue;
            if (!Enum.IsDefined((PlayerSkin)skin)) skin = (int)PlayerSkin.Robot;

            states.Add(new DtoPlayerState(id, new Vector3(n[0], n[1], n[2]), Vector3.Normalize(direction), p[7], p[8] == "1", (AnimationState)animation, frame, (PlayerSkin)skin, feet));
        }
        return states.ToArray();
    }

    /// <summary>A nickname must not contain the message separators</summary>
    private static string Sanitize(string nickname)
    {
        return nickname.IndexOfAny(_separators) < 0 ? nickname : string.Concat(nickname.Split(_separators));
    }
}
