namespace DeadOpsArcade3D.Graphics;

using static Raylib_cs.Raylib;

/// <summary>A single message in the middle of the window, for example during loading</summary>
public static class FullScreenMessage
{
    /// <summary>Shows the message for one frame</summary>
    public static void Draw(string message, Color background, Color color)
    {
        int fontSize = GetScreenHeight() / 25;
        BeginDrawing();
        ClearBackground(background);
        DrawText(message, (GetScreenWidth() - MeasureText(message, fontSize)) / 2, (GetScreenHeight() - fontSize) / 2, fontSize, color);
        EndDrawing();
    }
}
