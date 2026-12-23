namespace DeadOpsArcade3D.Interfaces.Services;

using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using DeadOpsArcade3D.Models.Entities;

/// <summary>Connection to the server</summary>
public interface IClientService
{
    /// <summary>False before Connect, and once the server has stopped or cannot be reached any more</summary>
    bool IsConnected { get; }

    /// <summary>Connects to a server, without blocking the window</summary>
    /// <returns>False if the server cannot be reached</returns>
    Task<bool> Connect(string host, int port);

    /// <summary>Leaves the server</summary>
    void Disconnect();

    /// <summary>Gives the next received message, if there is one</summary>
    bool TryReceive([NotNullWhen(true)] out IServerMessage? message);

    /// <summary>Enters the game. Call it once, when the game is loaded</summary>
    void Join(LocalPlayer player);

    /// <summary>Tells the others that the player has fired</summary>
    /// <param name="eye">Position of the eyes</param>
    /// <param name="direction">Where the bullet goes (length 1)</param>
    void Fire(Vector3 eye, Vector3 direction);

    /// <summary>Tells the server that the player of this PC was killed</summary>
    /// <param name="killerId">Player whose bullet killed</param>
    void ReportDeath(int killerId);

    /// <summary>Sends the position and the animation of the player. Call it 30 times per second</summary>
    void Send(LocalPlayer player);
}
