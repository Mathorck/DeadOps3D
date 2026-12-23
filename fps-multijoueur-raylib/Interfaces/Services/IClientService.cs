namespace DeadOpsArcade3D.Interfaces.Services;

using DeadOpsArcade3D.Models.Dtos;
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
    bool TryReceive([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out DtoPlayerState[]? states);

    /// <summary>The next message will say that the player fired</summary>
    void Fire();

    /// <summary>Sends the player's state to the server</summary>
    void Send(LocalPlayer player);
}
