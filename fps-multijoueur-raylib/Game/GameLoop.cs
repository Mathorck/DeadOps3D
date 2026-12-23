using DeadOpsArcade3D.Game.GameElement;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Game;

/// <summary>
///     Main loop: reads the input, advances the game logic (GameLogic), then draws (GameRenderer).
///     The logic runs at 60 steps per second, drawing runs as fast as the screen allows
/// </summary>
public static class GameLoop
{
    /// <summary>True when the window should close </summary>
    public static bool shouldClose;

    // will probably move to the settings
    public static float sensitivity = 0.05f;
    public const float MIN_SENSITIVITY = 0.1f, MAX_SENSITIVITY = 10;

    private static PlayerInput input = new();

    /// <summary>
    ///     Starts the game
    /// </summary>
    public static void StartGame()
    {
        SetConfigFlags(ConfigFlags.VSyncHint);
        InitWindow(GetScreenWidth(), GetScreenHeight(), "Dead Ops 3D");
        SetExitKey(KeyboardKey.Null); // ESC opens the settings
        ToggleFullscreen();
        SetTargetFPS(Math.Max(60, GetMonitorRefreshRate(GetCurrentMonitor())));
        InitAudioDevice();

        Image mapImage = LoadImage("./ressources/textures/Map.png");
        Map.Init(ReadWalls(mapImage));
        GameLogic.Init();
        GameRenderer.Init(mapImage);
        UnloadImage(mapImage);
        DisableCursor();

        float accumulator = 0;
        while (!shouldClose)
        {
            ReadInput();

            // At most 0.1 s at once, so the game does not race to catch up after a freeze
            accumulator = Math.Min(accumulator + GetFrameTime(), 0.1f);
            while (accumulator >= GameLogic.STEP)
            {
                GameLogic.Update(input, Gui.IsSettingsOpen);
                ClearPresses();
                accumulator -= GameLogic.STEP;
            }

            GameRenderer.Draw(accumulator / GameLogic.STEP);

            if (WindowShouldClose()) shouldClose = true;
        }

        GameRenderer.Unload();
        CloseAudioDevice();
        CloseWindow();
        File.WriteAllText("sensi.txt", sensitivity + Environment.NewLine);
        Environment.Exit(0);
    }

    /// <summary>A white pixel is a wall</summary>
    private static bool[,] ReadWalls(Image image)
    {
        bool[,] walls = new bool[image.Width, image.Height];
        for (int x = 0; x < image.Width; x++)
        for (int y = 0; y < image.Height; y++)
            walls[x, y] = GetImageColor(image, x, y).R == 255;
        return walls;
    }

    private static void ReadInput()
    {
        if (IsKeyPressed(KeyboardKey.F11))
            ToggleFullscreen();

        Gui.IsTabOpen = IsKeyDown(KeyboardKey.Tab);

        if (IsKeyPressed(KeyboardKey.Escape))
        {
            Gui.IsSettingsOpen = !Gui.IsSettingsOpen;
            if (Gui.IsSettingsOpen) EnableCursor();
            else DisableCursor();
        }

        if (Gui.IsSettingsOpen)
        {
            input = new PlayerInput();
            return;
        }

        GameLogic.Look(GetMouseDelta().X * sensitivity, GetMouseDelta().Y * sensitivity);

        input.Forward = IsKeyDown(KeyboardKey.W);
        input.Backward = IsKeyDown(KeyboardKey.S);
        input.Left = IsKeyDown(KeyboardKey.A);
        input.Right = IsKeyDown(KeyboardKey.D);
        input.Sprint = IsKeyDown(KeyboardKey.LeftShift);

        // A press is kept until the next logic step, otherwise it could be lost
        input.Jump |= IsKeyPressed(KeyboardKey.Space);
        input.Fire |= IsMouseButtonPressed(MouseButton.Left);
        input.Reload |= IsKeyPressed(KeyboardKey.R);
        input.Emote = IsKeyDown(KeyboardKey.LeftControl) ? ReadEmote() : -1;
    }

    private static int ReadEmote()
    {
        if (IsKeyDown(KeyboardKey.One)) return Anim.DANCE;
        if (IsKeyDown(KeyboardKey.Two)) return Anim.THUMBS_UP;
        if (IsKeyDown(KeyboardKey.Three)) return Anim.WALK_JUMP;
        if (IsKeyDown(KeyboardKey.Four)) return Anim.WAVE;
        if (IsKeyDown(KeyboardKey.Five)) return Anim.NO;
        if (IsKeyDown(KeyboardKey.Six)) return Anim.YES;
        return -1;
    }

    private static void ClearPresses()
    {
        input.Jump = input.Fire = input.Reload = false;
    }
}
