namespace DeadOpsArcade3D.Models.Entities;

using System.Numerics;
using DeadOpsArcade3D.Models.Enums;

/// <summary>Another player, as shown on this PC</summary>
public class Player
{
    /// <summary>Creates a player whose position is not known yet</summary>
    /// <param name="id">Number given by the server</param>
    /// <param name="nickname">Name chosen by the player</param>
    /// <param name="skin">Character chosen by the player</param>
    public Player(int id, string nickname, PlayerSkin skin)
    {
        Id = id;
        Nickname = nickname;
        Skin = skin;
    }

    /// <summary>Number given by the server</summary>
    public int Id { get; }

    /// <summary>Name chosen by the player</summary>
    public string Nickname { get; }

    /// <summary>Character chosen by the player</summary>
    public PlayerSkin Skin { get; }

    /// <summary>Position now</summary>
    public Vector3 Position { get; set; }

    /// <summary>Position at the previous step, to draw smoothly between the two</summary>
    public Vector3 PreviousPosition { get; set; }

    /// <summary>Last position received: the player glides towards it</summary>
    public Vector3 ServerPosition { get; set; }

    /// <summary>Height of the feet above the ground now</summary>
    public float Feet { get; set; }

    /// <summary>Height of the feet at the previous step</summary>
    public float PreviousFeet { get; set; }

    /// <summary>Last height of the feet received</summary>
    public float ServerFeet { get; set; }

    /// <summary>Number of players killed, counted by the server</summary>
    public int Kills { get; set; }

    /// <summary>Number of deaths, counted by the server</summary>
    public int Deaths { get; set; }

    /// <summary>Angle the player is facing, in radians</summary>
    public float Angle { get; set; }

    /// <summary>Animation in progress</summary>
    public AnimationState Animation { get; set; }

    /// <summary>Frame of the animation</summary>
    public int AnimationFrame { get; set; }
}
