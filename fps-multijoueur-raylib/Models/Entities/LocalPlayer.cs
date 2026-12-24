namespace DeadOpsArcade3D.Models.Entities;

using System.Numerics;
using DeadOpsArcade3D.Models.Enums;

/// <summary>The player of this PC</summary>
public class LocalPlayer
{
    /// <summary>Health of a new player</summary>
    public const float MAX_HEALTH = 100f;

    /// <summary>Number of bullets in a full magazine</summary>
    public const int MAGAZINE_SIZE = 30;

    private const float WALKING_DISTANCE = 0.005f; // per step, less is the end of a slide

    /// <summary>Creates a player with full health and a full magazine</summary>
    /// <param name="name">Name shown to the others</param>
    /// <param name="skin">Character the others see</param>
    public LocalPlayer(string name, PlayerSkin skin)
    {
        Name = name;
        Skin = skin;
    }

    /// <summary>Name shown to the others</summary>
    public string Name { get; }

    /// <summary>Character the others see</summary>
    public PlayerSkin Skin { get; }

    /// <summary>Position of the eyes</summary>
    public Vector3 Position { get; set; }

    /// <summary>Position at the previous step, to draw smoothly between the two</summary>
    public Vector3 PreviousPosition { get; set; }

    /// <summary>Height of the feet above the ground, more than 0 during a jump</summary>
    public float Feet { get; set; }

    /// <summary>True while the crouch key is held</summary>
    public bool IsCrouching { get; set; }

    /// <summary>True if the feet touch the ground</summary>
    public bool IsOnGround => Feet <= 0;

    /// <summary>Look direction (length 1)</summary>
    public Vector3 Direction { get; set; }

    /// <summary>Health left</summary>
    public float Health { get; set; } = MAX_HEALTH;

    /// <summary>Id of the last player whose bullet hurt this one, null if there is none since the last start</summary>
    public int? LastAttackerId { get; set; }

    /// <summary>Bullets left in the magazine</summary>
    public int Ammo { get; set; } = MAGAZINE_SIZE;

    /// <summary>Number of players killed, counted by the server</summary>
    public int Kills { get; set; }

    /// <summary>Number of deaths, counted by the server</summary>
    public int Deaths { get; set; }

    /// <summary>Animation the other players see</summary>
    public AnimationState Animation { get; set; } = AnimationState.Idle;

    /// <summary>Frame of the animation</summary>
    public int AnimationFrame { get; set; }

    /// <summary>True if the player walked during the last step</summary>
    public bool IsWalking => IsOnGround &&
                             new Vector2(Position.X - PreviousPosition.X, Position.Z - PreviousPosition.Z).Length() > WALKING_DISTANCE;
}
