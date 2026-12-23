namespace DeadOpsArcade3D.Tests;

using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Settings;
using DeadOpsArcade3D.Tests.Tools;

/// <summary>A player of the PC version watches those of .github/scripts/web-test.mjs, in a game that is already hosted on this PC</summary>
public sealed class WebPageTests : IDisposable
{
    private const float DISTANCE = 0.5f;

    // Chrome loads and draws the game without a graphics card
    private static readonly TimeSpan _timeout = TimeSpan.FromMinutes(3);

    private readonly TestPlayer _player = new(ClientType.PcUdp, "watcher", default);

    /// <inheritdoc />
    public void Dispose()
    {
        _player.Dispose();
    }

    /// <summary>Chrome on a computer walks and leaves, then Chrome on a phone walks, fires and leaves</summary>
    [WebPageFact]
    public async Task The_players_of_the_page_are_in_the_game()
    {
        await _player.Join(NetworkSettings.GAME_PORT);
        await Watch("webby", false);
        await Watch("mobile", true);
    }

    private async Task Watch(string name, bool fires)
    {
        await Wait.Until(() => _player.Find(name) != null, $"{name} enters the game", _timeout);
        DtoPlayerJoined other = _player.Find(name)!;
        await Wait.Until(() => _player.GetWalkedDistance(other.Id) > DISTANCE || _player.HasSeenLeave(other.Id), $"{name} walks", _timeout);
        await Wait.Until(() => _player.HasSeenLeave(other.Id), $"{name} leaves", _timeout);
        Assert.True(_player.GetWalkedDistance(other.Id) > DISTANCE, $"{name} has not walked");
        if (fires) Assert.Contains(_player.Shots, shot => shot.PlayerId == other.Id);
    }
}
