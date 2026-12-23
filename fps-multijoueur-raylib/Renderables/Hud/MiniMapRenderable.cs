namespace DeadOpsArcade3D.Renderables.Hud;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Renderables.Widgets;
using DeadOpsArcade3D.Services.Gameplay;
using static Raylib_cs.Raylib;

/// <summary>Draws the map in the corner, with the position of the player</summary>
public class MiniMapRenderable : IRenderable
{
    private const float CELL_SIZE = 4, MARGIN = 20; // in pixels of the HUD

    private readonly LocalPlayer _player;
    private Texture2D _texture;

    /// <summary>Creates the map</summary>
    public MiniMapRenderable(ILocalPlayerService localPlayer)
    {
        _player = localPlayer.Player;
    }

    /// <summary>Where the map is on the screen</summary>
    public Rectangle Area
    {
        get
        {
            int cell = CellSize, margin = (int)MathF.Round(MARGIN * UiLayout.HudScale);
            return new Rectangle(GetScreenWidth() - _texture.Width * cell - margin, margin, _texture.Width * cell, _texture.Height * cell);
        }
    }

    // A whole number of pixels, so all the cells have the same size
    private static int CellSize => Math.Max(1, (int)MathF.Round(CELL_SIZE * UiLayout.HudScale));

    /// <inheritdoc />
    public void Load()
    {
        _texture = LoadTexture(MapFile.PATH);
    }

    /// <inheritdoc />
    public void Draw(in Frame frame)
    {
        Rectangle area = Area;
        int cell = CellSize, x = (int)area.X, y = (int)area.Y;
        DrawTextureEx(_texture, new Vector2(x, y), 0.0f, cell, Color.White);
        DrawRectangleLines(x, y, (int)area.Width, (int)area.Height, Color.Green);

        int cellX = (int)(_player.Position.X - MapService.Origin.X + 0.5f);
        int cellY = (int)(_player.Position.Z - MapService.Origin.Z + 0.5f);
        DrawRectangle(x + cellX * cell, y + cellY * cell, cell, cell, Color.Red);
    }

    /// <inheritdoc />
    public void Unload()
    {
        UnloadTexture(_texture);
    }
}
