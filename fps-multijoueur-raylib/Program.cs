namespace DeadOpsArcade3D;

using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Renderables;
using DeadOpsArcade3D.Renderables.Hud;
using DeadOpsArcade3D.Renderables.Widgets;
using DeadOpsArcade3D.Renderables.World;
using DeadOpsArcade3D.Screens;
using DeadOpsArcade3D.Services.Audio;
using DeadOpsArcade3D.Services.Gameplay;
using DeadOpsArcade3D.Services.Network;
using DeadOpsArcade3D.Services.Settings;
using static Raylib_cs.Raylib;

/// <summary>
///     Creates the services, opens the window once, then shows one screen after the other in it
/// </summary>
internal class Program
{
    private readonly ISettingsService _settings = new SettingsService();
    private readonly INicknameService _nickname = new NicknameService();
    private readonly IDisplayService _display;
    private readonly IDiscoveryService _discovery;
    private readonly IServerService _server;
    private readonly IClientService _client;

    private Program()
    {
        _display = new DisplayService(_settings);
        _discovery = new DiscoveryService();
        _server = new ServerService(_discovery);
        _client = new ClientService();
    }

    private static void Main()
    {
        Directory.SetCurrentDirectory(AppContext.BaseDirectory); // finds its files wherever it is started from
        new Program().Run();
    }

    private void Run()
    {
        _settings.Load();
        _display.Open();
        SetExitKey(KeyboardKey.Null); // each screen decides what Escape does

        NextScreen next = new NicknameScreen(_nickname, _display).Show();
        string message = "";
        while (next is NextScreen.Launcher or NextScreen.Game)
        {
            IScreen screen = next == NextScreen.Game ? CreateGame() : CreateLauncher(message);
            next = screen.Show();
            message = "L'hôte a quitté la partie"; // the only way back from a game to the launcher
        }
        _display.Close();

        if (next == NextScreen.ServerOnly)
            Thread.Sleep(Timeout.Infinite); // the server runs in its own threads
    }

    private IScreen CreateLauncher(string message)
    {
        Psx psx = new(_settings, new MapService()); // no map in the launcher
        SkinSelector skinSelector = new(_settings, psx, new CharacterModels(psx));
        SettingsMenu settingsMenu = new(_settings, _display, "Retour");
        return new LauncherScreen(_display, _nickname, _client, _server, _discovery, settingsMenu, skinSelector, message);
    }

    /// <summary>Every game starts with new objects, so nothing is left from the previous one</summary>
    private IScreen CreateGame()
    {
        IMapService map = new MapService();
        ILocalPlayerService localPlayer = new LocalPlayerService(map, _nickname, _settings);
        IBulletService bullets = new BulletService(map, localPlayer);
        IRemotePlayerService remotePlayers = new RemotePlayerService(bullets);
        IWeaponService weapon = new WeaponService(localPlayer, bullets, _client);
        IGameplayService gameplay = new GameplayService(_client, localPlayer, remotePlayers, weapon, bullets);
        ISoundService sound = new SoundService(bullets, localPlayer);

        Psx psx = new(_settings, map);
        Lighting lighting = new(map, psx);
        Visibility visibility = new(map);
        PauseMenuRenderable menu = new(new SettingsMenu(_settings, _display, "Reprendre", "Quitter"));

        // Players first: the walls behind them are then skipped
        IRenderable[] world =
        {
            new PlayerRenderable(remotePlayers, new CharacterModels(psx), lighting, visibility),
            new BulletRenderable(bullets, psx, lighting, visibility),
            new MapRenderable(map, psx, lighting, visibility),
            new LedRenderable(psx, lighting)
        };
        IRenderable[] hud =
        {
            new CrosshairRenderable(),
            new MiniMapRenderable(localPlayer),
            new HealthAndAmmoRenderable(localPlayer, _settings),
            new PlayerListRenderable(localPlayer, remotePlayers, _settings),
            menu,
            new DebugInfoRenderable(localPlayer, _settings)
        };
        GameRenderer renderer = new(_settings, localPlayer, psx, lighting, visibility, world,
            new WeaponRenderable(weapon, localPlayer, psx, lighting), hud);

        return new GameScreen(_display, _settings, _client, map, localPlayer, gameplay, sound, renderer, menu);
    }
}
