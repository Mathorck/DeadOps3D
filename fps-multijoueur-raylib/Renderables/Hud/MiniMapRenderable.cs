namespace DeadOpsArcade3D.Renderables.Hud;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Renderables.Widgets;
using DeadOpsArcade3D.Services.Gameplay;
using static Raylib_cs.Raylib;

/// <summary>Draws the map in the corner: the floor with the light of the LEDs, the walls, and what the player sees</summary>
public class MiniMapRenderable : IRenderable
{
    private const float CELL_SIZE = 5, MARGIN = 20, PADDING = 5; // in pixels of the HUD
    private const float ARROW_SIZE = 8;

    private const int RAYS = 48;
    private const float VIEW_DISTANCE = 9, RAY_STEP = 0.1f; // in cells
    private const float VIEW_ALPHA = 0.65f;

    private static readonly Color _wallColor = new(112, 118, 144, 255);

    private readonly LocalPlayer _player;
    private readonly IMapService _map;
    private readonly Lighting _lighting;
    private Texture2D _walls;

    /// <summary>Creates the map</summary>
    /// <param name="localPlayer">Shown by the arrow</param>
    /// <param name="map">Walls</param>
    /// <param name="lighting">Colours of the floor</param>
    public MiniMapRenderable(ILocalPlayerService localPlayer, IMapService map, Lighting lighting)
    {
        _player = localPlayer.Player;
        _map = map;
        _lighting = lighting;
    }

    /// <summary>Where the map is on the screen, with its border</summary>
    public Rectangle Area
    {
        get
        {
            int cell = CellSize, margin = ToPixels(MARGIN), padding = 2 * ToPixels(PADDING);
            int width = _map.Width * cell + padding;
            return new Rectangle(GetScreenWidth() - width - margin, margin, width, _map.Depth * cell + padding);
        }
    }

    // A whole number of pixels, so all the cells have the same size
    private static int CellSize => Math.Max(1, ToPixels(CELL_SIZE));

    /// <inheritdoc />
    public void Load()
    {
        Image image = GenImageColor(_map.Width, _map.Depth, Color.Blank);
        for (int x = 0; x < _map.Width; x++)
        for (int y = 0; y < _map.Depth; y++)
            if (_map.IsWall(x, y))
                ImageDrawPixel(ref image, x, y, _wallColor);
        _walls = LoadTextureFromImage(image);
        UnloadImage(image);
    }

    /// <inheritdoc />
    public void Draw(in Frame frame)
    {
        Rectangle area = Area;
        int cell = CellSize, padding = ToPixels(PADDING);
        Vector2 corner = new(area.X + padding, area.Y + padding);
        UiLayout.DrawCutRectangle(area, padding, UiColors.Panel);

        Texture2D light = _lighting.Texture;
        DrawTexturePro(light, new Rectangle(0, 0, light.Width, light.Height),
            new Rectangle(corner.X, corner.Y, _map.Width * cell, _map.Depth * cell), Vector2.Zero, 0, Color.White);

        // Between two logic steps, like the camera
        Vector2 player = new(frame.Eye.X - MapService.Origin.X + 0.5f, frame.Eye.Z - MapService.Origin.Z + 0.5f);
        float angle = MathF.Atan2(_player.Direction.Z, _player.Direction.X);
        DrawView(corner, cell, player, angle, frame.Camera.FovY);
        DrawTextureEx(_walls, corner, 0, cell, Color.White);
        DrawArrow(corner + player * cell, angle);
    }

    /// <inheritdoc />
    public void Unload()
    {
        UnloadTexture(_walls);
    }

    private static int ToPixels(float size)
    {
        return (int)MathF.Round(size * UiLayout.HudScale);
    }

    /// <summary>What the player sees, until the first wall</summary>
    private void DrawView(Vector2 corner, int cell, Vector2 player, float angle, float verticalFov)
    {
        float halfAngle = MathF.Atan(MathF.Tan(verticalFov * MathF.PI / 360f) * GetScreenWidth() / Math.Max(1, GetScreenHeight()));
        Color near = ColorAlpha(Color.White, VIEW_ALPHA);
        Vector2 center = corner + player * cell, previous = default;
        float previousStrength = 0;
        Rlgl.Begin(DrawMode.Triangles);
        for (int i = 0; i <= RAYS; i++)
        {
            (float sin, float cos) = MathF.SinCos(angle + halfAngle * (1 - 2f * i / RAYS));
            Vector2 direction = new(cos, sin);
            float distance = GetDistance(player, direction), strength = 1 - distance / VIEW_DISTANCE;
            Vector2 end = center + direction * distance * cell;
            if (i > 0)
            {
                AddPoint(center, near);
                AddPoint(previous, ColorAlpha(near, VIEW_ALPHA * previousStrength));
                AddPoint(end, ColorAlpha(near, VIEW_ALPHA * strength));
            }
            previous = end;
            previousStrength = strength;
        }
        Rlgl.End();
    }

    private float GetDistance(Vector2 start, Vector2 direction)
    {
        for (float distance = 0; distance < VIEW_DISTANCE; distance += RAY_STEP)
        {
            Vector2 point = start + direction * distance;
            if (_map.IsWall((int)MathF.Floor(point.X), (int)MathF.Floor(point.Y))) return distance;
        }
        return VIEW_DISTANCE;
    }

    private static void AddPoint(Vector2 point, Color color)
    {
        Rlgl.Color4ub(color.R, color.G, color.B, color.A);
        Rlgl.Vertex2f(point.X, point.Y);
    }

    private static void DrawArrow(Vector2 center, float angle)
    {
        float size = ARROW_SIZE * UiLayout.HudScale;
        DrawArrow(center, angle, size * 1.5f, UiColors.Dark); // outline, to stay visible over the walls
        DrawArrow(center, angle, size, UiColors.Text);
    }

    private static void DrawArrow(Vector2 center, float angle, float size, Color color)
    {
        Vector2 forward = new(MathF.Cos(angle), MathF.Sin(angle)), side = new(-forward.Y, forward.X);
        Vector2 back = center - forward * size * 0.6f;
        DrawTriangle(center + forward * size * 0.8f, back - side * size * 0.6f, back + side * size * 0.6f, color);
    }
}
