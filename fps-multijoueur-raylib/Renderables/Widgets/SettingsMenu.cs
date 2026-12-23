namespace DeadOpsArcade3D.Renderables.Widgets;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Models.Settings;
using static Raylib_cs.Raylib;

/// <summary>
///     The settings menu, shared by the launcher and the game. Every change is applied immediately
/// </summary>
public class SettingsMenu : IWidget
{
    private const float HEIGHT = 84, MIN_WIDTH = 92; // in units: every page fits in this space
    private const float ROW = 6, KEY_ROW = 5.3f; // height of a row, smaller for the keys because there are many

    private static readonly (int Width, int Height)[] _windowSizes =
    {
        (800, 600), (1024, 768), (1280, 720), (1366, 768), (1600, 900), (1920, 1080), (2560, 1440), (3840, 2160)
    };

    private static readonly (GameAction Action, string Name)[] _actions =
    {
        (GameAction.Forward, "Avancer"), (GameAction.Backward, "Reculer"), (GameAction.Left, "Aller à gauche"),
        (GameAction.Right, "Aller à droite"), (GameAction.Sprint, "Courir"), (GameAction.Jump, "Sauter"),
        (GameAction.Crouch, "S'accroupir"),
        (GameAction.Reload, "Recharger"), (GameAction.PlayerList, "Liste des joueurs"),
        (GameAction.Emote, "Roue d'emotes")
    };

    // Names of the keys that do not write a character
    private static readonly Dictionary<KeyboardKey, string> _keyNames = new()
    {
        [KeyboardKey.Space] = "Espace", [KeyboardKey.Enter] = "Entrée", [KeyboardKey.Tab] = "Tab",
        [KeyboardKey.Backspace] = "Retour", [KeyboardKey.LeftShift] = "Maj gauche", [KeyboardKey.RightShift] = "Maj droite",
        [KeyboardKey.LeftControl] = "Ctrl gauche", [KeyboardKey.RightControl] = "Ctrl droite", [KeyboardKey.LeftAlt] = "Alt",
        [KeyboardKey.RightAlt] = "Alt Gr", [KeyboardKey.CapsLock] = "Verr. maj", [KeyboardKey.Up] = "Haut",
        [KeyboardKey.Down] = "Bas", [KeyboardKey.Left] = "Gauche", [KeyboardKey.Right] = "Droite"
    };

    private static readonly Color _accent = UiColors.Pink;

    private readonly ISettingsService _settings;
    private readonly IDisplayService _display;
    private readonly string[] _buttons;
    private readonly List<(string Name, Action<GameSettings> Draw)> _tabs;
    private Rectangle _panel;
    private int _currentTab;
    private GameAction? _waitingFor;
    private string? _draggedSlider;

    // Position of the next row, and size of everything
    private float _x, _y, _width, _unit;
    private bool _hovered;

    /// <summary>Creates the menu</summary>
    /// <param name="settings">Settings to change</param>
    /// <param name="display">Applies the changes</param>
    /// <param name="buttons">Buttons at the bottom of the menu</param>
    public SettingsMenu(ISettingsService settings, IDisplayService display, params string[] buttons)
    {
        _settings = settings;
        _display = display;
        _buttons = buttons;
        _tabs = new List<(string Name, Action<GameSettings> Draw)> { ("Graphismes", DrawGraphics), ("Jeu", DrawGame) };
        if (!display.IsTouch) _tabs.Add(("Touches", DrawKeys));
        if (display.HasWindow) _tabs.Insert(0, ("Affichage", DrawDisplay));
    }

    /// <summary>Where the menu is drawn, null for the middle of the window</summary>
    public Rectangle? Area { get; set; }

    /// <summary>Number of the button clicked during the last Draw, -1 if none</summary>
    public int ClickedButton { get; private set; } = -1;

    /// <summary>True while the menu waits for a key: Escape must then cancel instead of closing the menu</summary>
    public bool IsWaitingForKey => _waitingFor != null;

