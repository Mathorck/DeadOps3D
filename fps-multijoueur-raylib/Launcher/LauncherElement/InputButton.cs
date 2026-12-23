using System.Numerics;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Launcher.LauncherElement;

/// <summary>
///     A text input field.
/// </summary>
public class InputButton
{
    private readonly bool isSecret;
    public Color borderColor;
    public Color borderColorActive;
    public Color btnColor;
    public Color btnColorActive;
    public Color fontColor;
    public Color fontColorActive;

    public string inputText;
    private bool isActive;
    public int maxInputChar;
    public Rectangle rectangle;
    public string text;

    /// <summary>
    ///     Creates a text input field.
    /// </summary>
    /// <param name="rectangle">Area of the field.</param>
    /// <param name="text">Label shown next to the field.</param>
    /// <param name="maxInputChar">Maximum number of characters the user can type.</param>
    /// <param name="backColor">Background colour.</param>
    /// <param name="fontColor">Text colour.</param>
    /// <param name="borderColor">Border colour.</param>
    /// <param name="backColorActive">Background colour when active.</param>
    /// <param name="fontColorActive">Text colour when active.</param>
    /// <param name="borderColorActive">Border colour when active.</param>
    /// <param name="isSecret">Whether the text must be hidden (password).</param>
    public InputButton(Rectangle rectangle, string text, int maxInputChar, Color backColor, Color fontColor,
        Color borderColor, Color backColorActive, Color fontColorActive, Color borderColorActive, bool isSecret)
    {
        this.rectangle = rectangle;
        btnColor = backColor;
        this.fontColor = fontColor;
        this.borderColor = borderColor;
        this.text = text;
        inputText = string.Empty;
        this.maxInputChar = maxInputChar;
        btnColorActive = backColorActive;
        this.fontColorActive = fontColorActive;
        this.borderColorActive = borderColorActive;
        this.isSecret = isSecret;
    }

    /// <summary>
    ///     Checks whether the mouse is over the field.
    /// </summary>
    /// <param name="mousePosition">Current mouse position.</param>
    /// <returns>True if the mouse is over the field, otherwise false.</returns>
    public bool CheckCollision(Vector2 mousePosition)
    {
        isActive = CheckCollisionPointRec(mousePosition, rectangle);
        return isActive;
    }

    /// <summary>
    ///     Adds a character if the limit has not been reached.
    /// </summary>
    /// <param name="character">The character to add.</param>
    public void AddChar(char character)
    {
        if (inputText.Length < maxInputChar)
            inputText += character;
    }

    /// <summary>
    ///     Removes the last character.
    /// </summary>
    public void RemoveChar()
    {
        if (inputText.Length > 0 && isActive)
            inputText = inputText.Substring(0, inputText.Length - 1);
    }

    /// <summary>
    ///     Draws the field and its text depending on its state (active or not).
    /// </summary>
    public void Draw()
    {
        // Draw depending on the active state
        if (!isSecret)
        {
            DrawButton();
            DrawText(inputText, (int)(rectangle.X + Launcher.FONT_SIZE),
                (int)(rectangle.Y + rectangle.Height / 2 - Launcher.FONT_SIZE / 2), Launcher.FONT_SIZE,
                isActive ? fontColorActive : fontColor);
        }
        else
        {
            DrawButton();
            string? maskedInput = new('*', inputText.Length);
            DrawText(maskedInput, (int)(rectangle.X + Launcher.FONT_SIZE),
                (int)(rectangle.Y + rectangle.Height / 2 - Launcher.FONT_SIZE / 2), Launcher.FONT_SIZE,
                isActive ? fontColorActive : fontColor);
        }

        // Show the character limit
        DrawText($"{inputText.Length}/{maxInputChar}",
            (int)(rectangle.X + rectangle.Width + Launcher.FONT_SIZE),
            (int)(rectangle.Y + rectangle.Height / 2 - Launcher.FONT_SIZE / 2),
            Launcher.FONT_SIZE,
            Color.DarkGray
        );
    }

    /// <summary>
    ///     Draws the border of the field.
    /// </summary>
    /// <param name="Thick">Border thickness.</param>
    public void DrawBorder(float Thick)
    {
        Color borderColorToUse = isActive ? borderColorActive : borderColor;
        DrawRectangleLinesEx(rectangle, Thick, borderColorToUse);
    }

    /// <summary>
    ///     Draws the background of the field and its label.
    /// </summary>
    private void DrawButton()
    {
        Color backgroundColor = isActive ? btnColorActive : btnColor;
        Color textColor = isActive ? fontColorActive : fontColor;

        DrawRectangleRec(rectangle, backgroundColor);
        DrawText(text, (int)(rectangle.X - MeasureText(text, Launcher.FONT_SIZE) - Launcher.FONT_SIZE),
            (int)(rectangle.Y + rectangle.Height / 2 - Launcher.FONT_SIZE / 2), Launcher.FONT_SIZE, textColor);
    }
}