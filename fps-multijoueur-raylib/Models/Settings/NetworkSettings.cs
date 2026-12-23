namespace DeadOpsArcade3D.Models.Settings;

/// <summary>Values that must be the same on every PC</summary>
public static class NetworkSettings
{
    /// <summary>TCP port of the game</summary>
    public const int GAME_PORT = 3855;

    /// <summary>UDP port used to find the games on the network</summary>
    public const int DISCOVERY_PORT = GAME_PORT + 1;

    /// <summary>Maximum length of a server name</summary>
    public const int MAX_SERVER_NAME_LENGTH = 20;
}
