namespace DeadOpsArcade3D.Renderables.Widgets;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using static Raylib_cs.Raylib;

/// <summary>A box to tick, with its text on the right</summary>
public class CheckBox : IWidget
{
    private const float TEXT_SIZE = 3f; // in units of the layout

    private readonly string _text;
    private readonly Color _color;

    /// <summary>Creates a box that is not ticked. Set its area before drawing it</summary>
    /// <param name="text">Text next to the box</param>
    /// <param name="color">Colour of the ticked box</param>
    public CheckBox(string text, Color color)
    {
        _text = text;
        _color = color;
    }

    /// <summary>Position and size of the box and its text</summary>
    public Rectangle Area { get; set; }

    /// <summary>True if the box is ticked</summary>
    public bool IsChecked { get; private set; }

    /// <inheritdoc />
    public bool CheckCollision(Vector2 mousePosition)
    {
        return CheckCollisionPointRec(mousePosition, Area);
    }

    /// <summary>Ticks or unticks the box if the player clicks on it. Call once per frame</summary>
    public void ReadMouse()
    {
        if (IsMouseButtonPressed(MouseButton.Left) && CheckCollision(GetMousePosition())) IsChecked = !IsChecked;
    }

    /// <inheritdoc />
    public void Draw()
    {
        float unit = UiLayout.Unit, size = TEXT_SIZE * unit;
        Rectangle box = new(Area.X, Area.Y, Area.Height, Area.Height);
        DrawRectangleRec(box, CheckCollision(GetMousePosition()) ? UiColors.WidgetHover : UiColors.Widget);
        if (IsChecked)
        {
            float border = Area.Height * 0.22f;
            DrawRectangleRec(new Rectangle(box.X + border, box.Y + border, box.Width - 2 * border, box.Height - 2 * border), _color);
        }
        UiText.Draw(_text, box.X + box.Width + 2 * unit, Area.Y + (Area.Height - size) / 2, size, UiColors.Text);
    }
}
