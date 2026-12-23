using System.Numerics;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Game;

/// <summary>
///     The LEDs and their light. Everything is computed once, at load time
/// </summary>
public static class Lighting
{
    #region Settings

    /// <summary>Minimum light, so nobody is invisible in the dark</summary>
    private static readonly Vector3 ambient = new(0.40f, 0.41f, 0.48f);

    /// <summary>One LED colour per quarter of the map</summary>
    private static readonly Vector3[] ledColors =
    {
        new(0.15f, 0.80f, 1.00f), // cyan
        new(1.00f, 0.22f, 0.70f), // pink
        new(1.00f, 0.52f, 0.12f), // orange
        new(0.35f, 1.00f, 0.35f)  // green
    };

    private const float LED_SPACING = 4.2f;
    private const float LED_RANGE = 8f;
    private const int PER_CELL = 4; // precision of the light received by players

    #endregion

    private readonly record struct Led(Vector3 Position, Vector3 Normal, Vector3 Color);

    private static Led[] leds = Array.Empty<Led>();
    private static Vector3[,] grid = new Vector3[0, 0];
    private static Mesh ledMesh;
    private static Material ledMaterial;

    /// <summary>Light received by players and bullets, seen from above</summary>
    public static Texture2D Texture { get; private set; }

    public static void Init()
    {
        leds = PlaceLeds();
        ComputeGrid();
        BuildLeds();
    }

    public static void Unload()
    {
        UnloadMesh(ledMesh);
        UnloadTexture(Texture);
    }

    public static void DrawLeds()
    {
        DrawMesh(ledMesh, ledMaterial, Matrix4x4.Identity);
    }

    /// <summary>Colour to give the weapon, based on the light at this position</summary>
    public static Color Tint(Vector3 position)
    {
        int x = Math.Clamp((int)((position.X - Map.MapPosition.X + 0.5f) * PER_CELL), 0, grid.GetLength(0) - 1);
        int y = Math.Clamp((int)((position.Z - Map.MapPosition.Z + 0.5f) * PER_CELL), 0, grid.GetLength(1) - 1);
        Vector3 l = Vector3.Clamp(grid[x, y] * 0.6f + new Vector3(0.3f) + new Vector3(1f, 0.8f, 0.5f) * Psx.MuzzleLight, Vector3.Zero, Vector3.One) * 255f;
        return new Color((byte)l.X, (byte)l.Y, (byte)l.Z, (byte)255);
    }

    /// <summary>Puts LEDs on the walls, far enough from each other. Always in the same places</summary>
    private static Led[] PlaceLeds()
    {
        List<(Vector3 Position, Vector3 Normal)> spots = new();
        for (int x = 0; x < Map.Width; x++)
        for (int y = 0; y < Map.Depth; y++)
        {
            if (Map.IsWall(x, y)) continue;
            foreach ((int dx, int dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                if (Map.IsWall(x + dx, y + dy))
                    spots.Add((Map.MapPosition + new Vector3(x + dx * 0.47f, 0.80f, y + dy * 0.47f), new Vector3(-dx, 0, -dy)));
        }

        List<Led> result = new();
        Random random = new(7);
        foreach ((Vector3 position, Vector3 normal) in spots.OrderBy(_ => random.Next()).ToList())
        {
            // An LED hidden behind a wall barely counts, otherwise some corners would stay dark
            if (result.Any(led =>
                {
                    float distance = Vector3.Distance(led.Position, position);
                    return distance < 1.8f || (distance < LED_SPACING && HasLineOfSight(position + normal * 0.12f, led.Position + led.Normal * 0.12f));
                })) continue;
            int quarter = (position.X - Map.MapPosition.X > Map.Width / 2f ? 1 : 0) + (position.Z - Map.MapPosition.Z > Map.Depth / 2f ? 2 : 0);
            result.Add(new Led(position, normal, ledColors[quarter]));
        }
        return result.ToArray();
    }

    /// <summary>Light received at a point. testPoint: a point slightly inside the surface, used to test shadows</summary>
    public static Vector3 Illuminate(Vector3 point, Vector3 normal, Vector3 testPoint)
    {
        Vector3 total = ambient;
        foreach (Led led in leds)
        {
            Vector3 source = led.Position + led.Normal * 0.12f;
            Vector3 toLight = source - point;
            float distanceSquared = toLight.LengthSquared();
            if (distanceSquared > LED_RANGE * LED_RANGE) continue;

            float angle = normal == Vector3.Zero ? 0.7f : 0.3f + 0.7f * MathF.Max(Vector3.Dot(normal, toLight) / MathF.Max(MathF.Sqrt(distanceSquared), 0.01f), 0);
            float falloff = 1 - distanceSquared / (LED_RANGE * LED_RANGE);
            float strength = 2.1f * angle * falloff * falloff / (1 + 0.9f * distanceSquared);
            if (strength < 0.004f || !HasLineOfSight(testPoint, source)) continue;
            total += led.Color * strength;
        }
        return Vector3.Min(total, new Vector3(2f));
    }

    private static bool HasLineOfSight(Vector3 a, Vector3 b)
    {
        int steps = (int)(Vector3.Distance(a, b) / 0.08f) + 1;
        for (int i = 0; i <= steps; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, i / (float)steps);
            if (Map.IsWall(p.X, p.Z)) return false;
        }
        return true;
    }

    private static void ComputeGrid()
    {
        int l = Map.Width * PER_CELL, h = Map.Depth * PER_CELL;
        grid = new Vector3[l, h];
        Parallel.For(0, l, x =>
        {
            for (int y = 0; y < h; y++)
            {
                Vector3 p = Map.MapPosition + new Vector3((x + 0.5f) / PER_CELL - 0.5f, 0.35f, (y + 0.5f) / PER_CELL - 0.5f);
                grid[x, y] = Map.IsWall(p.X, p.Z) ? ambient : Illuminate(p, Vector3.Zero, p);
            }
        });

        Image image = GenImageColor(l, h, Color.Black);
        for (int x = 0; x < l; x++)
        for (int y = 0; y < h; y++)
            ImageDrawPixel(ref image, x, y, ToColor(grid[x, y]));
        Texture = LoadTextureFromImage(image);
        SetTextureFilter(Texture, TextureFilter.Bilinear);
        UnloadImage(image);
    }

    /// <summary>Light goes from 0 to 2, a colour from 0 to 1</summary>
    public static Color ToColor(Vector3 l)
    {
        l = Vector3.Clamp(l / 2f, Vector3.Zero, Vector3.One) * 255f;
        return new Color((byte)l.X, (byte)l.Y, (byte)l.Z, (byte)255);
    }

    private static void BuildLeds()
    {
        MeshBuilder builder = new();
        foreach (Led led in leds)
        {
            Vector3 side = Vector3.Cross(led.Normal, Vector3.UnitY);
            // Dark mount, then the lit tube
            AddBox(builder, led.Position - led.Normal * 0.005f, side * 0.40f, new Vector3(0, 0.045f, 0), led.Normal * 0.025f, new Color(14, 14, 18, 255));
            AddBox(builder, led.Position + led.Normal * 0.025f, side * 0.36f, new Vector3(0, 0.022f, 0), led.Normal * 0.015f,
                ToColor(Vector3.Lerp(led.Color, Vector3.One, 0.22f) * 2f));
        }
        ledMesh = builder.Build();
        ledMaterial = MeshBuilder.CreateMaterial(Psx.MapShader);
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
