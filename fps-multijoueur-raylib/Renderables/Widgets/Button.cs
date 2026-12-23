namespace DeadOpsArcade3D.Renderables.Widgets;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using static Raylib_cs.Raylib;

/// <summary>A button with a text</summary>
public class Button : IWidget
{
    private const float TEXT_SIZE = 3.4f; // in units of the layout
    private const float CUT = 1.6f;

    private readonly string _text;
    private readonly Color? _color;

    /// <summary>Creates a button. Set its area before drawing it</summary>
    /// <param name="text">Text of the button</param>
    /// <param name="color">Bright colour for the main button of a page, null for an ordinary button</param>
    public Button(string text, Color? color = null)
    {
        _text = text;
        _color = color;
    }

    /// <summary>Position and size of the button</summary>
    public Rectangle Area { get; set; }

    /// <summary>True during the frame in which the player clicks on the button</summary>
    public bool IsClicked => IsMouseButtonPressed(MouseButton.Left) && CheckCollision(GetMousePosition());

    /// <inheritdoc />
    public bool CheckCollision(Vector2 mousePosition)
    {
        return CheckCollisionPointRec(mousePosition, Area);
    }

    /// <inheritdoc />
    public void Draw()
    {
        bool hovered = CheckCollision(GetMousePosition());
        Color color = _color is { } bright
            ? hovered ? ColorBrightness(bright, 0.35f) : bright
            : hovered ? UiColors.WidgetHover : UiColors.Widget;
        UiLayout.DrawCutRectangle(Area, CUT * UiLayout.Unit, color);

        float size = UiText.Fit(_text, TEXT_SIZE * UiLayout.Unit, Area.Width - 3 * UiLayout.Unit);
        UiText.DrawCentered(_text, Area, size, _color == null ? UiColors.Text : UiColors.Dark);
    }
}
