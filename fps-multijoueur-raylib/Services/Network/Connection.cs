namespace DeadOpsArcade3D.Services.Network;

using System.Net.Sockets;

/// <summary>A player connected to the server. State and Fired are protected by a lock on this object</summary>
internal class Connection
{
    /// <summary>Creates a connection</summary>
    public Connection(TcpClient client)
    {
        Client = client;
    }

    /// <summary>Connection to the player</summary>
    public TcpClient Client { get; }

    /// <summary>Message being sent</summary>
    public Task Sending { get; set; } = Task.CompletedTask;

    /// <summary>Fields of the last message, null if there is none yet</summary>
    public string[]? State { get; set; }

    /// <summary>True if the player fired since the last send</summary>
    public bool Fired { get; set; }
}
