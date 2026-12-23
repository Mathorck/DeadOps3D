namespace DeadOpsArcade3D.Tests.Tools;

using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Services.Network;

/// <summary>A real server on a free port, with its players. The server itself runs until the end of the tests</summary>
public sealed class TestGame : IDisposable
{
    private readonly SilentDiscovery _discovery = new();
    private readonly List<TestPlayer> _players = new();

    /// <summary>Starts a server</summary>
    public TestGame()
    {
        Port = Ports.FindFree();
        new ServerService(_discovery).Start(Port, "Test");
    }

    /// <summary>Port of the server</summary>
    public int Port { get; }

    /// <summary>Number of players connected to the server</summary>
    public int PlayerCount => _discovery.PlayerCount;

    /// <summary>Connects a player, who enters the game at once</summary>
    /// <param name="type">Way to be connected</param>
    /// <param name="name">Name shown to the others</param>
    /// <param name="skin">Character shown to the others</param>
    /// <param name="relay">Between the player and the server, null if there is nothing</param>
    public async Task<TestPlayer> Join(ClientType type, string name, PlayerSkin skin = PlayerSkin.Robot, NetworkRelay? relay = null)
    {
        TestPlayer player = new(type, name, skin);
        _players.Add(player);
        await player.Join(relay?.Port ?? Port);
        return player;
    }

    /// <summary>Disconnects the players</summary>
    public void Dispose()
    {
        foreach (TestPlayer player in _players) player.Dispose();
    }
}
