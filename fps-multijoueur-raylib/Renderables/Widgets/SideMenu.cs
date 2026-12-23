namespace DeadOpsArcade3D.Renderables.Widgets;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using static Raylib_cs.Raylib;

/// <summary>The menu on the left of the launcher: one lit LED shows the current page</summary>
public class SideMenu : IWidget
{
    private const float TOP = 27, ITEM_HEIGHT = 8, TEXT_SIZE = 4.6f, WIDTH = 34; // in units of the layout

    private readonly (string Text, Color Color)[] _items;

    /// <summary>Creates the menu</summary>
    /// <param name="items">Text and LED colour of each item</param>
    public SideMenu((string Text, Color Color)[] items)
    {
        _items = items;
    }

    /// <summary>Number of the item whose page is shown</summary>
    public int Current { get; set; }

    /// <summary>Number of the item clicked in this frame, -1 if none</summary>
    public int ClickedItem => IsMouseButtonPressed(MouseButton.Left) ? FindItem(GetMousePosition()) : -1;

    /// <inheritdoc />
    public bool CheckCollision(Vector2 mousePosition)
    {
        return FindItem(mousePosition) >= 0;
    }

    /// <inheritdoc />
    public void Draw()
    {
        float unit = UiLayout.Unit, size = TEXT_SIZE * unit;
        int hovered = FindItem(GetMousePosition());
        for (int i = 0; i < _items.Length; i++)
        {
            Rectangle area = GetArea(i);
            (string text, Color color) = _items[i];
            bool isCurrent = i == Current;
            if (isCurrent) DrawLed(area with { Width = unit }, color);
            UiText.Draw(text, area.X + 3 * unit, area.Y + (area.Height - size) / 2, size, isCurrent ? color : i == hovered ? UiColors.Text : UiColors.Dim);
        }
    }

    private static void DrawLed(Rectangle tube, Color color)
    {
        float unit = UiLayout.Unit;
        Rectangle glow = new(tube.X, tube.Y, 18 * unit, tube.Height);
        DrawRectangleGradientH((int)glow.X, (int)glow.Y, (int)glow.Width, (int)glow.Height, ColorAlpha(color, 0.28f), ColorAlpha(color, 0));
        DrawRectangleRec(tube, color);
        DrawRectangleRec(new Rectangle(tube.X + tube.Width * 0.3f, tube.Y, tube.Width * 0.4f, tube.Height), ColorBrightness(color, 0.7f));
    }

    private int FindItem(Vector2 position)
    {
        for (int i = 0; i < _items.Length; i++)
            if (CheckCollisionPointRec(position, GetArea(i)))
                return i;
        return -1;
    }

    private static Rectangle GetArea(int item)
    {
        float unit = UiLayout.Unit;
        return new Rectangle(UiLayout.Margin, (TOP + item * ITEM_HEIGHT) * unit, WIDTH * unit, (ITEM_HEIGHT - 1.5f) * unit);
    }
}
