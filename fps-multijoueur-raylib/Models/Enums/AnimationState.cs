namespace DeadOpsArcade3D.Models.Enums;

/// <summary>Animations of the characters, in the same order as in their .glb files</summary>
public enum AnimationState
{
    /// <summary>Dance emote</summary>
    Dance,

    /// <summary>Falls to the ground</summary>
    Death,

    /// <summary>Does not move</summary>
    Idle,

    /// <summary>Jumps on the spot</summary>
    Jump,

    /// <summary>Shakes the head</summary>
    No,

    /// <summary>Punches, also used when shooting</summary>
    Punch,

    /// <summary>Runs</summary>
    Run,

    /// <summary>Sits down</summary>
    Sit,

    /// <summary>Stands up</summary>
    StandUp,

    /// <summary>Thumbs up emote</summary>
    ThumbsUp,

    /// <summary>Walks</summary>
    Walk,

    /// <summary>Jumps while walking</summary>
    WalkJump,

    /// <summary>Waves a hand</summary>
    Wave,

    /// <summary>Nods the head</summary>
    Yes
}
