namespace DeadOpsArcade3D.Models.Dtos;

using System.Numerics;
using DeadOpsArcade3D.Interfaces;

/// <summary>Another player has fired</summary>
public sealed record DtoShot : IServerMessage
{
    /// <summary>Creates the message</summary>
    public DtoShot(int playerId, Vector3 position, Vector3 direction)
    {
        PlayerId = playerId;
        Position = position;
        Direction = direction;
    }

    /// <summary>Player who fired</summary>
    public int PlayerId { get; }

    /// <summary>Position of the eyes of this player</summary>
    public Vector3 Position { get; }

    /// <summary>Direction of the bullet (length 1)</summary>
    public Vector3 Direction { get; }
}
