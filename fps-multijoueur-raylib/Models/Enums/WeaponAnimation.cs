namespace DeadOpsArcade3D.Models.Enums;

/// <summary>Animations of the first-person weapon, in the same order as in scattergun.glb</summary>
public enum WeaponAnimation
{
    /// <summary>The player does not move</summary>
    Idle,

    /// <summary>The player walks</summary>
    Walk,

    /// <summary>One shot</summary>
    Fire,

    /// <summary>Changes the magazine</summary>
    Reload,

    /// <summary>Takes out the weapon</summary>
    Draw
}
