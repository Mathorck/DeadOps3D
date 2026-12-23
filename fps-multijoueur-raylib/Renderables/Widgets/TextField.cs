namespace DeadOpsArcade3D.Renderables.Widgets;

using System.Numerics;
using DeadOpsArcade3D.Interfaces;
using static Raylib_cs.Raylib;

/// <summary>A text input field, with a label on its left</summary>
public class TextField : IWidget
{
    private readonly string _label;
    private readonly int _maxLength;
    private readonly Color _activeBorderColor;
    private bool _isActive;

    /// <summary>Creates an empty field. Set its area before drawing it</summary>
    /// <param name="label">Label shown next to the field</param>
    /// <param name="maxLength">Maximum number of characters</param>
    /// <param name="activeBorderColor">Border colour when the field is active</param>
    public TextField(string label, int maxLength, Color activeBorderColor)
    {
        _label = label;
        _maxLength = maxLength;
        _activeBorderColor = activeBorderColor;
    }

    /// <summary>Position and size of the field</summary>
    public Rectangle Area { get; set; }

    /// <summary>What has been typed</summary>
    public string Text { get; set; } = "";

    /// <summary>True if this point is over the field, which also makes the field active</summary>
    public bool CheckCollision(Vector2 mousePosition)
    {
        return _isActive = CheckCollisionPointRec(mousePosition, Area);
    }

    /// <summary>Adds a character if the limit has not been reached</summary>
    public void AddChar(char character)
    {
        if (Text.Length < _maxLength) Text += character;
    }

    /// <summary>Removes the last character</summary>
    public void RemoveChar()
    {
        if (Text.Length > 0 && _isActive) Text = Text[..^1];
    }

    /// <inheritdoc />
    public void Draw()
    {
        int fontSize = WidgetLayout.FontSize, y = (int)(Area.Y + Area.Height / 2 - fontSize / 2);
        DrawRectangleRec(Area, Color.LightGray);
        DrawText(_label, (int)(Area.X - MeasureText(_label, fontSize) - fontSize), y, fontSize, Color.Black);
        DrawText(Text, (int)(Area.X + fontSize), y, fontSize, Color.Black);
        DrawText($"{Text.Length}/{_maxLength}", (int)(Area.X + Area.Width + fontSize), y, fontSize, Color.DarkGray);
    }

    /// <summary>Draws the border of the field</summary>
    /// <param name="thickness">Border thickness</param>
    public void DrawBorder(float thickness)
    {
        DrawRectangleLinesEx(Area, thickness, _isActive ? _activeBorderColor : Color.Black);
    }
}
