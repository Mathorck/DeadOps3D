namespace DeadOpsArcade3D.Models.Enums;

/// <summary>What comes after a screen</summary>
public enum NextScreen
{
    /// <summary>Closes the window</summary>
    Quit,

    /// <summary>Shows the launcher</summary>
    Launcher,

    /// <summary>Connected to a server, the game can start</summary>
    Game,

    /// <summary>Closes the window but keeps the server running</summary>
    ServerOnly
}
