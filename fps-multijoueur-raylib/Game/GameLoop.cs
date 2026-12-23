using System.Numerics;
using DeadOpsArcade3D.Game.GameElement;
using DeadOpsArcade3D.Options;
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

    private static PlayerInput input = new();

    /// <summary>
    ///     Runs the game in the window that is already open, until the player quits
    /// </summary>
    public static void Run()
    {
        Program.DrawMessage("Chargement...", Color.Black, Color.RayWhite);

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
        Display.Update();
        Dictionary<GameAction, KeyBinding> keys = GameSettings.Current.Keys;
        Gui.IsTabOpen = IsKeyDown(keys[GameAction.PlayerList].Key);

        if (IsKeyPressed(KeyboardKey.Escape) && !SettingsMenu.IsWaitingForKey)
            OpenSettings(!Gui.IsSettingsOpen);

        if (Gui.IsSettingsOpen)
        {
            input = new PlayerInput();
            return;
        }

        float sensitivity = GameSettings.Current.Sensitivity * 0.01f;
        Vector2 mouse = GetMouseDelta() * sensitivity;
        GameLogic.Look(mouse.X, GameSettings.Current.InvertMouse ? -mouse.Y : mouse.Y);

        input.Forward = IsKeyDown(keys[GameAction.Forward].Key);
        input.Backward = IsKeyDown(keys[GameAction.Backward].Key);
        input.Left = IsKeyDown(keys[GameAction.Left].Key);
        input.Right = IsKeyDown(keys[GameAction.Right].Key);
        input.Sprint = IsKeyDown(keys[GameAction.Sprint].Key);

        // A press is kept until the next logic step, otherwise it could be lost
        input.Jump |= IsKeyPressed(keys[GameAction.Jump].Key);
        input.Fire |= IsMouseButtonPressed(MouseButton.Left);
        input.Reload |= IsKeyPressed(keys[GameAction.Reload].Key);
        input.Emote = IsKeyDown(KeyboardKey.LeftControl) ? ReadEmote() : -1;
    }

    public static void OpenSettings(bool open)
    {
        Gui.IsSettingsOpen = open;
        if (open)
        {
            EnableCursor();
            return;
        }
        SettingsMenu.Close();
        DisableCursor();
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
