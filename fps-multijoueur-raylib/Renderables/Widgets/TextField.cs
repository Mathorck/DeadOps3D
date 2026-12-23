namespace DeadOpsArcade3D.Renderables.Widgets;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using static Raylib_cs.Raylib;

/// <summary>A text input field</summary>
public class TextField : IWidget
{
    private const float TEXT_SIZE = 3.4f, COUNTER_SIZE = 2.4f; // in units of the layout

    private readonly int _maxLength;
    private readonly Color _color;
    private readonly Func<char, bool> _isAllowed;
    private bool _isSubmitted;

    /// <summary>Creates an empty field. Set its area before drawing it</summary>
    /// <param name="placeholder">Text shown while the field is empty</param>
    /// <param name="maxLength">Maximum number of characters</param>
    /// <param name="color">Colour of the line under the field when it is active</param>
    /// <param name="isAllowed">Says which characters can be typed</param>
    public TextField(string placeholder, int maxLength, Color color, Func<char, bool> isAllowed)
    {
        Placeholder = placeholder;
        _maxLength = maxLength;
        _color = color;
        _isAllowed = isAllowed;
    }

    /// <summary>Position and size of the field</summary>
    public Rectangle Area { get; set; }

    /// <summary>What has been typed</summary>
    public string Text { get; set; } = "";

    /// <summary>Text shown while the field is empty</summary>
    public string Placeholder { get; set; }

    /// <summary>True if the keyboard writes in this field</summary>
    public bool IsActive { get; set; }

    /// <summary>True during the frame in which the player presses Enter in the field, on any keyboard</summary>
    public bool IsEntered { get; private set; }

    /// <inheritdoc />
    public bool CheckCollision(Vector2 mousePosition)
    {
        return CheckCollisionPointRec(mousePosition, Area);
    }

    /// <summary>Reads the keyboard if the field is active. Call once per frame</summary>
    public void ReadKeyboard()
    {
        IsEntered = IsActive && (_isSubmitted || IsKeyPressed(KeyboardKey.Enter));
        _isSubmitted = false;
        if (!IsActive) return;
        for (int key = GetCharPressed(); key > 0; key = GetCharPressed())
            if (Text.Length < _maxLength && _isAllowed((char)key))
                Text += (char)key;
        if (Text.Length > 0 && (IsKeyPressed(KeyboardKey.Backspace) || IsKeyPressedRepeat(KeyboardKey.Backspace))) Text = Text[..^1];
    }

    /// <summary>Replaces the text by the one of the keyboard of a phone. What cannot be typed in this field is removed</summary>
    public void SetText(string text)
    {
        IEnumerable<char> allowed = text.Where(character => _isAllowed(character) && !char.IsSurrogate(character));
        Text = new string(allowed.Take(_maxLength).ToArray());
    }

    /// <summary>Enter was pressed on the keyboard of a phone</summary>
    public void Submit()
    {
        _isSubmitted = true;
    }

    /// <inheritdoc />
    public void Draw()
    {
        float unit = UiLayout.Unit, padding = 2 * unit, size = TEXT_SIZE * unit;
        DrawRectangleRec(Area, CheckCollision(GetMousePosition()) && !IsActive ? UiColors.RowHover : UiColors.Row);
        float line = MathF.Max(2, unit * 0.4f);
        DrawRectangleRec(new Rectangle(Area.X, Area.Y + Area.Height - line, Area.Width, line), IsActive ? _color : UiColors.Widget);

        string counter = $"{Text.Length}/{_maxLength}";
        float counterSize = COUNTER_SIZE * unit, counterWidth = UiText.Measure(counter, counterSize);
        UiText.Draw(counter, Area.X + Area.Width - counterWidth - padding, Area.Y + (Area.Height - counterSize) / 2, counterSize, UiColors.Dim);

        float x = Area.X + padding, space = Area.Width - counterWidth - 4 * padding, middle = Area.Y + Area.Height / 2;
        string text = Text.Length > 0 ? Text : Placeholder;
        size = UiText.Fit(text, size, space);
        UiText.Draw(text, x, middle - size / 2, size, Text.Length > 0 ? UiColors.Text : ColorAlpha(UiColors.Dim, 0.65f));

        if (!IsActive || (int)(GetTime() * 2) % 2 != 0) return;
        float caret = Text.Length > 0 ? x + UiText.Measure(Text, size) + unit * 0.3f : x - unit * 0.6f;
        DrawRectangleRec(new Rectangle(caret, middle - size * 0.45f, MathF.Max(2, unit * 0.3f), size * 0.9f), _color);
    }
}
