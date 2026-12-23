namespace DeadOpsArcade3D.Services.Gameplay;

using System.Numerics;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Entities;

/// <inheritdoc />
public class RemotePlayerService : IRemotePlayerService
{
    private readonly IBulletService _bullets;
    private readonly Dictionary<int, Player> _players = new();
    private readonly List<int> _gone = new();

    /// <summary>Creates an empty list of players</summary>
    public RemotePlayerService(IBulletService bullets)
    {
        _bullets = bullets;
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<int, Player> Players => _players;

    /// <inheritdoc />
    public void Apply(DtoPlayerState[] states)
    {
        foreach (Player player in _players.Values) player.IsPresent = false;

        foreach (DtoPlayerState state in states)
        {
            if (!_players.TryGetValue(state.Id, out Player? player))
            {
                _players[state.Id] = player = new Player();
                player.Position = player.PreviousPosition = state.Position;
                player.Feet = player.PreviousFeet = state.Feet;
            }

            player.IsPresent = true;
            player.Nickname = state.Nickname;
            player.Skin = state.Skin;
            player.ServerPosition = state.Position;
            player.ServerFeet = state.Feet;
            player.Angle = MathF.Atan2(state.Direction.X, state.Direction.Z);
            // Keep our own counter, unless it drifts too far
            if (player.Animation != state.Animation || Math.Abs(player.AnimationFrame - state.Frame) > 6)
                player.AnimationFrame = state.Frame;
            player.Animation = state.Animation;

            if (state.Fired) _bullets.Fire(state.Position, state.Direction, player);
        }

        _gone.Clear();
        foreach ((int id, Player player) in _players)
            if (!player.IsPresent)
                _gone.Add(id);
        foreach (int id in _gone) _players.Remove(id);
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
