namespace DeadOpsArcade3D.Tests;

using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Services.Network;
using DeadOpsArcade3D.Tests.Tools;

/// <summary>The server cannot be reached, from the start or during the game</summary>
public sealed class LostConnectionTests : IDisposable
{
    private readonly TestGame _game = new();
    private readonly List<NetworkRelay> _networks = new();

    /// <inheritdoc />
    public void Dispose()
    {
        _game.Dispose();
        foreach (NetworkRelay network in _networks) network.Dispose();
    }

    /// <summary>The launcher then shows a message</summary>
    [Theory]
    [InlineData(ClientType.PcUdp)]
    [InlineData(ClientType.Web)]
    public async Task Nobody_answers_at_this_port(ClientType type)
    {
        IClientService client = type == ClientType.Web ? new WebClientService() : new ClientService();
        Assert.False(await client.Connect("127.0.0.1", Ports.FindFree()));
        Assert.False(client.IsConnected);
        Assert.False(client.TryReceive(out _));
    }

    /// <summary>The connection of a player is closed in the middle of the game: both sides notice it</summary>
    [Theory]
    [MemberData(nameof(ClientTypes.All), MemberType = typeof(ClientTypes))]
    public async Task The_connection_is_cut(ClientType type)
    {
        NetworkRelay network = AddNetwork();
        TestPlayer lea = await _game.Join(type, "Lea", relay: network);
        TestPlayer[] others = await JoinAll();

        network.Cut();
        await Wait.Until(() => !lea.IsConnected, "the player is not connected any more");
        foreach (TestPlayer other in others)
            await Wait.Until(() => other.HasSeenLeave(lea.Id), $"{other.Name} is told");
        Assert.All(others, other => Assert.True(other.IsConnected));
        Assert.Equal(others.Length, _game.PlayerCount);
    }

    /// <summary>The PC of the host is unplugged: nothing tells the players, except the silence</summary>
    [Fact]
    public async Task The_server_does_not_answer_any_more()
    {
        List<TestPlayer> players = new();
        foreach (ClientType type in Enum.GetValues<ClientType>()) players.Add(await _game.Join(type, type.ToString(), relay: AddNetwork()));
        Assert.All(players, player => Assert.True(player.IsConnected));

        foreach (NetworkRelay network in _networks) network.IsUnplugged = true;
        foreach (TestPlayer player in players)
            await Wait.Until(() => !player.IsConnected, $"{player.Name} is not connected any more");
    }

    private NetworkRelay AddNetwork()
    {
        NetworkRelay network = new(_game.Port, true);
        _networks.Add(network);
        return network;
    }

    private async Task<TestPlayer[]> JoinAll()
    {
        return await Task.WhenAll(Enum.GetValues<ClientType>().Select(type => _game.Join(type, "Other " + type)));
    }
}
