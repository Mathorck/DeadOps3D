namespace DeadOpsArcade3D.Interfaces.Services;

/// <summary>Finds the games on the local network</summary>
public interface IDiscoveryService
{
    /// <summary>Server side: replies to the launchers looking for a game</summary>
    void Announce(string name, int gamePort, Func<int> playerCount);

    /// <summary>Launcher side: searches until the result is disposed</summary>
    IDiscoverySearch StartSearch();
}
