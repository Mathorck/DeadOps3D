namespace DeadOpsArcade3D.Interfaces.Services;

/// <summary>Hosts a game</summary>
public interface IServerService
{
    /// <summary>Starts the server, in its own threads</summary>
    /// <param name="port">TCP port</param>
    /// <param name="name">Name shown in the server list</param>
    /// <exception cref="System.Net.Sockets.SocketException">The port is already in use</exception>
    void Start(int port, string name);
}
