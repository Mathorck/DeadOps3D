namespace DeadOpsArcade3D.Renderables.Widgets;

using System.Numerics;
using DeadOpsArcade3D.Interfaces;
using static Raylib_cs.Raylib;

/// <summary>A button with a text</summary>
public class Button : IWidget
{
    private readonly string _text;
    private readonly Color _color, _activeColor, _textColor;
    private bool _isActive;

    /// <summary>Creates a button. Set its area before drawing it</summary>
    /// <param name="text">Text of the button</param>
    /// <param name="color">Background colour</param>
    /// <param name="activeColor">Background colour under the mouse</param>
    /// <param name="textColor">Text colour</param>
    public Button(string text, Color color, Color activeColor, Color textColor)
    {
        _text = text;
        _color = color;
        _activeColor = activeColor;
        _textColor = textColor;
    }

    /// <summary>Position and size of the button</summary>
    public Rectangle Area { get; set; }

    /// <inheritdoc />
    public bool CheckCollision(Vector2 mousePosition)
    {
        return _isActive = CheckCollisionPointRec(mousePosition, Area);
    }

    /// <inheritdoc />
    public void Draw()
    {
        int fontSize = WidgetLayout.FontSize;
        DrawRectangleRec(Area, _isActive ? _activeColor : _color);
        DrawText(_text, (int)(Area.X + Area.Width / 2 - MeasureText(_text, fontSize) / 2),
            (int)(Area.Y + Area.Height / 2 - fontSize / 2), fontSize, _textColor);
    }
}
