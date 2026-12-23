namespace DeadOpsArcade3D.Interfaces.Services;

/// <summary>Applies the settings to the window and to the sound</summary>
public interface IDisplayService
{
    /// <summary>False in a browser: the size is decided by the page, and the game cannot be closed</summary>
    bool HasWindow { get; }

    /// <summary>True if the player clicked on the cross of the window</summary>
    bool IsCloseRequested { get; }

    /// <summary>True if the system took the mouse back during a game, as a browser does with Escape</summary>
    bool IsMouseLost { get; }

    /// <summary>True on a phone or a tablet: there is no mouse and no keyboard</summary>
    bool IsTouch { get; }

    /// <summary>True if this browser refuses every connection to a PC of the network, as all those of an iPhone do from a secure page</summary>
    bool IsNetworkBlocked { get; }

    /// <summary>Opens the window and the sound</summary>
    void Open();

    /// <summary>Saves the settings, then closes the window and the sound</summary>
    void Close();

    /// <summary>Applies the settings after a change</summary>
    void Apply();

    /// <summary>Call once per frame on every screen</summary>
    void Update();
}
