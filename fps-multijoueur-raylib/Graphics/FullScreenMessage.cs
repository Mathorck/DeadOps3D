namespace DeadOpsArcade3D.Graphics;

using static Raylib_cs.Raylib;

/// <summary>A single message in the middle of the window, for example during loading</summary>
public static class FullScreenMessage
{
    /// <summary>Shows the message for one frame</summary>
    public static void Draw(string message, Color background, Color color)
    {
        float size = GetScreenHeight() / 25;
        BeginDrawing();
        ClearBackground(background);
        UiText.DrawCentered(message, new Rectangle(0, 0, GetScreenWidth(), GetScreenHeight()), size, color);
        EndDrawing();
    }
}
