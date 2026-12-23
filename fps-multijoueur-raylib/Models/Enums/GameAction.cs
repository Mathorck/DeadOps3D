namespace DeadOpsArcade3D.Models.Enums;

/// <summary>Actions whose key can be changed in the settings</summary>
public enum GameAction
{
    /// <summary>Walks forward</summary>
    Forward,

    /// <summary>Walks backward</summary>
    Backward,

    /// <summary>Walks to the left</summary>
    Left,

    /// <summary>Walks to the right</summary>
    Right,

    /// <summary>Runs, while going forward</summary>
    Sprint,

    /// <summary>Jumps</summary>
    Jump,

    /// <summary>Crouches while the key is held</summary>
    Crouch,

    /// <summary>Reloads the weapon</summary>
    Reload,

    /// <summary>Shows the list of players</summary>
    PlayerList,

    /// <summary>Opens the emote wheel while the key is held</summary>
    Emote
}
