namespace DeadOpsArcade3D.Renderables.Hud;

using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Renderables.Widgets;
using static Raylib_cs.Raylib;

/// <summary>Draws the crosshair</summary>
public class CrosshairRenderable : IRenderable
{
    private const float SIZE = 20, THICKNESS = 2; // in pixels of the HUD

    /// <inheritdoc />
    public void Load()
    {
    }

    /// <inheritdoc />
    public void Draw(in Frame frame)
    {
        // Whole halves, so the cross is always sharp and symmetrical
        int x = GetScreenWidth() / 2, y = GetScreenHeight() / 2;
        int length = (int)MathF.Round(SIZE / 2 * UiLayout.HudScale), half = Math.Max(1, (int)MathF.Round(THICKNESS / 2 * UiLayout.HudScale));
        DrawRectangle(x - length, y - half, length * 2, half * 2, Color.RayWhite);
        DrawRectangle(x - half, y - length, half * 2, length * 2, Color.RayWhite);
    }

    /// <inheritdoc />
    public void Unload()
    {
    }
}
