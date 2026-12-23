namespace DeadOpsArcade3D.Tests.Tools;

using DeadOpsArcade3D.Interfaces.Services;

/// <summary>Announces nothing: a server never closes the fixed port of the search, and most tests do not need it</summary>
public sealed class SilentDiscovery : IDiscoveryService
{
    private Func<int> _playerCount = () => 0;

    /// <summary>Number of players that the server would announce</summary>
    public int PlayerCount => _playerCount();

    /// <inheritdoc />
    public void Announce(string name, int gamePort, Func<int> playerCount)
    {
        _playerCount = playerCount;
    }

    /// <inheritdoc />
    public IDiscoverySearch StartSearch()
    {
        throw new NotSupportedException();
    }
}
