namespace DeadOpsArcade3D.Interfaces.Services;

using System.Numerics;
using DeadOpsArcade3D.Models.Entities;

/// <summary>The bullets in flight</summary>
public interface IBulletService : IUpdatable
{
    /// <summary>A shot was fired from this position, by anyone</summary>
    event Action<Vector3>? ShotHeard;

    /// <summary>The bullets in flight</summary>
    IReadOnlyList<Bullet> Bullets { get; }

    /// <summary>Adds a bullet</summary>
    /// <param name="eye">Position of the eyes of the player who fires</param>
    /// <param name="direction">Where it goes (length 1)</param>
    /// <param name="sender">Player who fired, null for the local player</param>
    void Fire(Vector3 eye, Vector3 direction, Player? sender);
}
