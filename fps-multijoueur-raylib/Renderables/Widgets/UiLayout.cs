namespace DeadOpsArcade3D.Renderables.Widgets;

using System.Numerics;
using static Raylib_cs.Raylib;

/// <summary>Sizes and shapes of the menus. Computed every time, because the size of the window can change</summary>
public static class UiLayout
{
    private const float PANEL_LEFT = 44, PANEL_TOP = 22, MARGIN = 7;

    /// <summary>Everything is measured with this unit: the window is 100 units high, or more if it is narrow</summary>
    public static float Unit => Math.Min(GetScreenHeight(), GetScreenWidth() * 0.75f) / 100f;

    /// <summary>Size of one pixel of the HUD, which is drawn for a window of 1280x720</summary>
    public static float HudScale => Unit / 7.2f;

    /// <summary>Space between the content and the border of the window</summary>
    public static float Margin => MARGIN * Unit;

    /// <summary>Panel of the current page, on the right of the menu</summary>
    public static Rectangle Panel => GetPanel(Math.Clamp(GetScreenWidth() / Unit * 0.42f, 64, 78));

    /// <summary>Panel of the settings, which need more space</summary>
    public static Rectangle WidePanel => GetPanel(Math.Min(GetScreenWidth() / Unit - PANEL_LEFT - MARGIN, 92));

    /// <summary>What is left on the right of a panel</summary>
    public static Rectangle RightOf(Rectangle panel)
    {
        float x = panel.X + panel.Width;
        return new Rectangle(x, 0, GetScreenWidth() - x, GetScreenHeight());
    }

    /// <summary>Everything on the right of the menu</summary>
    public static Rectangle Stage => new(PANEL_LEFT * Unit, 0, GetScreenWidth() - PANEL_LEFT * Unit, GetScreenHeight());

    /// <summary>Draws a rectangle whose top left and bottom right corners are cut, like the models of the game</summary>
    public static void DrawCutRectangle(Rectangle area, float cut, Color color)
    {
        float left = area.X, top = area.Y, right = area.X + area.Width, bottom = area.Y + area.Height;
        ReadOnlySpan<Vector2> points = stackalloc Vector2[]
        {
            new(left + cut, top), new(left, top + cut), new(left, bottom),
            new(right - cut, bottom), new(right, bottom - cut), new(right, top)
        };
        for (int i = 1; i < points.Length - 1; i++) DrawTriangle(points[0], points[i], points[i + 1], color);
    }

    private static Rectangle GetPanel(float width)
    {
        float unit = Unit;
        return new Rectangle(PANEL_LEFT * unit, PANEL_TOP * unit, width * unit, GetScreenHeight() - (PANEL_TOP + MARGIN) * unit);
    }
}
