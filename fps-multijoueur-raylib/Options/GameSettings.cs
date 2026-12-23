using System.Text.Json;
using System.Text.Json.Serialization;

namespace DeadOpsArcade3D.Options;

public enum WindowMode
{
    Fullscreen,
    Borderless,
    Windowed
}

public enum GameAction
{
    Forward,
    Backward,
    Left,
    Right,
    Sprint,
    Jump,
    Reload,
    PlayerList
}

/// <param name="Key">Raylib key, which is the position of the key on an American keyboard</param>
/// <param name="Label">What is really written on the player's key</param>
public record KeyBinding(KeyboardKey Key, string Label);

/// <summary>
///     The player's settings. They are saved in settings.json and kept from one game to the next
/// </summary>
public class GameSettings
{
    private const string FILE = "settings.json";

    /// <summary>Value of the choices that follow the screen (FPS limit, 3D resolution)</summary>
    public const int SCREEN = 0;

    /// <summary>Value of FpsLimit without any limit</summary>
    public const int UNLIMITED = -1;

    public static readonly int[] FpsLimits = { SCREEN, 30, 60, 90, 120, 144, 165, 240, UNLIMITED };
    public static readonly int[] RenderHeights = { 180, 240, 360, 480, 720, SCREEN };
    public const int MIN_WIDTH = 640, MIN_HEIGHT = 480;

    private static readonly JsonSerializerOptions json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly Dictionary<GameAction, KeyBinding> defaultKeys = new()
    {
        [GameAction.Forward] = new KeyBinding(KeyboardKey.W, "W"),
        [GameAction.Backward] = new KeyBinding(KeyboardKey.S, "S"),
        [GameAction.Left] = new KeyBinding(KeyboardKey.A, "A"),
        [GameAction.Right] = new KeyBinding(KeyboardKey.D, "D"),
        [GameAction.Sprint] = new KeyBinding(KeyboardKey.LeftShift, "Maj gauche"),
        [GameAction.Jump] = new KeyBinding(KeyboardKey.Space, "Espace"),
        [GameAction.Reload] = new KeyBinding(KeyboardKey.R, "R"),
        [GameAction.PlayerList] = new KeyBinding(KeyboardKey.Tab, "Tab")
    };

    // Must stay below defaultKeys, which the constructor needs
    public static GameSettings Current { get; private set; } = new();

    // Display
    public WindowMode Mode { get; set; } = WindowMode.Fullscreen;
    public int WindowWidth { get; set; } = 1280;
    public int WindowHeight { get; set; } = 720;
    public bool VSync { get; set; } = true;
    public int FpsLimit { get; set; } = SCREEN;

    // Graphics
    /// <summary>Height of the 3D image in pixels (240 = PS1)</summary>
    public int RenderHeight { get; set; } = 240;

    /// <summary>Texture warping (0 = none, 1 = PS1)</summary>
    public float Warp { get; set; } = 0.6f;

    /// <summary>15-bit colours, with the dots that come with them</summary>
    public bool Ps1Colors { get; set; } = true;

    public bool GroundMist { get; set; } = true;

    // Game
    public float Sensitivity { get; set; } = 5f;
    public bool InvertMouse { get; set; }
    public float FieldOfView { get; set; } = 60f;
    public float Volume { get; set; } = 1f;
    public bool ShowFps { get; set; } = true;
    public bool ShowPosition { get; set; }

    // Controls
    public Dictionary<GameAction, KeyBinding> Keys { get; set; } = new();

    public GameSettings()
    {
        Repair();
    }

    public static void Load()
    {
        try
        {
            if (!File.Exists(FILE)) return;
            Current = JsonSerializer.Deserialize<GameSettings>(File.ReadAllText(FILE), json) ?? new GameSettings();
            Current.Repair();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            Current = new GameSettings(); // damaged file: start again from the default settings
        }
    }

    public static void Save()
    {
        try
        {
            File.WriteAllText(FILE, JsonSerializer.Serialize(Current, json));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The settings still work until the game is closed
        }
    }

    public static void Reset()
    {
        Current = new GameSettings();
    }

    /// <summary>The file can be edited by hand: never trust its values</summary>
    private void Repair()
    {
        if (!Enum.IsDefined(Mode)) Mode = WindowMode.Fullscreen;
        WindowWidth = Math.Clamp(WindowWidth, MIN_WIDTH, 16384);
        WindowHeight = Math.Clamp(WindowHeight, MIN_HEIGHT, 16384);
        if (!FpsLimits.Contains(FpsLimit)) FpsLimit = SCREEN;
        if (!RenderHeights.Contains(RenderHeight)) RenderHeight = 240;
        Warp = Clean(Warp, 0f, 1f);
        Sensitivity = Clean(Sensitivity, 0.5f, 20f);
        FieldOfView = Clean(FieldOfView, 50f, 90f);
        Volume = Clean(Volume, 0f, 1f);

        Keys ??= new Dictionary<GameAction, KeyBinding>();
        foreach ((GameAction action, KeyBinding binding) in defaultKeys)
            if (!Keys.TryGetValue(action, out KeyBinding? current) || current?.Label == null || !Enum.IsDefined(current.Key))
                Keys[action] = binding;
    }

    private static float Clean(float value, float min, float max)
    {
        return float.IsFinite(value) ? Math.Clamp(value, min, max) : min;
    }
}
