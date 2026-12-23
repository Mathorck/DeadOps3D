namespace DeadOpsArcade3D.Models.Entities;

using System.Numerics;

/// <summary>One corner of a triangle</summary>
public readonly record struct Vertex
{
    /// <summary>Creates a vertex. Weights and bones are only used by animated models</summary>
    public Vertex(Vector3 position, Vector3 normal, Vector2 uv, Color color, Vector4 weights = default, Vector2 bones = default)
    {
        Position = position;
        Normal = normal;
        Uv = uv;
        Color = color;
        Weights = weights;
        Bones = bones;
    }

    /// <summary>Position in the model</summary>
    public Vector3 Position { get; init; }

    /// <summary>Direction the surface is facing</summary>
    public Vector3 Normal { get; init; }

    /// <summary>Position in the texture</summary>
    public Vector2 Uv { get; init; }

    /// <summary>Colour, or light received for the map</summary>
    public Color Color { get; init; }

    /// <summary>Weights of the 4 bones</summary>
    public Vector4 Weights { get; init; }

    /// <summary>Numbers of the 4 bones, packed two by two</summary>
    public Vector2 Bones { get; init; }
}
