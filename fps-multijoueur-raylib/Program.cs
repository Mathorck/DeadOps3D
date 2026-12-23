namespace DeadOpsArcade3D;

using System.Net.Sockets;
using DeadOpsArcade3D.Helpers;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Settings;
using DeadOpsArcade3D.Services.Gameplay;
using DeadOpsArcade3D.Services.Network;
using DeadOpsArcade3D.Services.Settings;

/// <summary>Starts the PC version, or only its server</summary>
internal class Program
{
    private const string SERVER_OPTION = "--server";
    private const string DEFAULT_SERVER_NAME = "Serveur Dead Ops";

    /// <summary>"--server [name]" hosts a game without any window, for example in a container</summary>
    private static int Main(string[] args)
    {
        Directory.SetCurrentDirectory(AppContext.BaseDirectory); // finds its files wherever it is started from
        if (args.Length > 0 && args[0] == SERVER_OPTION) return RunServer(string.Join(' ', args.Skip(1)));

        RunGame();
        return 0;
    }

    private static void RunGame()
    {
        ISettingsService settings = new SettingsService();
        IDiscoveryService discovery = new DiscoveryService();
        GameApplication game = new(settings, new NicknameService(), new DisplayService(settings), new MapService(),
            new PcClientService(), new ServerService(discovery), discovery);

        game.Open();
        while (game.RunFrame())
        {
        }
        game.Close();

        if (game.IsServerOnly) Thread.Sleep(Timeout.Infinite); // the server runs in its own threads
    }

    private static int RunServer(string name)
    {
        try
        {
            new ServerService(new DiscoveryService()).Start(NetworkSettings.GAME_PORT, string.IsNullOrWhiteSpace(name) ? DEFAULT_SERVER_NAME : name);
        }
        catch (SocketException e)
        {
            LogHelper.Error($"Cannot open port {NetworkSettings.GAME_PORT}: {e.SocketErrorCode}");
            return 1;
        }
        Thread.Sleep(Timeout.Infinite); // the server runs in its own threads
        return 0;
    }
}
