namespace DeadOpsArcade3D.Models.Entities;

using DeadOpsArcade3D.Models.Enums;

/// <summary>What the player asks for during one logic step</summary>
public struct PlayerInput
{
    /// <summary>Walks forward</summary>
    public bool Forward { get; set; }

    /// <summary>Walks backward</summary>
    public bool Backward { get; set; }

    /// <summary>Walks to the left</summary>
    public bool Left { get; set; }

    /// <summary>Walks to the right</summary>
    public bool Right { get; set; }

    /// <summary>Runs</summary>
    public bool Sprint { get; set; }

    /// <summary>Crouches</summary>
    public bool Crouch { get; set; }

    /// <summary>Jump key pressed, true for a single step</summary>
    public bool Jump { get; set; }

    /// <summary>Jump key still down: the player jumps again as soon as he lands</summary>
    public bool JumpHeld { get; set; }

    /// <summary>Fire button pressed, true for a single step</summary>
    public bool Fire { get; set; }

    /// <summary>Reload key pressed, true for a single step</summary>
    public bool Reload { get; set; }

    /// <summary>Requested emote, null if none</summary>
    public AnimationState? Emote { get; set; }
}
