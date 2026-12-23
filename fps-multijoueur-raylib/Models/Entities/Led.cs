namespace DeadOpsArcade3D.Models.Entities;

using System.Numerics;

/// <summary>An LED tube on a wall</summary>
public readonly record struct Led
{
    /// <summary>Creates an LED</summary>
    public Led(Vector3 position, Vector3 normal, Vector3 color)
    {
        Position = position;
        Normal = normal;
        Color = color;
    }

    /// <summary>Middle of the tube</summary>
    public Vector3 Position { get; }

    /// <summary>Direction away from the wall</summary>
    public Vector3 Normal { get; }

    /// <summary>Colour of the light, each part between 0 and 1</summary>
    public Vector3 Color { get; }
}
