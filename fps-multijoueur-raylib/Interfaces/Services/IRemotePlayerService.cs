namespace DeadOpsArcade3D.Interfaces.Services;

using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Entities;

/// <summary>The other players</summary>
public interface IRemotePlayerService : IUpdatable
{
    /// <summary>The other players, by id</summary>
    IReadOnlyDictionary<int, Player> Players { get; }

    /// <summary>Applies a server message: it contains every connected player except us</summary>
    void Apply(DtoPlayerState[] states);
}
