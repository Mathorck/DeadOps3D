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
    private readonly IDisplayService _display;
    private readonly ISettingsService _settings;
    private readonly IClientService _client;
    private readonly IMapService _map;
    private readonly ILocalPlayerService _localPlayer;
    private readonly IGameplayService _gameplay;
    private readonly ISoundService _sound;
    private readonly GameRenderer _renderer;
    private readonly PauseMenuRenderable _menu;
    private PlayerInput _input;

    /// <summary>Creates a game. The player must already be connected to a server</summary>
    public GameScreen(IDisplayService display, ISettingsService settings, IClientService client, IMapService map, ILocalPlayerService localPlayer,
        IGameplayService gameplay, ISoundService sound, GameRenderer renderer, PauseMenuRenderable menu)
    {
        _display = display;
        _settings = settings;
        _client = client;
        _map = map;
        _localPlayer = localPlayer;
        _gameplay = gameplay;
        _sound = sound;
        _renderer = renderer;
        _menu = menu;
    }

    /// <inheritdoc />
    public NextScreen Show()
    {
        FullScreenMessage.Draw("Chargement...", Color.Black, Color.RayWhite);
        _map.Load(MapFile.ReadWalls());
        _renderer.Load();
        _sound.Load();
        DisableCursor();

        // Goes back to the launcher if the connection to the host is lost
        NextScreen next = NextScreen.Launcher;
        float accumulator = 0;
        while (_client.IsConnected)
        {
            if (_menu.IsQuitRequested || WindowShouldClose())
            {
                next = NextScreen.Quit;
                break;
            }

            ReadInput();

            // At most 0.1 s at once, so the game does not race to catch up after a freeze
            accumulator = Math.Min(accumulator + GetFrameTime(), 0.1f);
            while (accumulator >= GameplayService.STEP)
            {
                _gameplay.Update(_input, _menu.IsOpen);
                _input.Jump = _input.Fire = _input.Reload = false;
                accumulator -= GameplayService.STEP;
            }

            _renderer.Draw(accumulator / GameplayService.STEP);
        }

        _client.Disconnect();
        if (IsCursorHidden()) EnableCursor(); // already visible if the menu was open
        _sound.Unload();
        _renderer.Unload();
        return next;
    }

    private void ReadInput()
    {
        _display.Update();
        _menu.ReadKeyboard();
        if (_menu.IsOpen)
        {
            _input = new PlayerInput();
            return;
        }

        GameSettings settings = _settings.Current;
        Vector2 mouse = GetMouseDelta() * settings.Sensitivity * 0.01f;
        _localPlayer.Look(mouse.X, settings.InvertMouse ? -mouse.Y : mouse.Y);

        Dictionary<GameAction, KeyBinding> keys = settings.Keys;
        _input.Forward = IsKeyDown(keys[GameAction.Forward].Key);
        _input.Backward = IsKeyDown(keys[GameAction.Backward].Key);
        _input.Left = IsKeyDown(keys[GameAction.Left].Key);
        _input.Right = IsKeyDown(keys[GameAction.Right].Key);
        _input.Sprint = IsKeyDown(keys[GameAction.Sprint].Key);

        _input.Crouch = IsKeyDown(keys[GameAction.Crouch].Key);

        // A press is kept until the next logic step, otherwise it could be lost
        _input.Jump |= IsKeyPressed(keys[GameAction.Jump].Key);
        _input.Fire |= IsMouseButtonPressed(MouseButton.Left);
        _input.Reload |= IsKeyPressed(keys[GameAction.Reload].Key);
        _input.Emote = IsKeyDown(KeyboardKey.LeftControl) ? ReadEmote() : null;
    }

    private static AnimationState? ReadEmote()
    {
        if (IsKeyDown(KeyboardKey.One)) return AnimationState.Dance;
        if (IsKeyDown(KeyboardKey.Two)) return AnimationState.ThumbsUp;
        if (IsKeyDown(KeyboardKey.Three)) return AnimationState.WalkJump;
        if (IsKeyDown(KeyboardKey.Four)) return AnimationState.Wave;
        if (IsKeyDown(KeyboardKey.Five)) return AnimationState.No;
        if (IsKeyDown(KeyboardKey.Six)) return AnimationState.Yes;
        return null;
    }
}
