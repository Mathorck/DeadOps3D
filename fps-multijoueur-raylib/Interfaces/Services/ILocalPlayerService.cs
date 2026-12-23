namespace DeadOpsArcade3D.Interfaces.Services;

using System.Numerics;
using DeadOpsArcade3D.Models.Entities;

/// <summary>Rules of the player of this PC</summary>
public interface ILocalPlayerService
{
    /// <summary>The player of this PC</summary>
    LocalPlayer Player { get; }

    /// <summary>Puts the player at a starting point, with full health</summary>
    /// <param name="others">Positions of the other players: the starting point is as far as possible from them</param>
    void Spawn(IEnumerable<Vector3> others);

    /// <summary>Turns the head. Called every frame rather than every step, so the mouse stays precise</summary>
    /// <param name="right">Degrees to the right</param>
    /// <param name="down">Degrees down</param>
    void Look(float right, float down);

    /// <summary>Moves the player by one step, with collisions, jump and crouch</summary>
    void Move(in PlayerInput input);

    /// <summary>Chooses the animation the other players will see</summary>
    void Animate(in PlayerInput input);

    /// <summary>True if this point touches the player</summary>
    bool IsHit(Vector3 point, float margin);
}
