using System.Numerics;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Options;

/// <summary>
///     Applies the settings to the window and to the sound
/// </summary>
public static class Display
{
    // What the window currently looks like, to avoid moving it when nothing changed
    private static (WindowMode Mode, int Width, int Height)? applied;

    public static void Open()
    {
        InitWindow(0, 0, "Dead Ops 3D"); // 0 = size of the screen
        SetWindowMinSize(GameSettings.MIN_WIDTH, GameSettings.MIN_HEIGHT);
        InitAudioDevice();
        Apply();
    }

    public static void Close()
    {
        RememberSize();
        GameSettings.Save();
        CloseAudioDevice();
        CloseWindow();
    }

    public static void Apply()
    {
        GameSettings settings = GameSettings.Current;
        ApplyWindow(settings);

        if (settings.VSync) SetWindowState(ConfigFlags.VSyncHint);
        else ClearWindowState(ConfigFlags.VSyncHint);

        SetTargetFPS(settings.FpsLimit switch
        {
            GameSettings.SCREEN => Math.Max(60, GetMonitorRefreshRate(GetCurrentMonitor())),
            GameSettings.UNLIMITED => 0,
            _ => settings.FpsLimit
        });
        SetMasterVolume(settings.Volume);
    }

    private static void ApplyWindow(GameSettings settings)
    {
        (WindowMode, int, int) wanted = (settings.Mode, settings.WindowWidth, settings.WindowHeight);
        if (applied == wanted) return;
        // The size of the window does not matter in the two other modes
        if (applied?.Mode == settings.Mode && settings.Mode != WindowMode.Windowed) return;
        applied = wanted;

        int monitor = GetCurrentMonitor(), width = GetMonitorWidth(monitor), height = GetMonitorHeight(monitor);
        Vector2 corner = GetMonitorPosition(monitor);

        if (IsWindowFullscreen()) ToggleFullscreen();
        ClearWindowState(ConfigFlags.UndecoratedWindow);

        switch (settings.Mode)
        {
            case WindowMode.Fullscreen:
                // Full screen uses the current size of the window: if it is not the size of the screen yet,
                // the whole screen changes its resolution. Some systems need a moment to resize the window
                SetWindowSize(width, height);
                SetWindowPosition((int)corner.X, (int)corner.Y);
                for (int i = 0; i < 20 && (GetScreenWidth() != width || GetScreenHeight() != height); i++)
                {
                    WaitTime(0.01);
                    PollInputEvents();
                }
                ToggleFullscreen();
                if (GetScreenWidth() != width || GetScreenHeight() != height) SetWindowSize(width, height);
                break;

            case WindowMode.Borderless:
                SetWindowState(ConfigFlags.UndecoratedWindow);
                SetWindowSize(width, height);
                SetWindowPosition((int)corner.X, (int)corner.Y);
                break;

            default:
                SetWindowState(ConfigFlags.ResizableWindow);
                int w = Math.Min(settings.WindowWidth, width), h = Math.Min(settings.WindowHeight, height);
                SetWindowSize(w, h);
                SetWindowPosition((int)corner.X + (width - w) / 2, (int)corner.Y + (height - h) / 2);
                break;
        }
    }

    /// <summary>F11: goes from any full screen mode to a window, and back</summary>
    public static void ToggleWindow()
    {
        RememberSize();
        GameSettings settings = GameSettings.Current;
        settings.Mode = settings.Mode == WindowMode.Windowed ? WindowMode.Fullscreen : WindowMode.Windowed;
        Apply();
    }

    /// <summary>The player can also resize the window with the mouse</summary>
    public static void RememberSize()
    {
        GameSettings settings = GameSettings.Current;
        if (applied?.Mode != WindowMode.Windowed || settings.Mode != WindowMode.Windowed || !IsWindowResized()) return;
        settings.WindowWidth = Math.Max(GetScreenWidth(), GameSettings.MIN_WIDTH);
        settings.WindowHeight = Math.Max(GetScreenHeight(), GameSettings.MIN_HEIGHT);
        applied = (settings.Mode, settings.WindowWidth, settings.WindowHeight);
    }

    /// <summary>Call once per frame on every screen</summary>
    public static void Update()
    {
        RememberSize();
        if (IsKeyPressed(KeyboardKey.F11)) ToggleWindow();
    }
}
