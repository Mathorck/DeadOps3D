using System.Numerics;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Options;

/// <summary>
///     The settings menu, shared by the launcher and the game. Every change is applied immediately
/// </summary>
public static class SettingsMenu
{
    private static readonly string[] tabs = { "Affichage", "Graphismes", "Jeu", "Touches" };

    private static readonly (int Width, int Height)[] windowSizes =
    {
        (800, 600), (1024, 768), (1280, 720), (1366, 768), (1600, 900), (1920, 1080), (2560, 1440), (3840, 2160)
    };

    private static readonly (GameAction Action, string Name)[] actions =
    {
        (GameAction.Forward, "Avancer"), (GameAction.Backward, "Reculer"), (GameAction.Left, "Aller à gauche"),
        (GameAction.Right, "Aller à droite"), (GameAction.Sprint, "Courir"), (GameAction.Jump, "Sauter"),
        (GameAction.Reload, "Recharger"), (GameAction.PlayerList, "Liste des joueurs")
    };

    // Names of the keys that do not write a character
    private static readonly Dictionary<KeyboardKey, string> keyNames = new()
    {
        [KeyboardKey.Space] = "Espace", [KeyboardKey.Enter] = "Entrée", [KeyboardKey.Tab] = "Tab",
        [KeyboardKey.Backspace] = "Retour", [KeyboardKey.LeftShift] = "Maj gauche", [KeyboardKey.RightShift] = "Maj droite",
        [KeyboardKey.LeftControl] = "Ctrl gauche", [KeyboardKey.RightControl] = "Ctrl droite", [KeyboardKey.LeftAlt] = "Alt",
        [KeyboardKey.RightAlt] = "Alt Gr", [KeyboardKey.CapsLock] = "Verr. maj", [KeyboardKey.Up] = "Haut",
        [KeyboardKey.Down] = "Bas", [KeyboardKey.Left] = "Gauche", [KeyboardKey.Right] = "Droite"
    };

    private static readonly Color panelColor = new(18, 19, 26, 235);
    private static readonly Color rowColor = new(255, 255, 255, 14);
    private static readonly Color widgetColor = new(70, 74, 90, 255);
    private static readonly Color hoverColor = new(100, 106, 128, 255);
    private static readonly Color accent = new(240, 92, 168, 255); // same pink as the LEDs

    private static int currentTab;
    private static GameAction? waitingFor;
    private static string? draggedSlider;

    // Position of the next row, and size of everything
    private static float x, y, width, unit;
    private static bool hovered;

    /// <summary>True while the menu waits for a key: Escape must then cancel instead of closing the menu</summary>
    public static bool IsWaitingForKey => waitingFor != null;

    /// <summary>
    ///     Draws the menu and handles the mouse, call between BeginDrawing and EndDrawing
    /// </summary>
    /// <param name="buttons">Buttons at the bottom of the menu</param>
    /// <returns>Number of the clicked button, -1 if none</returns>
    public static int Draw(params string[] buttons)
    {
        float screenWidth = GetScreenWidth(), screenHeight = GetScreenHeight();
        unit = Math.Min(screenHeight, screenWidth * 0.75f) / 100f;
        width = 120 * unit;
        float height = 84 * unit, top = (screenHeight - height) / 2;
        x = (screenWidth - width) / 2;
        hovered = false;
        if (!IsMouseButtonDown(MouseButton.Left)) draggedSlider = null;

        DrawRectangleRec(new Rectangle(x, top, width, height), panelColor);

        for (int i = 0; i < tabs.Length; i++)
        {
            float tabWidth = width / tabs.Length;
            if (!DrawButton(new Rectangle(x + i * tabWidth, top, tabWidth, 8 * unit), tabs[i], i == currentTab ? accent : widgetColor)) continue;
            currentTab = i;
            waitingFor = null;
        }

        y = top + 11 * unit;
        x += 3 * unit;
        width -= 6 * unit;
        GameSettings settings = GameSettings.Current;
        switch (currentTab)
        {
            case 0: DrawDisplay(settings); break;
            case 1: DrawGraphics(settings); break;
            case 2: DrawGame(settings); break;
            default: DrawKeys(settings); break;
        }

        int clicked = -1;
        float buttonWidth = (width - buttons.Length * 2 * unit) / (buttons.Length + 1);
        Rectangle button = new(x, top + height - 10 * unit, buttonWidth, 7 * unit);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (DrawButton(button, buttons[i], widgetColor)) clicked = i;
            button.X += buttonWidth + 2 * unit;
        }
        if (DrawButton(button, "Par défaut", widgetColor))
        {
            GameSettings.Reset();
            Display.Apply();
        }

