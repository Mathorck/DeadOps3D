namespace DeadOpsArcade3D.Services.Network;

/// <summary>A player connected to the server. State and Fired are protected by a lock on this object</summary>
internal abstract class Connection : IDisposable
{
    /// <summary>Message being sent</summary>
    public Task Sending { get; set; } = Task.CompletedTask;

    /// <summary>Fields of the last message, null if there is none yet</summary>
    public string[]? State { get; set; }

    /// <summary>True if the player fired since the last send</summary>
    public bool Fired { get; set; }

    /// <summary>Waits for the next message</summary>
    /// <returns>Null once the player has left</returns>
    public abstract string? Read();

    /// <summary>Sends a message, without the end of the line</summary>
    public abstract Task Send(string message);

    /// <summary>Closes the connection</summary>
    public abstract void Dispose();
}
