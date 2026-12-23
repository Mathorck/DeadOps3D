namespace DeadOpsArcade3D.Tests;

using System.Numerics;
using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Tests.Tools;

/// <summary>A whole match</summary>
public sealed class MatchTests : IDisposable
{
    private const int PLAYER_COUNT = 8;

    private readonly TestGame _game = new();

    /// <inheritdoc />
    public void Dispose()
    {
        _game.Dispose();
    }

    /// <summary>Eight players of every type, who arrive at the same time with every skin</summary>
    [Fact]
    public async Task Everybody_plays_together()
    {
        ClientType[] types = Enum.GetValues<ClientType>();
        PlayerSkin[] skins = Enum.GetValues<PlayerSkin>();
        TestPlayer[] players = await Task.WhenAll(Enumerable.Range(0, PLAYER_COUNT)
            .Select(i => _game.Join(types[i % types.Length], $"{types[i % types.Length]} {i}", skins[i % skins.Length])));
        Assert.Equal(PLAYER_COUNT, players.Select(player => player.Id).Distinct().Count());

        for (int i = 0; i < PLAYER_COUNT; i++)
            players[i].Move(new Vector3(2 * i - 7, 0.4f, 5 - i), new Vector3(i - 3.5f, 0, 1), i % 2 == 0 ? AnimationState.Run : AnimationState.ThumbsUp);
        await ForEveryPair(players, async (player, other) =>
        {
            await Wait.Until(() => player.Find(other.Id) != null && player.Sees(other), $"{player.Name} sees {other.Name}");
            Assert.Equal(new DtoPlayerJoined(other.Id, other.Name, other.Skin, 0, 0), player.Find(other.Id));
        });

        // Everybody fires, then is killed by the next one
        foreach (TestPlayer player in players) player.Fire(Vector3.One, Vector3.UnitX);
        await ForEveryPair(players, (player, other) =>
            Wait.Until(() => player.Shots.Count(shot => shot.PlayerId == other.Id) == 1, $"{player.Name} receives the shot of {other.Name}"));
        for (int i = 0; i < PLAYER_COUNT; i++) players[i].Die(players[(i + 1) % PLAYER_COUNT]);
        foreach (TestPlayer player in players)
            await Wait.Until(() => player.Kills.Length == PLAYER_COUNT, $"{player.Name} receives all the kills");
        Assert.All(players, player =>
        {
            Assert.Equal(players[0].Kills, player.Kills);
            Assert.All(player.Kills, kill => Assert.Equal((1, 1), (kill.Kills, kill.Deaths)));
        });

        // One of each type leaves
        int[] ids = players.Take(types.Length).Select(player => player.Id).ToArray();
        foreach (TestPlayer player in players.Take(types.Length)) player.Leave();
        foreach (TestPlayer player in players.Skip(types.Length))
            await Wait.Until(() => ids.All(player.HasSeenLeave), $"{player.Name} is told that three players have left");
        await Wait.Until(() => _game.PlayerCount == PLAYER_COUNT - types.Length, "the server has forgotten them");
        Assert.All(players.Skip(types.Length), player => Assert.True(player.IsConnected));
    }

    private static async Task ForEveryPair(TestPlayer[] players, Func<TestPlayer, TestPlayer, Task> check)
    {
        foreach (TestPlayer player in players)
        foreach (TestPlayer other in players)
            if (player != other)
                await check(player, other);
    }
}
