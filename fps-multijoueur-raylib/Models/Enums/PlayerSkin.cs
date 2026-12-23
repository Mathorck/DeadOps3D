namespace DeadOpsArcade3D.Models.Enums;

/// <summary>
///     Characters a player can choose. The number is sent over the network: add new ones at the end.
///     Each one is a file with the same name in ressources/model3d/character, with the animations of AnimationState
/// </summary>
public enum PlayerSkin
{
    /// <summary>The original robot</summary>
    Robot,

    /// <summary>An astronaut</summary>
    Astronaut,

    /// <summary>An octopus</summary>
    Octopus,

    /// <summary>A bodybuilder with a moustache</summary>
    Costaud
}