    /// <summary>
    ///     Draws the menu and handles the mouse, call between BeginDrawing and EndDrawing
    /// </summary>
    public void Draw()
    {
        float screenWidth = GetScreenWidth(), screenHeight = GetScreenHeight();
        _unit = UiLayout.Unit;
        _panel = new Rectangle((screenWidth - 120 * _unit) / 2, (screenHeight - HEIGHT * _unit) / 2, 120 * _unit, HEIGHT * _unit);
        if (Area is { } area)
        {
            _panel = area;
            _unit = Math.Min(area.Height / HEIGHT, area.Width / MIN_WIDTH);
        }
        float height = _panel.Height, top = _panel.Y;
        _x = _panel.X;
        _width = _panel.Width;
        _hovered = false;
        if (!IsMouseButtonDown(MouseButton.Left)) _draggedSlider = null;

        DrawRectangleRec(_panel, UiColors.Panel);

        for (int i = 0; i < _tabs.Count; i++)
        {
            float tabWidth = _width / _tabs.Count;
            if (!DrawButton(new Rectangle(_x + i * tabWidth, top, tabWidth, 8 * _unit), _tabs[i].Name, i == _currentTab ? _accent : UiColors.Widget)) continue;
            _currentTab = i;
            _waitingFor = null;
        }

        _y = top + 11 * _unit;
        _x += 3 * _unit;
        _width -= 6 * _unit;
        _tabs[_currentTab].Draw(_settings.Current);

        ClickedButton = -1;
        float buttonWidth = (_width - _buttons.Length * 2 * _unit) / (_buttons.Length + 1);
        Rectangle button = new(_x, top + height - 10 * _unit, buttonWidth, 7 * _unit);
        for (int i = 0; i < _buttons.Length; i++)
        {
            if (DrawButton(button, _buttons[i], UiColors.Widget)) ClickedButton = i;
            button.X += buttonWidth + 2 * _unit;
        }
        if (DrawButton(button, "Par défaut", UiColors.Widget))
        {
            _settings.Reset();
            _display.Apply();
        }

        SetMouseCursor(_hovered ? MouseCursor.PointingHand : MouseCursor.Default);
    }

    /// <inheritdoc />
    public bool CheckCollision(Vector2 mousePosition)
    {
        return CheckCollisionPointRec(mousePosition, _panel);
    }

    /// <summary>Call when the menu closes</summary>
    public void Close()
    {
        _waitingFor = null;
        _draggedSlider = null;
        SetMouseCursor(MouseCursor.Default);
        _settings.Save();
    }

    #region Tabs

    private void DrawDisplay(GameSettings settings)
    {
        int mode = (int)settings.Mode;
        if (Choice("Mode", new[] { "Plein écran", "Sans bordure", "Fenêtré" }[mode], ref mode, 3))
        {
            settings.Mode = (WindowMode)mode;
            _display.Apply();
        }

        int monitor = GetCurrentMonitor(), monitorWidth = GetMonitorWidth(monitor), monitorHeight = GetMonitorHeight(monitor);
        (int Width, int Height)[] sizes = _windowSizes.Where(s => s.Width <= monitorWidth && s.Height <= monitorHeight).ToArray();
        bool windowed = settings.Mode == WindowMode.Windowed;
        // A size chosen with the mouse may not be in the list: start from the closest smaller one
        int size = Array.FindLastIndex(sizes, s => s.Width <= settings.WindowWidth);
        string sizeText = windowed ? $"{settings.WindowWidth} x {settings.WindowHeight}" : $"{GetScreenWidth()} x {GetScreenHeight()}";
        if (Choice("Taille de la fenêtre", sizeText, ref size, sizes.Length, windowed && sizes.Length > 0))
        {
            (settings.WindowWidth, settings.WindowHeight) = sizes[size];
            _display.Apply();
        }

        bool vsync = settings.VSync;
        if (Toggle("Synchronisation verticale", ref vsync))
        {
            settings.VSync = vsync;
            _display.Apply();
        }

        int limit = Array.IndexOf(GameSettings.FpsLimits, settings.FpsLimit);
        string limitText = settings.FpsLimit switch
        {
            GameSettings.SCREEN => $"Écran ({Math.Max(60, GetMonitorRefreshRate(monitor))})",
            GameSettings.UNLIMITED => "Illimité",
            _ => $"{settings.FpsLimit}"
        };
        if (Choice("Limite d'images par seconde", limitText, ref limit, GameSettings.FpsLimits.Length))
        {
            settings.FpsLimit = GameSettings.FpsLimits[limit];
            _display.Apply();
        }

        if (settings.VSync) Note("Les FPS ne dépassent pas la fréquence de l'écran.");
    }

