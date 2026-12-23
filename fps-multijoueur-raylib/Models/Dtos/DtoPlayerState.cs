namespace DeadOpsArcade3D.Models.Dtos;

using System.Numerics;
using DeadOpsArcade3D.Models.Enums;

/// <summary>Another player, as described by the server</summary>
public readonly record struct DtoPlayerState
{
    /// <summary>Creates the state of a player</summary>
    public DtoPlayerState(int id, Vector3 position, Vector3 direction, string nickname, bool fired, AnimationState animation, int frame,
        PlayerSkin skin, float feet)
    {
        Id = id;
        Position = position;
        Direction = direction;
        Nickname = nickname;
        Fired = fired;
        Animation = animation;
        Frame = frame;
        Skin = skin;
        Feet = feet;
    }

    /// <summary>Number given by the server</summary>
    public int Id { get; }

    /// <summary>Position of the eyes</summary>
    public Vector3 Position { get; }

    /// <summary>Look direction (length 1)</summary>
    public Vector3 Direction { get; }

    /// <summary>Name chosen by the player</summary>
    public string Nickname { get; }

    /// <summary>True if the player fired since the previous message</summary>
    public bool Fired { get; }

    /// <summary>Animation in progress</summary>
    public AnimationState Animation { get; }

    /// <summary>Frame of the animation</summary>
    public int Frame { get; }

    /// <summary>Character chosen by the player</summary>
    public PlayerSkin Skin { get; }

    /// <summary>Height of the feet above the ground, more than 0 during a jump</summary>
    public float Feet { get; }
}