        SetMouseCursor(hovered ? MouseCursor.PointingHand : MouseCursor.Default);
        return clicked;
    }

    /// <summary>Call when the menu closes</summary>
    public static void Close()
    {
        waitingFor = null;
        draggedSlider = null;
        SetMouseCursor(MouseCursor.Default);
        GameSettings.Save();
    }

    #region Tabs

    private static void DrawDisplay(GameSettings settings)
    {
        int mode = (int)settings.Mode;
        if (Choice("Mode", new[] { "Plein écran", "Sans bordure", "Fenêtré" }[mode], ref mode, 3))
        {
            settings.Mode = (WindowMode)mode;
            Display.Apply();
        }

        int monitor = GetCurrentMonitor(), monitorWidth = GetMonitorWidth(monitor), monitorHeight = GetMonitorHeight(monitor);
        (int Width, int Height)[] sizes = windowSizes.Where(s => s.Width <= monitorWidth && s.Height <= monitorHeight).ToArray();
        bool windowed = settings.Mode == WindowMode.Windowed;
        // A size chosen with the mouse may not be in the list: start from the closest smaller one
        int size = Array.FindLastIndex(sizes, s => s.Width <= settings.WindowWidth);
        string sizeText = windowed ? $"{settings.WindowWidth} x {settings.WindowHeight}" : $"{GetScreenWidth()} x {GetScreenHeight()}";
        if (Choice("Taille de la fenêtre", sizeText, ref size, sizes.Length, windowed && sizes.Length > 0))
        {
            (settings.WindowWidth, settings.WindowHeight) = sizes[size];
            Display.Apply();
        }

        bool vsync = settings.VSync;
        if (Toggle("Synchronisation verticale", ref vsync))
        {
            settings.VSync = vsync;
            Display.Apply();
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
            Display.Apply();
        }

        if (settings.VSync) Note("Avec la synchronisation verticale, le jeu ne dépasse jamais la fréquence de l'écran.");
    }

    private static void DrawGraphics(GameSettings settings)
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

    private static void DrawGame(GameSettings settings)
    {
        settings.Sensitivity = Slider("Sensibilité de la souris", settings.Sensitivity, 0.5f, 20f, 0.5f, v => $"{v:0.0}");

        bool invert = settings.InvertMouse, fps = settings.ShowFps, position = settings.ShowPosition;
        if (Toggle("Inverser la souris (haut / bas)", ref invert)) settings.InvertMouse = invert;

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

    private static void DrawKeys(GameSettings settings)
    {
        if (waitingFor is { } action) ReadKey(settings, action);

        foreach ((GameAction rowAction, string name) in actions)
        {
            bool waiting = waitingFor == rowAction;
            Rectangle area = Row(name);
            if (DrawButton(area, waiting ? "Appuyez sur une touche" : settings.Keys[rowAction].Label, waiting ? accent : widgetColor))
                waitingFor = rowAction;
        }
    }

    private static void ReadKey(GameSettings settings, GameAction action)
    {
        KeyboardKey key = (KeyboardKey)GetKeyPressed();
        if (key == KeyboardKey.Null) return;
        waitingFor = null;
        // Escape cancels, and F11 is always used for the window
        if (key is KeyboardKey.Escape or KeyboardKey.F11) return;

        // The character gives the real key: Z and Y are swapped on a Swiss keyboard for example
        int character = GetCharPressed();
        string label = keyNames.TryGetValue(key, out string? name) ? name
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
    private static Rectangle Row(string name, bool enabled = true)
    {
        float height = 6 * unit;
        DrawRectangleRec(new Rectangle(x, y, width, height), rowColor);
        DrawLabel(name, x + 2 * unit, y, height, enabled ? Color.RayWhite : Color.Gray);
        Rectangle area = new(x + width * 0.52f, y, width * 0.48f, height);
        y += height + 1 * unit;
        return area;
    }

    /// <summary>Two arrows to go through a list</summary>
    private static bool Choice(string name, string value, ref int index, int count, bool enabled = true)
    {
        Rectangle area = Row(name, enabled);
        DrawCentered(value, area, enabled ? Color.RayWhite : Color.Gray);
        if (!enabled) return false;

        int step = 0;
        if (DrawButton(area with { Width = area.Height }, "<", widgetColor)) step = -1;
        if (DrawButton(area with { X = area.X + area.Width - area.Height, Width = area.Height }, ">", widgetColor)) step = 1;
        if (step == 0) return false;
        index = (Math.Max(index, 0) + step + count) % count;
        return true;
    }

    private static bool Toggle(string name, ref bool value)
    {
        if (!DrawButton(Row(name), value ? "Oui" : "Non", value ? accent : widgetColor)) return false;
        value = !value;
        return true;
    }

    private static float Slider(string name, float value, float min, float max, float step, Func<float, string> format)
    {
        Rectangle area = Row(name);
        float textWidth = 14 * unit;
        Rectangle bar = new(area.X, area.Y + area.Height * 0.36f, area.Width - textWidth, area.Height * 0.28f);

        Vector2 mouse = GetMousePosition();
        bool over = CheckCollisionPointRec(mouse, area with { Width = bar.Width });
        if (over && IsMouseButtonPressed(MouseButton.Left)) draggedSlider = name;
        bool dragged = draggedSlider == name;
        if (dragged)
        {
            float wanted = min + Math.Clamp((mouse.X - bar.X) / bar.Width, 0f, 1f) * (max - min);
            value = Math.Clamp(MathF.Round(wanted / step) * step, min, max);
        }
        hovered |= over || dragged;

        float filled = (value - min) / (max - min) * bar.Width;
        DrawRectangleRec(bar, widgetColor);
        DrawRectangleRec(bar with { Width = filled }, accent);
        DrawRectangleRec(new Rectangle(bar.X + filled - unit * 0.7f, area.Y + area.Height * 0.2f, unit * 1.4f, area.Height * 0.6f), Color.RayWhite);
        DrawCentered(format(value), new Rectangle(bar.X + bar.Width, area.Y, textWidth, area.Height), Color.RayWhite);
        return value;
    }

    private static bool DrawButton(Rectangle area, string text, Color color)
    {
        bool over = CheckCollisionPointRec(GetMousePosition(), area) && draggedSlider == null;
        hovered |= over;
        DrawRectangleRec(area, over && color.Equals(widgetColor) ? hoverColor : color);
        DrawCentered(text, area, Color.White);
        return over && IsMouseButtonPressed(MouseButton.Left);
    }

    private static void Note(string text)
    {
        DrawLabel(text, x, y, 5 * unit, Color.LightGray, 2.2f);
    }

    private static void DrawLabel(string text, float left, float top, float height, Color color, float size = 3f)
    {
        int fontSize = (int)(size * unit);
        DrawText(text, (int)left, (int)(top + (height - fontSize) / 2), fontSize, color);
    }

    private static void DrawCentered(string text, Rectangle area, Color color)
    {
        int fontSize = (int)(3 * unit), textWidth = MeasureText(text, fontSize);
        DrawText(text, (int)(area.X + (area.Width - textWidth) / 2), (int)(area.Y + (area.Height - fontSize) / 2), fontSize, color);
    }

    #endregion
}
