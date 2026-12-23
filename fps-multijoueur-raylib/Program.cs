using DeadOpsArcade3D.Game;
using DeadOpsArcade3D.Launcher;
using DeadOpsArcade3D.Options;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D;

/// <summary>
///     Opens the window once, then shows one screen after the other in it: nickname, launcher, game
/// </summary>
internal class Program
{
    public const int DEFAULT_PORT = 3855;

    private static void Main()
    {
        GameSettings.Load();
        Display.Open();
        SetExitKey(KeyboardKey.Null); // each screen decides what Escape does
        LauncherResult result = NicknameScreen.Show() ? Launcher.Launcher.Show() : LauncherResult.Quit;
        if (result == LauncherResult.Play) GameLoop.Run();
        Display.Close();

        if (result == LauncherResult.ServerOnly)
            Thread.Sleep(Timeout.Infinite); // the server runs in its own threads
    }

    /// <summary>Shows a single message in the middle of the window, for one frame</summary>
    public static void DrawMessage(string message, Color background, Color color)
    {
        int fontSize = GetScreenHeight() / 25;
        BeginDrawing();
        ClearBackground(background);
        DrawText(message, (GetScreenWidth() - MeasureText(message, fontSize)) / 2, (GetScreenHeight() - fontSize) / 2, fontSize, color);
        EndDrawing();
    }
}
