namespace DeadOpsArcade3D.Models.Dtos;

using DeadOpsArcade3D.Interfaces;

/// <summary>Another player has left the game</summary>
public sealed record DtoPlayerLeft : IServerMessage
{
    /// <summary>Creates the message</summary>
    public DtoPlayerLeft(int id)
    {
        Id = id;
    }

    /// <summary>Number given by the server</summary>
    public int Id { get; }
}
