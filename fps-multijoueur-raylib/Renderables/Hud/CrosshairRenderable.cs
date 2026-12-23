namespace DeadOpsArcade3D.Renderables.Hud;

using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Models.Entities;
using static Raylib_cs.Raylib;

/// <summary>Draws the crosshair</summary>
public class CrosshairRenderable : IRenderable
{
    private const int SIZE = 20;
    private const int THICKNESS = 2;

    /// <inheritdoc />
    public void Load()
    {
    }

    /// <inheritdoc />
    public void Draw(in Frame frame)
    {
        int x = GetScreenWidth() / 2, y = GetScreenHeight() / 2;
        DrawRectangle(x - SIZE / 2, y - THICKNESS / 2, SIZE, THICKNESS, Color.RayWhite);
        DrawRectangle(x - THICKNESS / 2, y - SIZE / 2, THICKNESS, SIZE, Color.RayWhite);
    }

    /// <inheritdoc />
    public void Unload()
    {
    }
}
