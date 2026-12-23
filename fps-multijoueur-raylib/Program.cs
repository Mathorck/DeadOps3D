using DeadOpsArcade3D.Game;
using DeadOpsArcade3D.Launcher;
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
        OpenWindow();
        LauncherResult result = NicknameScreen.Show() ? Launcher.Launcher.Show() : LauncherResult.Quit;
        if (result == LauncherResult.Play) GameLoop.Run();
        CloseAudioDevice();
        CloseWindow();

        if (result == LauncherResult.ServerOnly)
            Thread.Sleep(Timeout.Infinite); // the server runs in its own threads
    }

    private static void OpenWindow()
    {
        SetConfigFlags(ConfigFlags.VSyncHint);
        InitWindow(0, 0, "Dead Ops 3D"); // 0 = size of the screen
        ToggleFullscreen();
        SetTargetFPS(Math.Max(60, GetMonitorRefreshRate(GetCurrentMonitor())));
        InitAudioDevice();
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
