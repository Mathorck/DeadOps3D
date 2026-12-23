namespace DeadOpsArcade3D.Tests;

using System.Numerics;
using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Tests.Tools;

/// <summary>What two players must see of each other, for every type of client with every other</summary>
public sealed class PairTests : IDisposable
{
    private static readonly Vector3 _eye = new(3.5f, 0.4f, 25);

    private readonly TestGame _game = new();

    /// <inheritdoc />
    public void Dispose()
    {
        _game.Dispose();
    }

    /// <summary>The first is told that the second arrives, the second that the first is there</summary>
    [Theory]
    [MemberData(nameof(ClientTypes.Pairs), MemberType = typeof(ClientTypes))]
    public async Task Both_receive_the_name_and_the_skin(ClientType first, ClientType second)
    {
        (TestPlayer lea, TestPlayer noe) = await JoinBoth(first, second);
        Assert.Equal(2, _game.PlayerCount);
        Assert.NotEqual(lea.Id, noe.Id);
        await WaitUntilKnown(lea, noe);
        await WaitUntilKnown(noe, lea);
    }

    /// <summary>Position, direction, height of a jump and emotes, several times</summary>
    [Theory]
    [MemberData(nameof(ClientTypes.Pairs), MemberType = typeof(ClientTypes))]
    public async Task Both_see_the_other_move(ClientType first, ClientType second)
    {
        (TestPlayer lea, TestPlayer noe) = await JoinBoth(first, second);
        AnimationState[] animations = { AnimationState.Walk, AnimationState.Dance, AnimationState.Jump, AnimationState.CrouchWalk, AnimationState.Wave };
        for (int i = 0; i < animations.Length; i++)
        {
            float feet = animations[i] == AnimationState.Jump ? 0.25f : 0;
            lea.Move(new Vector3(5 + i, 0.4f + feet, 7.5f), new Vector3(1, 0.5f, i - 2), animations[i], feet);
            noe.Move(new Vector3(-6.25f, 0.4f, 12 - i), new Vector3(-1, -0.2f, 2 - i), animations[^(i + 1)]);
            await WaitUntilSeen(lea, noe);
            await WaitUntilSeen(noe, lea);
        }
    }

    /// <summary>A shot reaches the other, and does not come back</summary>
    [Theory]
    [MemberData(nameof(ClientTypes.Pairs), MemberType = typeof(ClientTypes))]
    public async Task A_shot_reaches_the_other(ClientType first, ClientType second)
    {
        (TestPlayer lea, TestPlayer noe) = await JoinBoth(first, second);
        lea.Fire(_eye, Vector3.UnitX);
        await Wait.Until(() => noe.Shots.Length > 0, "the second receives the shot of the first");
        noe.Fire(_eye, -Vector3.UnitZ);
        await Wait.Until(() => lea.Shots.Length > 0, "the first receives the shot of the second");

        // The shots arrive in order: the first one would already have come back to its player
        CheckShot(Assert.Single(noe.Shots), lea, Vector3.UnitX);
        CheckShot(Assert.Single(lea.Shots), noe, -Vector3.UnitZ);
    }

    /// <summary>Both receive every kill, with the same scores and in the same order</summary>
    [Theory]
    [MemberData(nameof(ClientTypes.Pairs), MemberType = typeof(ClientTypes))]
    public async Task A_death_is_counted_for_both(ClientType first, ClientType second)
    {
        (TestPlayer lea, TestPlayer noe) = await JoinBoth(first, second);
        DtoKill[] expected =
        {
            new(lea.Id, noe.Id, 1, 1),
            new(lea.Id, noe.Id, 2, 2),
            new(noe.Id, lea.Id, 1, 1)
        };
        noe.Die(lea);
        noe.Die(lea);
        await Wait.Until(() => lea.Kills.Length == 2 && noe.Kills.Length == 2, "both receive the first two kills");
        lea.Die(noe);
        await Wait.Until(() => lea.Kills.Length >= 3 && noe.Kills.Length >= 3, "both receive the last kill");
        Assert.Equal(expected, lea.Kills);
        Assert.Equal(expected, noe.Kills);
    }

