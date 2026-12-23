namespace DeadOpsArcade3D.Renderables.World;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Models.Entities;
using static Raylib_cs.Raylib;

/// <summary>Draws the LED tubes. Their light is computed by Lighting</summary>
public class LedRenderable : IRenderable
{
    private readonly Psx _psx;
    private readonly Lighting _lighting;
    private Mesh _mesh;
    private Material _material;

    /// <summary>Creates the LEDs</summary>
    public LedRenderable(Psx psx, Lighting lighting)
    {
        _psx = psx;
        _lighting = lighting;
    }

    /// <inheritdoc />
    public void Load()
    {
        MeshBuilder builder = new();
        foreach (Led led in _lighting.Leds)
        {
            Vector3 side = Vector3.Cross(led.Normal, Vector3.UnitY);
            // Dark mount, then the lit tube
            AddBox(builder, led.Position - led.Normal * 0.005f, side * 0.40f, new Vector3(0, 0.045f, 0), led.Normal * 0.025f, new Color(14, 14, 18, 255));
            AddBox(builder, led.Position + led.Normal * 0.025f, side * 0.36f, new Vector3(0, 0.022f, 0), led.Normal * 0.015f,
                Lighting.ToColor(Vector3.Lerp(led.Color, Vector3.One, 0.22f) * 2f));
        }
        _mesh = builder.Build();
        _material = MeshBuilder.CreateMaterial(_psx.MapShader);
    }

    /// <inheritdoc />
    public void Draw(in Frame frame)
    {
        DrawMesh(_mesh, _material, Matrix4x4.Identity);
    }

    /// <inheritdoc />
    public void Unload()
    {
        UnloadMesh(_mesh);
    }

    private static void AddBox(MeshBuilder builder, Vector3 center, Vector3 x, Vector3 y, Vector3 z, Color color)
    {
        foreach ((Vector3 n, Vector3 u, Vector3 v) in new[] { (x, y, z), (-x, y, z), (y, x, z), (-y, x, z), (z, x, y), (-z, x, y) })
        {
            Vector3 a = center + n - u - v, b = center + n + u - v, c = center + n + u + v, d = center + n - u + v;
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0) (b, d) = (d, b);
            foreach (Vector3 p in new[] { a, b, c, a, c, d })
                builder.AddVertex(new Vertex(p, Vector3.Normalize(n), Vector2.Zero, color));
        }
    }
}
