using System.Numerics;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Launcher.LauncherElement;

public class Button
{
    public Color btnColor;
    public Color btnColorActive;
    public Color fontColor;
    public Color fontColorActive;

    private bool isActive;
    public LauncherPage onClickPage;
    public Rectangle rectangle;
    public string text;

    public Button(Rectangle rectangle, string text, Color btnColor, Color fontColor, Color btnColorActive,
        Color fontColorActive, LauncherPage onClickPage)
    {
        this.rectangle = rectangle;
        this.text = text;
        this.btnColor = btnColor;
        this.fontColor = fontColor;
        this.btnColorActive = btnColorActive;
        this.fontColorActive = fontColorActive;
        this.onClickPage = onClickPage;
    }

    public Button(Rectangle rectangle, string text, Color btnColor, Color fontColor, Color btnColorActive,
        Color fontColorActive)
    {
        this.rectangle = rectangle;
        this.text = text;
        this.btnColor = btnColor;
        this.fontColor = fontColor;
        this.btnColorActive = btnColorActive;
        this.fontColorActive = fontColorActive;
    }

    /// <summary>
    ///     Checks the collision with the button
    /// </summary>
    /// <param name="mousePosition">Mouse position</param>
    /// <returns></returns>
    public bool CheckCollision(Vector2 mousePosition)
    {
        if (CheckCollisionPointRec(mousePosition, rectangle))
        {
            isActive = true;
            return true;
        }

        isActive = false;
        return false;
    }

    /// <summary>
    ///     Changes page
    /// </summary>
    /// <param name="currentPage">Active page</param>
    public void OnClick(ref LauncherPage currentPage)
    {
        currentPage = onClickPage;
    }

    /// <summary>
    ///     Draws the button
    /// </summary>
    public void Draw()
    {
        if (!isActive)
        {
            DrawRectangleRec(rectangle, btnColor);
            DrawText(text, (int)(rectangle.X + rectangle.Width / 2 - MeasureText(text, Launcher.FONT_SIZE) / 2),
                (int)(rectangle.Y + rectangle.Height / 2 - Launcher.FONT_SIZE / 2), Launcher.FONT_SIZE, fontColor);
        }
        else
        {
            DrawRectangleRec(rectangle, btnColorActive);
            DrawText(text, (int)(rectangle.X + rectangle.Width / 2 - MeasureText(text, Launcher.FONT_SIZE) / 2),
                (int)(rectangle.Y + rectangle.Height / 2 - Launcher.FONT_SIZE / 2), Launcher.FONT_SIZE,
                fontColorActive);
        }
    }

    /// <summary>
    ///     Draws the outline
    /// </summary>
    /// <param name="color">Outline colour</param>
    /// <param name="Thick">Outline thickness</param>
    public void DrawContour(Color color, float Thick)
    {
        DrawRectangleLinesEx(rectangle, Thick, color);
    }
}