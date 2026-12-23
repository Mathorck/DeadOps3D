namespace DeadOpsArcade3D.Models.Settings;

using DeadOpsArcade3D.Models.Enums;

/// <summary>The player's settings</summary>
public class GameSettings
{
    /// <summary>Value of the choices that follow the screen (FPS limit, 3D resolution)</summary>
    public const int SCREEN = 0;

    /// <summary>Value of FpsLimit without any limit</summary>
    public const int UNLIMITED = -1;

    /// <summary>Smallest width of the window</summary>
    public const int MIN_WIDTH = 640;

    /// <summary>Smallest height of the window</summary>
    public const int MIN_HEIGHT = 480;

    /// <summary>Possible values of FpsLimit</summary>
    public static readonly int[] FpsLimits = { SCREEN, 30, 60, 90, 120, 144, 165, 240, UNLIMITED };

    /// <summary>Possible values of RenderHeight</summary>
    public static readonly int[] RenderHeights = { 180, 240, 360, 480, 720, SCREEN };

    private static readonly Dictionary<GameAction, KeyBinding> _defaultKeys = new()
    {
        [GameAction.Forward] = new KeyBinding(KeyboardKey.W, "W"),
        [GameAction.Backward] = new KeyBinding(KeyboardKey.S, "S"),
        [GameAction.Left] = new KeyBinding(KeyboardKey.A, "A"),
        [GameAction.Right] = new KeyBinding(KeyboardKey.D, "D"),
        [GameAction.Sprint] = new KeyBinding(KeyboardKey.LeftShift, "Maj gauche"),
        [GameAction.Jump] = new KeyBinding(KeyboardKey.Space, "Espace"),
        [GameAction.Crouch] = new KeyBinding(KeyboardKey.C, "C"),
        [GameAction.Reload] = new KeyBinding(KeyboardKey.R, "R"),
        [GameAction.PlayerList] = new KeyBinding(KeyboardKey.Tab, "Tab"),
        [GameAction.Emote] = new KeyBinding(KeyboardKey.E, "E")
    };

    // Display
    /// <summary>How the window fills the screen</summary>
    public WindowMode Mode { get; set; } = WindowMode.Fullscreen;

    /// <summary>Width of the window, in windowed mode</summary>
    public int WindowWidth { get; set; } = 1280;

    /// <summary>Height of the window, in windowed mode</summary>
    public int WindowHeight { get; set; } = 720;

    /// <summary>Waits for the screen before showing an image</summary>
    public bool VSync { get; set; } = true;

    /// <summary>One of FpsLimits</summary>
    public int FpsLimit { get; set; } = SCREEN;

    // Graphics
    /// <summary>Height of the 3D image in pixels (240 = PS1)</summary>
    public int RenderHeight { get; set; } = 240;

    /// <summary>Texture warping (0 = none, 1 = PS1)</summary>
    public float Warp { get; set; } = 0.6f;

    /// <summary>15-bit colours, with the dots that come with them</summary>
    public bool Ps1Colors { get; set; } = true;

    /// <summary>Mist near the floor</summary>
    public bool GroundMist { get; set; } = true;

    // Game
    /// <summary>Character the other players see</summary>
    public PlayerSkin Skin { get; set; } = PlayerSkin.Robot;

    /// <summary>Sensitivity of the mouse, in hundredths of a degree per pixel</summary>
    public float Sensitivity { get; set; } = 5f;

    /// <summary>Moving the mouse up looks down</summary>
    public bool InvertMouse { get; set; }

    /// <summary>Vertical angle of view, in degrees</summary>
    public float FieldOfView { get; set; } = 60f;

    /// <summary>Volume of the sound, between 0 and 1</summary>
    public float Volume { get; set; } = 1f;

    /// <summary>Shows the number of images per second</summary>
    public bool ShowFps { get; set; } = true;

    /// <summary>Shows the position of the player</summary>
    public bool ShowPosition { get; set; }

    // Controls
    /// <summary>Key of each action</summary>
    public Dictionary<GameAction, KeyBinding> Keys { get; set; } = new();

    /// <summary>Creates the default settings</summary>
    public GameSettings()
    {
        Repair();
    }

    /// <summary>The file can be edited by hand: never trust its values</summary>
    public void Repair()
    {
        if (!Enum.IsDefined(Mode)) Mode = WindowMode.Fullscreen;
        if (!Enum.IsDefined(Skin)) Skin = PlayerSkin.Robot;
        WindowWidth = Math.Clamp(WindowWidth, MIN_WIDTH, 16384);
        WindowHeight = Math.Clamp(WindowHeight, MIN_HEIGHT, 16384);
        if (!FpsLimits.Contains(FpsLimit)) FpsLimit = SCREEN;
        if (!RenderHeights.Contains(RenderHeight)) RenderHeight = 240;
        Warp = Clean(Warp, 0f, 1f);
        Sensitivity = Clean(Sensitivity, 0.5f, 20f);
        FieldOfView = Clean(FieldOfView, 50f, 90f);
        Volume = Clean(Volume, 0f, 1f);

        Keys ??= new Dictionary<GameAction, KeyBinding>();
        foreach ((GameAction action, KeyBinding binding) in _defaultKeys)
            if (!Keys.TryGetValue(action, out KeyBinding? current) || current?.Label == null || !Enum.IsDefined(current.Key))
                Keys[action] = binding;
    }

    private static float Clean(float value, float min, float max)
    {
        return float.IsFinite(value) ? Math.Clamp(value, min, max) : min;
    }
}
