namespace DeadOpsArcade3D.Models.Dtos;

using System.Numerics;
using DeadOpsArcade3D.Models.Enums;

/// <summary>Position and animation of another player at one moment</summary>
public readonly record struct DtoPlayerState
{
    /// <summary>Creates the state of a player</summary>
    public DtoPlayerState(int id, Vector3 position, Vector3 direction, AnimationState animation, int frame, float feet)
    {
        Id = id;
        Position = position;
        Direction = direction;
        Animation = animation;
        Frame = frame;
        Feet = feet;
    }

    /// <summary>Number given by the server</summary>
    public int Id { get; }

    /// <summary>Position of the eyes</summary>
    public Vector3 Position { get; }

    /// <summary>Look direction (length 1)</summary>
    public Vector3 Direction { get; }

    /// <summary>Animation in progress</summary>
    public AnimationState Animation { get; }

    /// <summary>Frame of the animation</summary>
    public int Frame { get; }

    /// <summary>Height of the feet above the ground, more than 0 during a jump</summary>
    public float Feet { get; }
}