    private void DrawGraphics(GameSettings settings)
    {
        int height = Array.IndexOf(GameSettings.RenderHeights, settings.RenderHeight);
        string text = settings.RenderHeight switch
        {
            GameSettings.SCREEN => $"Écran ({GetScreenHeight()}p)",
            180 => "180p (rapide)",
            240 => "240p (PS1)",
            _ => $"{settings.RenderHeight}p"
        };
        if (Choice("Résolution 3D", text, ref height, GameSettings.RenderHeights.Length))
            settings.RenderHeight = GameSettings.RenderHeights[height];

        settings.Warp = Slider("Déformation des textures", settings.Warp, 0f, 1f, 0.05f, v => v == 0 ? "Non" : $"{v * 100:0} %");

        bool colors = settings.Ps1Colors, mist = settings.GroundMist;
        if (Toggle("Couleurs PS1", ref colors)) settings.Ps1Colors = colors;
        if (Toggle("Brume au sol", ref mist)) settings.GroundMist = mist;

        Note("Si le jeu est lent, baissez d'abord la résolution 3D.");
    }

    private void DrawGame(GameSettings settings)
    {
        settings.Sensitivity = Slider(_display.IsTouch ? "Sensibilité de la caméra" : "Sensibilité de la souris", settings.Sensitivity, 0.5f, 20f, 0.5f, v => $"{v:0.0}");

        bool invert = settings.InvertMouse, fps = settings.ShowFps, position = settings.ShowPosition;
        if (Toggle(_display.IsTouch ? "Inverser la caméra (haut / bas)" : "Inverser la souris (haut / bas)", ref invert)) settings.InvertMouse = invert;

        settings.FieldOfView = Slider("Champ de vision", settings.FieldOfView, 50f, 90f, 1f, v => $"{v:0}°");

        float volume = Slider("Volume", settings.Volume, 0f, 1f, 0.05f, v => $"{v * 100:0} %");
        if (volume != settings.Volume)
        {
            settings.Volume = volume;
            SetMasterVolume(volume);
        }

        if (Toggle("Afficher les FPS", ref fps)) settings.ShowFps = fps;
        if (Toggle("Afficher la position", ref position)) settings.ShowPosition = position;
    }

    private void DrawKeys(GameSettings settings)
    {
        if (_waitingFor is { } action) ReadKey(settings, action);

        foreach ((GameAction rowAction, string name) in _actions)
        {
            bool waiting = _waitingFor == rowAction;
            Rectangle area = Row(name, height: KEY_ROW);
            if (DrawButton(area, waiting ? "Appuyez sur une touche" : settings.Keys[rowAction].Label, waiting ? _accent : UiColors.Widget))
                _waitingFor = rowAction;
        }
    }

    private void ReadKey(GameSettings settings, GameAction action)
    {
        KeyboardKey key = (KeyboardKey)GetKeyPressed();
        if (key == KeyboardKey.Null) return;
        _waitingFor = null;
        // Escape cancels, and F11 is always used for the window
        if (key is KeyboardKey.Escape or KeyboardKey.F11) return;

        // The character gives the real key: Z and Y are swapped on a Swiss keyboard for example
        int character = GetCharPressed();
        string label = _keyNames.TryGetValue(key, out string? name) ? name
            : character > ' ' ? char.ToUpper((char)character).ToString()
            : key.ToString();

        // If another action already uses this key, swap the two
        foreach ((GameAction other, KeyBinding binding) in settings.Keys)
            if (binding.Key == key)
            {
                settings.Keys[other] = settings.Keys[action];
                break;
            }
        settings.Keys[action] = new KeyBinding(key, label);
    }

