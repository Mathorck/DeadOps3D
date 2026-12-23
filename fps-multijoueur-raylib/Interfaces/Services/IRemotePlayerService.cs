namespace DeadOpsArcade3D.Interfaces.Services;

using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Entities;

/// <summary>The other players</summary>
public interface IRemotePlayerService : IUpdatable
{
    /// <summary>The other players whose position is known, by id</summary>
    IReadOnlyDictionary<int, Player> Players { get; }

    /// <summary>Finds another player, even without a position yet</summary>
    /// <returns>Null if this player is not in the game</returns>
    Player? Find(int id);

    /// <summary>Adds a player. Not shown before its first position</summary>
    void Add(DtoPlayerJoined message);

    /// <summary>Removes a player who has left</summary>
    void Remove(int id);

    /// <summary>Applies the latest positions. Those of unknown players are ignored</summary>
    void Apply(DtoPlayerState[] states);
}
