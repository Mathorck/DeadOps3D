namespace DeadOpsArcade3D.Renderables.Widgets;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Enums;
using static Raylib_cs.Raylib;

/// <summary>Chooses the character of the player, with a 3D preview that fills the window</summary>
public class SkinSelector : IWidget
{
    private const float ANIM_FPS = 60f; // Raylib samples glTF animations 60 times per second
    private const float TURN_SPEED = 0.6f; // radians per second

    // High above the ground: the preview must not be hidden by the mist
    private static readonly Vector3 _feet = new(0, 10, 0);

    private static readonly Camera3D _camera = new(_feet + new Vector3(0, 0.45f, 1.7f), _feet + new Vector3(0, 0.26f, 0),
        Vector3.UnitY, 35f, CameraProjection.Perspective);

    private static readonly PlayerSkin[] _skins = Enum.GetValues<PlayerSkin>();
    private static readonly Color _buttonColor = new(70, 74, 90, 255);
    private static readonly Color _hoverColor = new(100, 106, 128, 255);

    private readonly ISettingsService _settings;
    private readonly Psx _psx;
    private readonly CharacterModels _models;
    private readonly Button _previous = new("<", _buttonColor, _hoverColor, Color.White);
    private readonly Button _next = new(">", _buttonColor, _hoverColor, Color.White);
    private Texture2D _light;
    private bool _isLoaded;
    private float _time;

    /// <summary>Creates the selector. Nothing is loaded before the first Draw</summary>
    /// <param name="settings">Where the choice is kept</param>
    /// <param name="psx">PS1 style rendering, used only by this selector</param>
    /// <param name="models">Characters, used only by this selector</param>
    public SkinSelector(ISettingsService settings, Psx psx, CharacterModels models)
    {
        _settings = settings;
        _psx = psx;
        _models = models;
    }

    /// <summary>Draws the selector and handles the mouse and the arrow keys</summary>
    public void Draw()
    {
        Load();
        _time += GetFrameTime();
        DrawPreview();

        float size = GetScreenHeight() * 0.1f, y = GetScreenHeight() * 0.5f - size / 2;
        _previous.Area = new Rectangle(GetScreenWidth() * 0.25f - size / 2, y, size, size);
        _next.Area = new Rectangle(GetScreenWidth() * 0.75f - size / 2, y, size, size);

        bool overPrevious = _previous.CheckCollision(GetMousePosition()), overNext = _next.CheckCollision(GetMousePosition());
        bool clicked = IsMouseButtonPressed(MouseButton.Left);
        if ((overPrevious && clicked) || IsKeyPressed(KeyboardKey.Left)) Change(-1);
        if ((overNext && clicked) || IsKeyPressed(KeyboardKey.Right)) Change(1);
        _previous.Draw();
        _next.Draw();

        PlayerSkin skin = _settings.Current.Skin;
        int fontSize = WidgetLayout.FontSize;
        DrawCentered(GetName(skin), 0.84f, fontSize * 2, Color.RayWhite);
        DrawCentered($"{Array.IndexOf(_skins, skin) + 1} / {_skins.Length}", 0.92f, fontSize, Color.LightGray);
    }

    /// <summary>True if this point is over one of the two arrows</summary>
    public bool CheckCollision(Vector2 mousePosition)
    {
        return _previous.CheckCollision(mousePosition) || _next.CheckCollision(mousePosition);
    }

    /// <summary>Frees the models. Does nothing if the selector was never drawn</summary>
    public void Unload()
    {
        if (!_isLoaded) return;
        _isLoaded = false;
        _models.Unload();
        UnloadTexture(_light);
        _psx.Unload();
    }

    private void Load()
    {
        if (_isLoaded) return;
        _isLoaded = true;
        _psx.Load();
        // The same light everywhere, instead of the light of the map
        Image image = GenImageColor(1, 1, new Color(165, 165, 175, 255));
        _light = LoadTextureFromImage(image);
        UnloadImage(image);
        _models.Load(_light);
    }

    private void DrawPreview()
    {
        // Says hello, then waits
        PlayerSkin skin = _settings.Current.Skin;
        int frame = (int)(_time * ANIM_FPS);
        bool waving = frame < _models.GetFrameCount(skin, AnimationState.Wave);

        _psx.Begin(_camera);
        BeginMode3D(_camera);
        _models.Draw(skin, waving ? AnimationState.Wave : AnimationState.Idle, frame, _feet, MathF.Sin(_time * TURN_SPEED) * 0.9f);
        EndMode3D();
        _psx.End();
    }

    private void Change(int step)
    {
        int index = Array.IndexOf(_skins, _settings.Current.Skin);
        _settings.Current.Skin = _skins[(index + step + _skins.Length) % _skins.Length];
        _settings.Save();
        _time = 0;
    }

    private static string GetName(PlayerSkin skin)
    {
        return skin switch
        {
            PlayerSkin.Robot => "Robot",
            PlayerSkin.Astronaut => "Astronaute",
            PlayerSkin.Octopus => "Pieuvre",
            _ => skin.ToString()
        };
    }

    private static void DrawCentered(string text, float y, int fontSize, Color color)
    {
        DrawText(text, (GetScreenWidth() - MeasureText(text, fontSize)) / 2, (int)(GetScreenHeight() * y) - fontSize / 2, fontSize, color);
    }
}