    #endregion

    #region Widgets

    /// <summary>Draws the background and the name of a row, and returns the area for its widget</summary>
    private Rectangle Row(string name, bool enabled = true, float height = ROW)
    {
        height *= _unit;
        DrawRectangleRec(new Rectangle(_x, _y, _width, height), UiColors.Row);
        DrawLabel(name, _x + 2 * _unit, _y, height, _width * 0.52f - 3 * _unit, enabled ? UiColors.Text : Color.Gray);
        Rectangle area = new(_x + _width * 0.52f, _y, _width * 0.48f, height);
        _y += height + 1 * _unit;
        return area;
    }

    /// <summary>Two arrows to go through a list</summary>
    private bool Choice(string name, string value, ref int index, int count, bool enabled = true)
    {
        Rectangle area = Row(name, enabled);
        DrawCentered(value, area, enabled ? UiColors.Text : Color.Gray);
        if (!enabled) return false;

        int step = 0;
        if (DrawButton(area with { Width = area.Height }, "<", UiColors.Widget)) step = -1;
        if (DrawButton(area with { X = area.X + area.Width - area.Height, Width = area.Height }, ">", UiColors.Widget)) step = 1;
        if (step == 0) return false;
        index = (Math.Max(index, 0) + step + count) % count;
        return true;
    }

    private bool Toggle(string name, ref bool value)
    {
        if (!DrawButton(Row(name), value ? "Oui" : "Non", value ? _accent : UiColors.Widget)) return false;
        value = !value;
        return true;
    }

    private float Slider(string name, float value, float min, float max, float step, Func<float, string> format)
    {
        Rectangle area = Row(name);
        float textWidth = 14 * _unit;
        Rectangle bar = new(area.X, area.Y + area.Height * 0.36f, area.Width - textWidth, area.Height * 0.28f);

        Vector2 mouse = GetMousePosition();
        bool over = CheckCollisionPointRec(mouse, area with { Width = bar.Width });
        if (over && IsMouseButtonPressed(MouseButton.Left)) _draggedSlider = name;
        bool dragged = _draggedSlider == name;
        if (dragged)
        {
            float wanted = min + Math.Clamp((mouse.X - bar.X) / bar.Width, 0f, 1f) * (max - min);
            value = Math.Clamp(MathF.Round(wanted / step) * step, min, max);
        }
        _hovered |= over || dragged;

        float filled = (value - min) / (max - min) * bar.Width;
        DrawRectangleRec(bar, UiColors.Widget);
        DrawRectangleRec(bar with { Width = filled }, _accent);
        DrawRectangleRec(new Rectangle(bar.X + filled - _unit * 0.7f, area.Y + area.Height * 0.2f, _unit * 1.4f, area.Height * 0.6f), UiColors.Text);
        DrawCentered(format(value), new Rectangle(bar.X + bar.Width, area.Y, textWidth, area.Height), UiColors.Text);
        return value;
    }

    private bool DrawButton(Rectangle area, string text, Color color)
    {
        bool over = CheckCollisionPointRec(GetMousePosition(), area) && _draggedSlider == null;
        _hovered |= over;
        DrawRectangleRec(area, over && color.Equals(UiColors.Widget) ? UiColors.WidgetHover : color);
        DrawCentered(text, area, color.Equals(_accent) ? UiColors.Dark : UiColors.Text);
        return over && IsMouseButtonPressed(MouseButton.Left);
    }

    private void Note(string text)
    {
        DrawLabel(text, _x, _y, 5 * _unit, _width, UiColors.Dim, 2.6f);
    }

    private void DrawLabel(string text, float left, float top, float height, float maxWidth, Color color, float size = 3f)
    {
        float fontSize = UiText.Fit(text, size * _unit, maxWidth);
        UiText.Draw(text, left, top + (height - fontSize) / 2, fontSize, color);
    }

    private void DrawCentered(string text, Rectangle area, Color color)
    {
        UiText.DrawCentered(text, area, UiText.Fit(text, 3 * _unit, area.Width - _unit), color);
    }

    #endregion
}
