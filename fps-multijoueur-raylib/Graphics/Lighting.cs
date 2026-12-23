namespace DeadOpsArcade3D.Graphics;

using System.Numerics;
using DeadOpsArcade3D.Helpers;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Services.Gameplay;
using static Raylib_cs.Raylib;

/// <summary>
///     The LEDs and their light. Everything is computed once, at load time
/// </summary>
public class Lighting
{
    #region Settings

    /// <summary>Minimum light, so nobody is invisible in the dark</summary>
    private static readonly Vector3 _ambient = new(0.40f, 0.41f, 0.48f);

    /// <summary>One LED colour per quarter of the map</summary>
    private static readonly Vector3[] _ledColors =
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

    private readonly IMapService _map;
    private readonly Psx _psx;
    private Vector3[,] _grid = new Vector3[0, 0];

    /// <summary>Creates the light of this map</summary>
    public Lighting(IMapService map, Psx psx)
    {
        _map = map;
        _psx = psx;
    }

    /// <summary>The LEDs on the walls</summary>
    public Led[] Leds { get; private set; } = Array.Empty<Led>();

    /// <summary>Light received by players and bullets, seen from above</summary>
    public Texture2D Texture { get; private set; }

    /// <summary>Places the LEDs and computes their light. Call once the map is loaded</summary>
    public void Load()
    {
        Leds = PlaceLeds();
        ComputeGrid();
    }

    /// <summary>Frees the texture</summary>
    public void Unload()
    {
        UnloadTexture(Texture);
    }

    /// <summary>Colour to give the weapon, based on the light at this position</summary>
    public Color Tint(Vector3 position)
    {
        int x = Math.Clamp((int)((position.X - MapService.Origin.X + 0.5f) * PER_CELL), 0, _grid.GetLength(0) - 1);
        int y = Math.Clamp((int)((position.Z - MapService.Origin.Z + 0.5f) * PER_CELL), 0, _grid.GetLength(1) - 1);
        Vector3 l = Vector3.Clamp(_grid[x, y] * 0.6f + new Vector3(0.3f) + new Vector3(1f, 0.8f, 0.5f) * _psx.MuzzleLight, Vector3.Zero, Vector3.One) * 255f;
        return new Color((byte)l.X, (byte)l.Y, (byte)l.Z, (byte)255);
    }

    /// <summary>Puts LEDs on the walls, far enough from each other. Always in the same places</summary>
    private Led[] PlaceLeds()
    {
        List<(Vector3 Position, Vector3 Normal)> spots = new();
        for (int x = 0; x < _map.Width; x++)
        for (int y = 0; y < _map.Depth; y++)
        {
            if (_map.IsWall(x, y)) continue;
            foreach ((int dx, int dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                if (_map.IsWall(x + dx, y + dy))
                    spots.Add((MapService.Origin + new Vector3(x + dx * 0.47f, 0.80f, y + dy * 0.47f), new Vector3(-dx, 0, -dy)));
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
            int quarter = (position.X - MapService.Origin.X > _map.Width / 2f ? 1 : 0) + (position.Z - MapService.Origin.Z > _map.Depth / 2f ? 2 : 0);
            result.Add(new Led(position, normal, _ledColors[quarter]));
        }
        return result.ToArray();
    }

    /// <summary>Light received at a point. testPoint: a point slightly inside the surface, used to test shadows</summary>
    public Vector3 Illuminate(Vector3 point, Vector3 normal, Vector3 testPoint)
    {
        Vector3 total = _ambient;
        foreach (Led led in Leds)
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

    private bool HasLineOfSight(Vector3 a, Vector3 b)
    {
        int steps = (int)(Vector3.Distance(a, b) / 0.08f) + 1;
        for (int i = 0; i <= steps; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, i / (float)steps);
            if (_map.IsWall(p.X, p.Z)) return false;
        }
        return true;
    }

    private void ComputeGrid()
    {
        int l = _map.Width * PER_CELL, h = _map.Depth * PER_CELL;
        _grid = new Vector3[l, h];
        ParallelHelper.For(l, x =>
        {
            for (int y = 0; y < h; y++)
            {
                Vector3 p = MapService.Origin + new Vector3((x + 0.5f) / PER_CELL - 0.5f, 0.35f, (y + 0.5f) / PER_CELL - 0.5f);
                _grid[x, y] = _map.IsWall(p.X, p.Z) ? _ambient : Illuminate(p, Vector3.Zero, p);
            }
        });

        Image image = GenImageColor(l, h, Color.Black);
        for (int x = 0; x < l; x++)
        for (int y = 0; y < h; y++)
            ImageDrawPixel(ref image, x, y, ToColor(_grid[x, y]));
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
}
