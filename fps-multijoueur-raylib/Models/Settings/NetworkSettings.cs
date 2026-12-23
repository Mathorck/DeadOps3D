namespace DeadOpsArcade3D.Models.Settings;

/// <summary>Values that must be the same on every PC</summary>
public static class NetworkSettings
{
    /// <summary>
    ///     Increase it when the format of the messages changes: different versions do not see each other.
    ///     The web version updates itself while the host may still have an old game
    /// </summary>
    public const int PROTOCOL_VERSION = 6; // 2: skin, 3: height of the feet, 4: greeting, 5: UDP and kills, 6: movements in bytes

    /// <summary>Port of the game: TCP for the events, UDP for the movements</summary>
    public const int GAME_PORT = 3855;

    /// <summary>UDP port used to find the games on the network</summary>
    public const int DISCOVERY_PORT = GAME_PORT + 1;

    /// <summary>Public server, behind a reverse proxy that gives it a secure address</summary>
    public const string ONLINE_HOST = "deadops.mmonnier.me";

    /// <summary>Path that gives the state of a server, without joining it</summary>
    public const string STATUS_PATH = "/status";

    /// <summary>Address of the web version</summary>
    public const string WEB_URL = "https://mathorck.github.io/DeadOps3D/";

    /// <summary>Maximum length of a server name</summary>
    public const int MAX_SERVER_NAME_LENGTH = 20;

    /// <summary>First line sent by the PC version, so the server knows at once that this is not a browser</summary>
    public static readonly string PcGreeting = $"DEADOPS|{PROTOCOL_VERSION}";

    /// <summary>What a browser asks for, after the address and the port</summary>
    public static readonly string WebPath = $"/?v={PROTOCOL_VERSION}";
}
