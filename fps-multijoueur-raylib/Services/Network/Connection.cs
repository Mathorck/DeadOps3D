namespace DeadOpsArcade3D.Services.Network;

/// <summary>Main connection of a player, seen from the server</summary>
internal abstract class Connection : IDisposable
{
    /// <summary>Waits for the next message</summary>
    /// <returns>Null once the player has left, or if the message is too long to be one of ours</returns>
    public abstract string? Read();

    /// <summary>Sends a message, without the end of the line. The previous one must be sent</summary>
    public abstract Task Send(string message);

    /// <summary>Closes the connection</summary>
    public abstract void Dispose();
}
