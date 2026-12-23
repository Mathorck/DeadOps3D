namespace DeadOpsArcade3D.Tests;

using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Settings;
using DeadOpsArcade3D.Services.Network;
using DeadOpsArcade3D.Tests.Tools;

/// <summary>The game started as a server, on its real ports: no other game must be running on this PC</summary>
public sealed class HostTests : IDisposable
{
    private readonly string _name = $"Test {Random.Shared.Next():x8}"; // there may be other games on the network
    private readonly HostProcess _host;
    private readonly List<TestPlayer> _players = new();

    /// <summary>Starts the server</summary>
    public HostTests()
    {
        _host = new HostProcess(_name);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (TestPlayer player in _players) player.Dispose();
        _host.Dispose();
    }

    /// <summary>The list of the launcher shows the game with its number of players, until it stops</summary>
    [Fact]
    public async Task The_search_finds_the_game()
    {
        using IDiscoverySearch search = new DiscoveryService().StartSearch();
        await Wait.Until(() => Find(search) is { PlayerCount: 0 }, "the game is in the list");
        DtoFoundServer found = Find(search)!.Value;
        Assert.Equal(NetworkSettings.GAME_PORT, found.Port);

        await JoinAll();
        await Wait.Until(() => Find(search)?.PlayerCount == _players.Count, "the list shows the number of players");

        _host.Dispose();
        await Wait.Until(() => Find(search) == null, "the game is not in the list any more");
    }

    /// <summary>The host closes the game: every type of player notices it</summary>
    [Fact]
    public async Task The_server_stops()
    {
        await JoinAll();
        Assert.All(_players, player => Assert.True(player.IsConnected));
        _host.Dispose();
        foreach (TestPlayer player in _players)
            await Wait.Until(() => !player.IsConnected, $"{player.Name} is not connected any more");
    }

    private DtoFoundServer? Find(IDiscoverySearch search)
    {
        return search.Servers.Where(server => server.Name == _name).Select(server => (DtoFoundServer?)server).FirstOrDefault();
    }

    private async Task JoinAll()
    {
        await _host.WaitUntilReady();
        foreach (ClientType type in Enum.GetValues<ClientType>())
        {
            TestPlayer player = new(type, type.ToString(), default);
            _players.Add(player);
            await player.Join(NetworkSettings.GAME_PORT);
        }
    }
}
