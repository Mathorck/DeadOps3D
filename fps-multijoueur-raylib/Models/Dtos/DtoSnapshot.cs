namespace DeadOpsArcade3D.Models.Dtos;

using DeadOpsArcade3D.Interfaces;

/// <summary>Where the other players are. Some can be missing: a big snapshot comes in several parts</summary>
public sealed record DtoSnapshot : IServerMessage
{
    /// <summary>Creates the message</summary>
    public DtoSnapshot(int sequence, DtoPlayerState[] states)
    {
        Sequence = sequence;
        States = states;
    }

    /// <summary>Increases with time: the same number in two messages is the same moment</summary>
    public int Sequence { get; }

    /// <summary>States of the other players</summary>
    public DtoPlayerState[] States { get; }
}
