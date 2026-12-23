namespace DeadOpsArcade3D.Models.Entities;

using System.Numerics;

/// <summary>What the renderables need to know about the image being drawn</summary>
public readonly record struct Frame
{
    /// <summary>Creates a frame</summary>
    public Frame(float alpha, Camera3D camera)
    {
        Alpha = alpha;
        Camera = camera;
    }

    /// <summary>Between 0 and 1: how far we are between the last two logic steps</summary>
    public float Alpha { get; }

    /// <summary>Point of view of the player</summary>
    public Camera3D Camera { get; }

    /// <summary>Position of the player's eyes</summary>
    public Vector3 Eye => Camera.Position;
}
