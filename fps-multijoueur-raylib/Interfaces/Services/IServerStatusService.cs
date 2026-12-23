namespace DeadOpsArcade3D.Interfaces.Services;

using DeadOpsArcade3D.Models.Enums;

/// <summary>Tells whether the main server is online</summary>
public interface IServerStatusService
{
    /// <summary>Last known state</summary>
    ServerState State { get; }

    /// <summary>Number of players, when the server is online</summary>
    int PlayerCount { get; }

    /// <summary>Asks the server again from time to time, without waiting for its answer. Call it at each frame</summary>
    void Update();
}