    /// <summary>The other is told, stays in the game, and still sees those who arrive</summary>
    [Theory]
    [MemberData(nameof(ClientTypes.Pairs), MemberType = typeof(ClientTypes))]
    public async Task The_other_is_told_when_one_leaves(ClientType first, ClientType second)
    {
        (TestPlayer lea, TestPlayer noe) = await JoinBoth(first, second);
        int id = lea.Id;
        lea.Leave();
        Assert.False(lea.IsConnected);
        await Wait.Until(() => noe.HasSeenLeave(id), "the other is told");
        await Wait.Until(() => _game.PlayerCount == 1, "the server has forgotten the player");
        Assert.True(noe.IsConnected);

        // Comes back with the same object, like in the launcher
        await lea.Join(_game.Port);
        Assert.NotEqual(id, lea.Id);
        await WaitUntilKnown(noe, lea);
        lea.Move(_eye, Vector3.UnitX, AnimationState.Run);
        noe.Move(_eye, -Vector3.UnitX, AnimationState.Sit);
        await WaitUntilSeen(noe, lea);
        await WaitUntilSeen(lea, noe);
    }

    /// <summary>Newcomers of each type receive the players, their scores and their positions</summary>
    [Theory]
    [MemberData(nameof(ClientTypes.Pairs), MemberType = typeof(ClientTypes))]
    public async Task A_late_player_receives_the_players_and_the_scores(ClientType first, ClientType second)
    {
        (TestPlayer lea, TestPlayer noe) = await JoinBoth(first, second);
        noe.Die(lea);
        noe.Die(lea);
        lea.Die(noe);
        lea.Move(_eye, Vector3.UnitX, AnimationState.Run);
        noe.Move(-_eye, Vector3.UnitZ, AnimationState.Dance);
        await Wait.Until(() => lea.Kills.Length == 3 && noe.Kills.Length == 3, "the kills are counted");

        foreach (ClientType type in Enum.GetValues<ClientType>())
        {
            TestPlayer late = await _game.Join(type, "Late " + type, PlayerSkin.Octopus);
            await WaitUntilKnown(late, lea, 2, 1);
            await WaitUntilKnown(late, noe, 1, 2);
            await WaitUntilKnown(lea, late);
            await WaitUntilKnown(noe, late);
            await WaitUntilSeen(late, lea);
            await WaitUntilSeen(late, noe);
        }
    }

    private async Task<(TestPlayer First, TestPlayer Second)> JoinBoth(ClientType first, ClientType second)
    {
        return (await _game.Join(first, "Léa"), await _game.Join(second, "Noé 2", PlayerSkin.Astronaut));
    }

    private static async Task WaitUntilKnown(TestPlayer player, TestPlayer other, int kills = 0, int deaths = 0)
    {
        await Wait.Until(() => player.Find(other.Id) != null, $"{player.Name} knows {other.Name}");
        Assert.Equal(new DtoPlayerJoined(other.Id, other.Name, other.Skin, kills, deaths), player.Find(other.Id));
    }

    private static async Task WaitUntilSeen(TestPlayer player, TestPlayer other)
    {
        await Wait.Until(() => player.Sees(other), $"{player.Name} sees the movement of {other.Name}");
    }

    private static void CheckShot(DtoShot shot, TestPlayer shooter, Vector3 direction)
    {
        const float TOLERANCE = 0.01f;
        Assert.Equal(shooter.Id, shot.PlayerId);
        Assert.InRange(Vector3.Distance(_eye, shot.Position), 0, TOLERANCE);
        Assert.InRange(Vector3.Distance(direction, shot.Direction), 0, TOLERANCE);
    }
}
