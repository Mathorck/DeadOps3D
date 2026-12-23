namespace DeadOpsArcade3D.Services.Gameplay;

using System.Numerics;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Entities;

/// <inheritdoc />
public class RemotePlayerService : IRemotePlayerService
{
    private readonly Dictionary<int, Player> _all = new();
    private readonly Dictionary<int, Player> _players = new(); // only those with a position

    /// <inheritdoc />
    public IReadOnlyDictionary<int, Player> Players => _players;

    /// <inheritdoc />
    public Player? Find(int id)
    {
        return _all.GetValueOrDefault(id);
    }

    /// <inheritdoc />
    public void Add(DtoPlayerJoined message)
    {
        _all[message.Id] = new Player(message.Id, message.Nickname, message.Skin) { Kills = message.Kills, Deaths = message.Deaths };
    }

    /// <inheritdoc />
    public void Remove(int id)
    {
        _all.Remove(id);
        _players.Remove(id);
    }

    /// <inheritdoc />
    public void Apply(DtoPlayerState[] states)
    {
        foreach (DtoPlayerState state in states)
        {
            if (Find(state.Id) is not { } player) continue;
            if (_players.TryAdd(state.Id, player))
            {
                player.Position = player.PreviousPosition = state.Position;
                player.Feet = player.PreviousFeet = state.Feet;
            }

            player.ServerPosition = state.Position;
            player.ServerFeet = state.Feet;
            player.Angle = MathF.Atan2(state.Direction.X, state.Direction.Z);
            // Keep our own counter, unless it drifts too far. The one of the server goes back to 0 after 65535, ours does not
            int drift = (short)(state.Frame - player.AnimationFrame);
            if (player.Animation != state.Animation) player.AnimationFrame = state.Frame;
            else if (Math.Abs(drift) > 6) player.AnimationFrame += drift;
            player.Animation = state.Animation;
        }
    }

    /// <summary>The server sends 30 positions per second: glide from one to the next</summary>
    public void Update()
    {
        foreach (Player player in _players.Values)
        {
            player.PreviousPosition = player.Position;
            player.PreviousFeet = player.Feet;
            player.AnimationFrame++;
            if (Vector3.DistanceSquared(player.Position, player.ServerPosition) > 4f) // respawn
            {
                player.Position = player.PreviousPosition = player.ServerPosition;
                player.Feet = player.PreviousFeet = player.ServerFeet;
                continue;
            }
            player.Position = Vector3.Lerp(player.Position, player.ServerPosition, 0.4f);
            player.Feet = float.Lerp(player.Feet, player.ServerFeet, 0.4f);
        }
    }
}
