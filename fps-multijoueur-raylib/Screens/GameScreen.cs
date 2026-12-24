namespace DeadOpsArcade3D.Screens;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Models.Settings;
using DeadOpsArcade3D.Renderables;
using DeadOpsArcade3D.Renderables.Hud;
using DeadOpsArcade3D.Services.Gameplay;
using static Raylib_cs.Raylib;

/// <summary>
///     The game: reads the input, advances the rules (GameplayService), then draws (GameRenderer).
///     The rules run at 60 steps per second, drawing runs as fast as the screen allows
/// </summary>
public class GameScreen : IScreen
{
    private const int LOADING_FRAMES = 2;
    private const float TOUCH_SPEED = 0.5f; // degrees per unit of the touch layout: a third of the height is a quarter turn by default

    private readonly IDisplayService _display;
    private readonly ISettingsService _settings;
    private readonly IClientService _client;
    private readonly IMapService _map;
    private readonly ILocalPlayerService _localPlayer;
    private readonly IGameplayService _gameplay;
    private readonly IEmoteService _emotes;
    private readonly ISoundService _sound;
    private readonly GameRenderer _renderer;
    private readonly PauseMenuRenderable _menu;
    private readonly ITouchInputService _touch;
    private PlayerInput _input;
    private float _accumulator;
    private int _loadingFrames;

    /// <summary>Creates a game. The player must already be connected to a server</summary>
    public GameScreen(IDisplayService display, ISettingsService settings, IClientService client, IMapService map, ILocalPlayerService localPlayer,
        IGameplayService gameplay, IEmoteService emotes, ISoundService sound, GameRenderer renderer, PauseMenuRenderable menu, ITouchInputService touch)
    {
        _display = display;
        _settings = settings;
        _client = client;
        _map = map;
        _localPlayer = localPlayer;
        _gameplay = gameplay;
        _emotes = emotes;
        _sound = sound;
        _renderer = renderer;
        _menu = menu;
        _touch = touch;
    }

    /// <inheritdoc />
    public NextScreen? RunFrame()
    {
        if (_loadingFrames < LOADING_FRAMES)
        {
            FullScreenMessage.Draw("Chargement...", Color.Black, Color.RayWhite);
            _loadingFrames++; // the message must be on the screen before the long loading starts
            if (_loadingFrames == LOADING_FRAMES) Load();
            return null;
        }

        if (_menu.IsQuitRequested || _display.IsCloseRequested) return NextScreen.Quit;
        if (!_client.IsConnected) return NextScreen.Launcher; // the connection to the host is lost

        ReadInput();

        // At most 0.1 s at once, so the game does not race to catch up after a freeze
        _accumulator = Math.Min(_accumulator + GetFrameTime(), 0.1f);
        while (_accumulator >= GameplayService.STEP)
        {
            _gameplay.Update(_input, _menu.IsOpen);
            _input.Jump = _input.Fire = _input.Reload = false;
            _accumulator -= GameplayService.STEP;
        }

        _renderer.Draw(_accumulator / GameplayService.STEP);
        return null;
    }

    /// <inheritdoc />
    public void Unload()
    {
        _client.Disconnect();
        _touch.IsActive = false;
        if (IsCursorHidden()) EnableCursor(); // already visible if the menu was open
        _sound.Unload();
        _renderer.Unload();
    }

    private void Load()
    {
        _map.Load(MapFile.ReadWalls());
        _renderer.Load();
        _sound.Load();
        if (!_display.IsTouch) DisableCursor();
    }

    private void ReadInput()
    {
        _display.Update();
        _menu.ReadKeyboard();
        if (_touch.TakeMenuRequest()) _menu.Open();
        _touch.IsActive = _display.IsTouch && !_menu.IsOpen;
        if (_menu.IsOpen)
        {
            _input = new PlayerInput();
            _emotes.Cancel();
            return;
        }

        if (_display.IsTouch)
        {
            ReadTouch();
            return;
        }

        GameSettings settings = _settings.Current;
        Vector2 mouse = GetMouseDelta() * settings.Sensitivity * 0.01f;
        Dictionary<GameAction, KeyBinding> keys = settings.Keys;
        ReadEmotes(keys[GameAction.Emote].Key);
        if (_emotes.IsOpen) _emotes.Point(mouse);
        else _localPlayer.Look(mouse.X, settings.InvertMouse ? -mouse.Y : mouse.Y);

        _input.Forward = IsKeyDown(keys[GameAction.Forward].Key);
        _input.Backward = IsKeyDown(keys[GameAction.Backward].Key);
        _input.Left = IsKeyDown(keys[GameAction.Left].Key);
        _input.Right = IsKeyDown(keys[GameAction.Right].Key);
        _input.Sprint = IsKeyDown(keys[GameAction.Sprint].Key);

        _input.Crouch = IsKeyDown(keys[GameAction.Crouch].Key);

        // A press is kept until the next logic step, otherwise it could be lost
        _input.Jump |= IsKeyPressed(keys[GameAction.Jump].Key);
        _input.JumpHeld = IsKeyDown(keys[GameAction.Jump].Key);
        _input.Fire |= !_emotes.IsOpen && IsMouseButtonPressed(MouseButton.Left);
        _input.Reload |= IsKeyPressed(keys[GameAction.Reload].Key);
    }

    /// <summary>The first finger also moves the mouse of Raylib, which is therefore ignored here</summary>
    private void ReadTouch()
    {
        GameSettings settings = _settings.Current;
        _touch.Resize(GetScreenWidth(), GetScreenHeight());
        Vector2 look = _touch.Read(ref _input) * settings.Sensitivity * TOUCH_SPEED;
        _localPlayer.Look(look.X, settings.InvertMouse ? -look.Y : look.Y);

        if (_touch.EmoteDrag is { } drag)
        {
            if (!_emotes.IsOpen) _emotes.Open();
            _emotes.PointAt(drag);
        }
        else if (_emotes.IsOpen) _emotes.Close(); // plays the selected emote
    }

    private void ReadEmotes(KeyboardKey wheelKey)
    {
        if (IsKeyPressed(wheelKey)) _emotes.Open();
        if (IsKeyReleased(wheelKey)) _emotes.Close();

        // Shortcuts: Ctrl + the number of the emote
        if (!IsKeyDown(KeyboardKey.LeftControl)) return;
        for (int i = 0; i < _emotes.Emotes.Count; i++)
            if (IsKeyPressed(KeyboardKey.One + i)) _emotes.Play(_emotes.Emotes[i].Animation);
    }
}
