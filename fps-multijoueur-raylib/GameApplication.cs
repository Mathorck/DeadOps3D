namespace DeadOpsArcade3D;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Models.Settings;
using DeadOpsArcade3D.Renderables;
using DeadOpsArcade3D.Renderables.Hud;
using DeadOpsArcade3D.Renderables.Widgets;
using DeadOpsArcade3D.Renderables.World;
using DeadOpsArcade3D.Screens;
using DeadOpsArcade3D.Services.Audio;
using DeadOpsArcade3D.Services.Gameplay;
using DeadOpsArcade3D.Services.Network;
using static Raylib_cs.Raylib;

/// <summary>
///     Shows one screen after the other in the same window. Used by the PC version and by the web version,
///     which only differ by the services they give
/// </summary>
public class GameApplication
{
    private readonly ISettingsService _settings;
    private readonly INicknameService _nickname;
    private readonly IDisplayService _display;
    private readonly IMapService _map;
    private readonly IClientService _client;
    private readonly IServerService? _server;
    private readonly IDiscoveryService? _discovery;
    private readonly string _address;
    private readonly IServerStatusService _mainServer = new ServerStatusService($"https://{NetworkSettings.ONLINE_HOST}");
    private readonly ITouchInputService _touch;
    private IScreen? _screen;

    // Shared by the screens before the game, null during a game
    private LauncherScene? _scene;
    private TitleSign? _title;

    /// <summary>Creates the application. The window is opened by Open</summary>
    /// <param name="settings">Settings of the player</param>
    /// <param name="nickname">Nickname of the player</param>
    /// <param name="display">Window and sound</param>
    /// <param name="map">Walls of the map</param>
    /// <param name="client">Connection to the other players</param>
    /// <param name="server">Hosts games, null in a browser</param>
    /// <param name="discovery">Finds games, null in a browser</param>
    /// <param name="address">Address of the host, if it is already known</param>
    /// <param name="touch">Receives the fingers, null if there is no touch screen</param>
    public GameApplication(ISettingsService settings, INicknameService nickname, IDisplayService display, IMapService map,
        IClientService client, IServerService? server = null, IDiscoveryService? discovery = null, string address = "",
        ITouchInputService? touch = null)
    {
        _settings = settings;
        _nickname = nickname;
        _display = display;
        _map = map;
        _client = client;
        _server = server;
        _discovery = discovery;
        _address = address;
        _touch = touch ?? new TouchInputService();
    }

    /// <summary>True if the server must keep running after the window is closed</summary>
    public bool IsServerOnly { get; private set; }

    /// <summary>Opens the window on the first screen</summary>
    public void Open()
    {
        _settings.Load();
        _display.Open();
        SetExitKey(KeyboardKey.Null); // each screen decides what Escape does
        _screen = CreateNickname();
    }

    /// <summary>Runs one frame of the current screen</summary>
    /// <returns>False once the player has left the program</returns>
    public bool RunFrame()
    {
        if (_screen?.RunFrame() is not { } next) return _screen != null;

        IScreen previous = _screen;
        previous.Unload();
        if (next == NextScreen.Game || (next != NextScreen.Launcher && _display.HasWindow)) CloseScene();
        // A web page cannot close itself: goes back to the start instead
        if (next == NextScreen.Quit && !_display.HasWindow)
            _screen = previous is NicknameScreen ? CreateNickname() : CreateLauncher("");
        else
            _screen = next switch
            {
                NextScreen.Game => CreateGame(),
                NextScreen.Launcher => CreateLauncher(previous is GameScreen ? "L'hôte a quitté la partie" : ""),
                _ => null
            };
        IsServerOnly = next == NextScreen.ServerOnly;
        return _screen != null;
    }

    /// <summary>Saves the settings and closes the window</summary>
    public void Close()
    {
        _display.Close();
    }

    /// <summary>Text field under a point of the current screen, null if there is none</summary>
    public TextField? FindTextField(Vector2 point)
    {
        return _screen?.FindTextField(point);
    }

    private IScreen CreateNickname()
    {
        (LauncherScene scene, TitleSign title) = OpenScene();
        return new NicknameScreen(_nickname, _display, scene, title);
    }

    private IScreen CreateLauncher(string message)
    {
        (LauncherScene scene, TitleSign title) = OpenScene();
        return new LauncherScreen(_display, _nickname, _client, _server, _discovery, new SettingsMenu(_settings, _display),
            new SkinSelector(_settings, scene), scene, title, message, _address, _mainServer);
    }

    private (LauncherScene Scene, TitleSign Title) OpenScene()
    {
        if (_scene == null)
        {
            FullScreenMessage.Draw("Chargement...", Color.Black, Color.RayWhite);
            _scene = new LauncherScene(_settings);
            _scene.Load();
            _title = new TitleSign();
        }
        return (_scene, _title!);
    }

    private void CloseScene()
    {
        _scene?.Unload();
        _scene = null;
    }

    /// <summary>Every game starts with new objects, so nothing is left from the previous one</summary>
    private IScreen CreateGame()
    {
        ILocalPlayerService localPlayer = new LocalPlayerService(_map, _nickname, _settings);
        IBulletService bullets = new BulletService(_map, localPlayer);
        IRemotePlayerService remotePlayers = new RemotePlayerService();
        IWeaponService weapon = new WeaponService(localPlayer, bullets, _client);
        IEmoteService emotes = new EmoteService();
        IKillFeedService killFeed = new KillFeedService();
        IGameplayService gameplay = new GameplayService(_client, localPlayer, remotePlayers, weapon, bullets, emotes, killFeed);
        ISoundService sound = new SoundService(bullets, weapon, localPlayer, remotePlayers);

        Psx psx = new(_settings, _map);
        Lighting lighting = new(_map, psx);
        Visibility visibility = new(_map);
        PauseMenuRenderable menu = new(new SettingsMenu(_settings, _display, "Reprendre", "Quitter"), _display);

        // Players first: the walls behind them are then skipped
        IRenderable[] world =
        {
            new PlayerRenderable(remotePlayers, new CharacterModels(psx), lighting, visibility),
            new BulletRenderable(bullets, psx, lighting, visibility),
            new MapRenderable(_map, psx, lighting, visibility),
            new LedRenderable(psx, lighting)
        };
        MiniMapRenderable miniMap = new(localPlayer, _map, lighting);
        PlayerListRenderable playerList = new(localPlayer, remotePlayers, _settings, _touch);
        IRenderable[] hud =
        {
            new CrosshairRenderable(),
            new TouchControlsRenderable(_touch),
            miniMap,
            new HealthAndAmmoRenderable(localPlayer, _settings),
            new KillFeedRenderable(killFeed, miniMap, playerList),
            playerList,
            new EmoteWheelRenderable(emotes),
            menu,
            new DebugInfoRenderable(localPlayer, _settings)
        };
        GameRenderer renderer = new(_settings, localPlayer, psx, lighting, visibility, world,
            new WeaponRenderable(weapon, localPlayer, psx, lighting), hud);

        return new GameScreen(_display, _settings, _client, _map, localPlayer, gameplay, emotes, sound, renderer, menu, _touch);
    }
}
