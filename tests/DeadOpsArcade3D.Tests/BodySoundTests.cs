namespace DeadOpsArcade3D.Tests;

using System.Numerics;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Services.Audio;

/// <summary>What the players are heard doing</summary>
public class BodySoundTests
{
    private readonly BodySoundTracker _tracker = new();

    /// <summary>A player who runs makes about 5 steps per second, but none when he crouches or stands still</summary>
    [Theory]
    [InlineData(0.05f, false, 4, 5)]
    [InlineData(0.017f, true, 0, 0)]
    [InlineData(0, false, 0, 0)]
    public void Steps_follow_the_speed(float speed, bool isCrouching, int least, int most)
    {
        int steps = 0;
        for (int i = 0; i < 61; i++)
            if (_tracker.Update(new Vector3(i * speed, 0.4f, 0), 0, isCrouching) == BodySound.Step) steps++;
        Assert.InRange(steps, least, most);
    }

    /// <summary>A jump is heard at its start and at its end, without steps between the two</summary>
    [Fact]
    public void A_jump_has_a_start_and_an_end()
    {
        List<BodySound> sounds = new();
        for (int i = 0; i < 40; i++) sounds.Add(_tracker.Update(new Vector3(i * 0.05f, 0, 0), i is > 0 and < 39 ? 0.2f : 0, false));
        Assert.Equal(new[] { BodySound.Jump, BodySound.Land }, sounds.Where(sound => sound != BodySound.None));
    }

    /// <summary>A player who starts again somewhere else, even during a jump, is not heard landing</summary>
    [Fact]
    public void A_new_start_is_silent()
    {
        _tracker.Update(Vector3.Zero, 0, false);
        _tracker.Update(Vector3.Zero, 0.2f, false);
        Assert.Equal(BodySound.None, _tracker.Update(new Vector3(10, 0, 5), 0, false));
    }
}
