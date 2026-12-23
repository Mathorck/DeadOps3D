namespace DeadOpsArcade3D.Launcher;

public enum LauncherPage
{
    Host,
    Play,
    Settings
}

/// <summary>What the player chose in the launcher</summary>
public enum LauncherResult
{
    Quit,

    /// <summary>Connected to a server, the game can start</summary>
    Play,

    /// <summary>The server is running, without a game on this PC</summary>
    ServerOnly
}
