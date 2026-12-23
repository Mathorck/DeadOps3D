namespace DeadOpsArcade3D.Models.Enums;

/// <summary>What is known about the main server</summary>
public enum ServerState
{
    /// <summary>No answer yet</summary>
    Unknown,

    /// <summary>It can be joined</summary>
    Online,

    /// <summary>It runs, but with another version of the game</summary>
    OtherVersion,

    /// <summary>It does not answer</summary>
    Offline
}
