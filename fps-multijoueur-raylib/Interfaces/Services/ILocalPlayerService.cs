namespace DeadOpsArcade3D.Interfaces.Services;

using System.Numerics;
using DeadOpsArcade3D.Models.Entities;

/// <summary>Rules of the player of this PC</summary>
public interface ILocalPlayerService
{
    /// <summary>The player of this PC</summary>
    LocalPlayer Player { get; }

    /// <summary>Puts the player at a random starting point, with full health</summary>
    void Spawn();

    /// <summary>Turns the head. Called every frame rather than every step, so the mouse stays precise</summary>
    /// <param name="right">Degrees to the right</param>
    /// <param name="down">Degrees down</param>
    void Look(float right, float down);

    /// <summary>Moves the player, with collisions</summary>
    void Move(in PlayerInput input);

    /// <summary>Chooses the animation the other players will see</summary>
    void Animate(in PlayerInput input);

    /// <summary>True if this point touches the player</summary>
    bool IsHit(Vector3 point, float margin);
}
