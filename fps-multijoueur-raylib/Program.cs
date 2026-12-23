namespace DeadOpsArcade3D;

using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Services.Gameplay;
using DeadOpsArcade3D.Services.Network;
using DeadOpsArcade3D.Services.Settings;

/// <summary>Starts the PC version</summary>
internal class Program
{
    private static void Main()
    {
        Directory.SetCurrentDirectory(AppContext.BaseDirectory); // finds its files wherever it is started from

        ISettingsService settings = new SettingsService();
        IDiscoveryService discovery = new DiscoveryService();
        GameApplication game = new(settings, new NicknameService(), new DisplayService(settings), new MapService(),
            new ClientService(), new ServerService(discovery), discovery);

        game.Open();
        while (game.RunFrame())
        {
        }
        game.Close();

        if (game.IsServerOnly) Thread.Sleep(Timeout.Infinite); // the server runs in its own threads
    }
}
