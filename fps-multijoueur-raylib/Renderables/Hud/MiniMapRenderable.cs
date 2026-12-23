namespace DeadOpsArcade3D.Renderables.Hud;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Services.Gameplay;
using static Raylib_cs.Raylib;

/// <summary>Draws the map in the corner, with the position of the player</summary>
public class MiniMapRenderable : IRenderable
{
    private const int CELL_SIZE = 4;
    private const int MARGIN = 20;

    private readonly LocalPlayer _player;
    private Texture2D _texture;

    /// <summary>Creates the map</summary>
    public MiniMapRenderable(ILocalPlayerService localPlayer)
    {
        _player = localPlayer.Player;
    }

    /// <inheritdoc />
    public void Load()
    {
        _texture = LoadTexture(MapFile.PATH);
    }

    /// <inheritdoc />
    public void Draw(in Frame frame)
    {
        int width = _texture.Width * CELL_SIZE, x = GetScreenWidth() - width - MARGIN;
        DrawTextureEx(_texture, new Vector2(x, MARGIN), 0.0f, CELL_SIZE, Color.White);
        DrawRectangleLines(x, MARGIN, width, _texture.Height * CELL_SIZE, Color.Green);

        int cellX = (int)(_player.Position.X - MapService.Origin.X + 0.5f);
        int cellY = (int)(_player.Position.Z - MapService.Origin.Z + 0.5f);
        DrawRectangle(x + cellX * CELL_SIZE, MARGIN + cellY * CELL_SIZE, CELL_SIZE, CELL_SIZE, Color.Red);
    }

    /// <inheritdoc />
    public void Unload()
    {
        UnloadTexture(_texture);
    }
}
