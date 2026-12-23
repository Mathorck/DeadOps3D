namespace DeadOpsArcade3D.Tests;

using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Services.Network;
using DeadOpsArcade3D.Tests.Tools;

/// <summary>The launcher shows whether the main server is online, and its number of players</summary>
public sealed class StatusTests : IDisposable
{
    private readonly TestGame _game = new();

    /// <inheritdoc />
    public void Dispose()
    {
        _game.Dispose();
    }

    /// <summary>Asking is not joining: the players who are there do not notice it</summary>
    [Fact]
    public async Task The_players_are_counted()
    {
        Assert.Equal(0, (await Ask(_game.Port)).PlayerCount);

        foreach (ClientType type in Enum.GetValues<ClientType>()) await _game.Join(type, type.ToString());
        ServerStatusService status = await Ask(_game.Port);
        Assert.Equal(ServerState.Online, status.State);
        Assert.Equal(Enum.GetValues<ClientType>().Length, status.PlayerCount);
        Assert.Equal(status.PlayerCount, _game.PlayerCount);
    }

    /// <summary>Nobody answers at this address</summary>
    [Fact]
    public async Task The_server_is_offline()
    {
        Assert.Equal(ServerState.Offline, (await Ask(Ports.FindFree())).State);
    }

    private static async Task<ServerStatusService> Ask(int port)
    {
        ServerStatusService status = new($"http://127.0.0.1:{port}");
        status.Update();
        await Wait.Until(() => status.State != ServerState.Unknown, "the state of the server is known");
        return status;
    }
}
