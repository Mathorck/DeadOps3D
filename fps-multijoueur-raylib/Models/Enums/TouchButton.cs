namespace DeadOpsArcade3D.Models.Enums;

/// <summary>Buttons on the screen of a phone or a tablet, during a game</summary>
public enum TouchButton
{
    /// <summary>Fires once per press. Dragging from it also turns the camera</summary>
    Fire,

    /// <summary>Jumps</summary>
    Jump,

    /// <summary>Crouches, until the next press</summary>
    Crouch,

    /// <summary>Reloads the weapon</summary>
    Reload,

    /// <summary>Opens the emote wheel while it is held</summary>
    Emote,

    /// <summary>Opens the menu, once released</summary>
    Menu,

    /// <summary>Shows the list of players while it is held</summary>
    Scores
}
