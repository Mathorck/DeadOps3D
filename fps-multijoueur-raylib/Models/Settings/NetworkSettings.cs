namespace DeadOpsArcade3D.Models.Settings;

/// <summary>Values that must be the same on every PC</summary>
public static class NetworkSettings
{
    /// <summary>TCP port of the game</summary>
    public const int GAME_PORT = 3855;

    /// <summary>UDP port used to find the games on the network</summary>
    public const int DISCOVERY_PORT = GAME_PORT + 1;

    /// <summary>First line sent by the PC version, so the server knows at once that this is not a browser</summary>
    public const string PC_GREETING = "DEADOPS";

    /// <summary>Address of the web version</summary>
    public const string WEB_URL = "https://mathorck.github.io/fps-multijoueur-raylib/";

    /// <summary>Maximum length of a server name</summary>
    public const int MAX_SERVER_NAME_LENGTH = 20;
}
