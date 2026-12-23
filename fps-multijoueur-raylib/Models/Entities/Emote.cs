namespace DeadOpsArcade3D.Models.Entities;

using DeadOpsArcade3D.Models.Enums;

/// <summary>An animation the player can choose to show to the others</summary>
public class Emote
{
    /// <summary>Creates an emote</summary>
    public Emote(AnimationState animation, string name, float duration, bool isRepeated = false)
    {
        Animation = animation;
        Name = name;
        Duration = duration;
        IsRepeated = isRepeated;
    }

    /// <summary>Animation of the character</summary>
    public AnimationState Animation { get; }

    /// <summary>Name shown to the player</summary>
    public string Name { get; }

    /// <summary>Length of the animation, in seconds</summary>
    public float Duration { get; }

    /// <summary>True if the animation starts again until the player does something else</summary>
    public bool IsRepeated { get; }
}
