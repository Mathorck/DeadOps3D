namespace DeadOpsArcade3D.Tests;

using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Numerics;
using System.Text;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Models.Settings;
using DeadOpsArcade3D.Tests.Tools;

/// <summary>What is not a player of the same version is refused, and does not disturb the others</summary>
public sealed class StrangerTests : IDisposable
{
    private const string HOST = "127.0.0.1";

    private readonly TestGame _game = new();

    /// <summary>What a stranger sends before it leaves</summary>
    public static TheoryData<string> Strangers => new()
    {
        "nothing", "random data", "a page request", "half a greeting", "half a page request", "a greeting then random data", "a greeting then an endless line",
        "a web greeting then random data", "random datagrams"
    };

    /// <inheritdoc />
    public void Dispose()
    {
        _game.Dispose();
    }

    /// <summary>An older and a newer PC version are refused. The right one is accepted by the same check</summary>
    [Theory]
    [InlineData(0, true)]
    [InlineData(-1, false)]
    [InlineData(1, false)]
    public async Task A_pc_needs_the_right_version(int difference, bool isAccepted)
    {
        TestPlayer lea = await _game.Join(ClientType.PcUdp, "Lea");
        using TcpClient other = new();
        await other.ConnectAsync(HOST, _game.Port);
        await other.GetStream().WriteAsync(Encoding.UTF8.GetBytes(ChangeVersion(NetworkSettings.PcGreeting, difference) + "\n"));

        // The server speaks at once to a player, and closes the connection of the others
        using CancellationTokenSource timeout = new(Wait.DefaultTimeout);
        int size = 0;
        try
        {
            size = await other.GetStream().ReadAsync(new byte[1024], timeout.Token);
        }
        catch (IOException)
        {
            // Also closed
        }
        Assert.Equal(isAccepted, size > 0);
        Assert.Equal(isAccepted ? 2 : 1, _game.PlayerCount);
        Assert.True(lea.IsConnected);
    }

    /// <summary>Same thing for a page that has not been updated, or that is newer than the host</summary>
    [Theory]
    [InlineData(0, true)]
    [InlineData(-1, false)]
    [InlineData(1, false)]
    public async Task A_page_needs_the_right_version(int difference, bool isAccepted)
    {
        TestPlayer lea = await _game.Join(ClientType.Web, "Lea");
        using ClientWebSocket other = new();
        using CancellationTokenSource timeout = new(Wait.DefaultTimeout);
        Task connection = other.ConnectAsync(new Uri($"ws://{HOST}:{_game.Port}{ChangeVersion(NetworkSettings.WebPath, difference)}"), timeout.Token);
        if (isAccepted) await connection;
        else await Assert.ThrowsAsync<WebSocketException>(() => connection);
        Assert.Equal(isAccepted ? WebSocketState.Open : WebSocketState.Closed, other.State);
        if (!isAccepted) Assert.Equal(1, _game.PlayerCount);
        Assert.True(lea.IsConnected);
    }

    /// <summary>The players of every type go on as if nothing had happened</summary>
    [Theory]
    [MemberData(nameof(Strangers))]
    public async Task A_stranger_does_not_disturb_the_game(string stranger)
    {
        TestPlayer[] players = await Task.WhenAll(Enum.GetValues<ClientType>().Select(type => _game.Join(type, type.ToString())));
        await CheckMovements(players, 1);

        List<TcpClient> connections = new();
        for (int i = 0; i < 5; i++) connections.Add(await SendStrangeData(stranger, i));
        await CheckMovements(players, 2);
        foreach (TcpClient connection in connections) connection.Dispose();
        await Wait.Until(() => _game.PlayerCount == players.Length, "the server has forgotten the strangers");
        await CheckMovements(players, 3);
        Assert.All(players, player => Assert.True(player.IsConnected));

        // And others can still come
        TestPlayer late = await _game.Join(ClientType.PcUdp, "Late");
        await Wait.Until(() => players.All(player => player.Find(late.Id) != null), "a new player can enter the game");
    }

    private static string ChangeVersion(string greeting, int difference)
    {
        string changed = greeting.Replace(NetworkSettings.PROTOCOL_VERSION.ToString(), (NetworkSettings.PROTOCOL_VERSION + difference).ToString());
        Assert.Equal(difference == 0, changed == greeting);
        return changed;
    }

    private async Task<TcpClient> SendStrangeData(string stranger, int seed)
    {
        byte[] random = new byte[5000];
        new Random(seed).NextBytes(random); // always the same ones: a test that fails can be repeated
        string pc = NetworkSettings.PcGreeting + "\n", page = "GET " + NetworkSettings.WebPath + " HTTP/1.1\r\n", key = "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n\r\n";
        byte[] data = stranger switch
        {
            "nothing" => Array.Empty<byte>(),
            "random data" => random,
            "a page request" => Encoding.ASCII.GetBytes("GET / HTTP/1.1\r\nHost: localhost\r\n\r\n"),
            "half a greeting" => Encoding.ASCII.GetBytes(pc[..(pc.Length / 2)]),
            "half a page request" => Encoding.ASCII.GetBytes(page + "Host: local"),
            "a greeting then random data" => Encoding.ASCII.GetBytes(pc).Concat(random).ToArray(),
            "a greeting then an endless line" => Encoding.ASCII.GetBytes(pc + new string('x', 100_000)),
            "a web greeting then random data" => Encoding.ASCII.GetBytes(page + key).Concat(random).ToArray(),
            "random datagrams" => Array.Empty<byte>(),
            _ => throw new ArgumentException(stranger)
        };
        if (stranger == "random datagrams") SendDatagrams(random);

        TcpClient connection = new();
        await connection.ConnectAsync(HOST, _game.Port);
        try
        {
            await connection.GetStream().WriteAsync(data);
        }
        catch (IOException)
        {
            // The server has already closed the connection
        }
        return connection;
    }

    private void SendDatagrams(byte[] random)
    {
        using UdpClient udp = new();
        IPEndPoint server = new(IPAddress.Loopback, _game.Port);
        foreach (int size in new[] { 0, 1, 2, 10, 50, 1000, random.Length }) udp.Send(random, size, server);
    }

    /// <summary>Everybody moves, and sees everybody</summary>
    private static async Task CheckMovements(TestPlayer[] players, int step)
    {
        for (int i = 0; i < players.Length; i++) players[i].Move(new Vector3(i, 0.4f, step), Vector3.UnitX, AnimationState.Walk);
        foreach (TestPlayer player in players)
        foreach (TestPlayer other in players)
            if (player != other)
                await Wait.Until(() => player.Sees(other), $"{player.Name} sees movement {step} of {other.Name}");
    }
}
