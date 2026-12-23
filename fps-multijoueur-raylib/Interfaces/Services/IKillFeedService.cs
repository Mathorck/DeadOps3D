namespace DeadOpsArcade3D.Interfaces.Services;

using DeadOpsArcade3D.Models.Entities;

/// <summary>The latest kills of the game</summary>
public interface IKillFeedService : IUpdatable
{
    /// <summary>The latest kills, the newest first. The old ones disappear by themselves</summary>
    IReadOnlyList<KillMessage> Messages { get; }

    /// <summary>Adds a kill</summary>
    void Add(KillMessage message);
}
