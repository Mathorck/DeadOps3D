namespace DeadOpsArcade3D.Renderables.Widgets;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Enums;
using static Raylib_cs.Raylib;

/// <summary>Chooses the character of the player, who stands in the scene behind the launcher</summary>
public class SkinSelector : IWidget
{
    private const float BUTTON_SIZE = 10, NAME_SIZE = 6, COUNTER_SIZE = 3; // in units of the layout
    private const float ARROW_DISTANCE = 42;

    private static readonly PlayerSkin[] _skins = Enum.GetValues<PlayerSkin>();

    private readonly ISettingsService _settings;
    private readonly LauncherScene _scene;
    private readonly Button _previous = new("<");
    private readonly Button _next = new(">");

    /// <summary>Creates the selector</summary>
    /// <param name="settings">Where the choice is kept</param>
    /// <param name="scene">Shows the character</param>
    public SkinSelector(ISettingsService settings, LauncherScene scene)
    {
        _settings = settings;
        _scene = scene;
    }

    /// <summary>Draws the selector over the scene and handles the mouse and the arrow keys</summary>
    public void Draw()
    {
        Rectangle stage = UiLayout.Stage;
        float unit = UiLayout.Unit, size = BUTTON_SIZE * unit, middle = stage.X + stage.Width / 2;
        float distance = Math.Min(ARROW_DISTANCE * unit, stage.Width / 2 - size / 2 - 2 * unit), y = (GetScreenHeight() - size) / 2;
        _previous.Area = new Rectangle(middle - distance - size / 2, y, size, size);
        _next.Area = new Rectangle(middle + distance - size / 2, y, size, size);

        if (_previous.IsClicked || IsKeyPressed(KeyboardKey.Left)) Change(-1);
        if (_next.IsClicked || IsKeyPressed(KeyboardKey.Right)) Change(1);
        _previous.Draw();
        _next.Draw();

        PlayerSkin skin = _settings.Current.Skin;
        Rectangle line = new(stage.X, GetScreenHeight() - 16 * unit, stage.Width, NAME_SIZE * unit);
        UiText.DrawCentered(GetName(skin), line, NAME_SIZE * unit, UiColors.Text);
        line.Y += 7.5f * unit;
        line.Height = COUNTER_SIZE * unit;
        UiText.DrawCentered($"{Array.IndexOf(_skins, skin) + 1} / {_skins.Length}", line, COUNTER_SIZE * unit, UiColors.Dim);
    }

    /// <summary>True if this point is over one of the two arrows</summary>
    public bool CheckCollision(Vector2 mousePosition)
    {
        return _previous.CheckCollision(mousePosition) || _next.CheckCollision(mousePosition);
    }

    private void Change(int step)
    {
        int index = Array.IndexOf(_skins, _settings.Current.Skin);
        _settings.Current.Skin = _skins[(index + step + _skins.Length) % _skins.Length];
        _settings.Save();
        _scene.Greet();
    }

    private static string GetName(PlayerSkin skin)
    {
        return skin switch
        {
            PlayerSkin.Robot => "Robot",
            PlayerSkin.Astronaut => "Astronaute",
            PlayerSkin.Octopus => "Pieuvre",
            PlayerSkin.Costaud => "Le Costaud",
            _ => skin.ToString()
        };
    }
}
