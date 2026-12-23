namespace DeadOpsArcade3D.Services.Gameplay;

using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Entities;

/// <summary>
///     All the game rules, without any drawing. Always advances in steps of 1/60 s,
///     so the game runs at the same speed on every PC
/// </summary>
public class GameplayService : IGameplayService
{
    /// <summary>Duration of a step, in seconds</summary>
    public const float STEP = 1f / 60f;

    private const int TICKS_PER_SEND = 2; // 30 sends per second

    private readonly IClientService _client;
    private readonly ILocalPlayerService _localPlayer;
    private readonly IRemotePlayerService _remotePlayers;
    private readonly IWeaponService _weapon;
    private readonly IBulletService _bullets;
    private int _tick;

    /// <summary>Groups the rules of the game</summary>
    public GameplayService(IClientService client, ILocalPlayerService localPlayer, IRemotePlayerService remotePlayers,
        IWeaponService weapon, IBulletService bullets)
    {
        _client = client;
        _localPlayer = localPlayer;
        _remotePlayers = remotePlayers;
        _weapon = weapon;
        _bullets = bullets;
    }

    /// <inheritdoc />
    public void Update(in PlayerInput input, bool paused)
    {
        LocalPlayer player = _localPlayer.Player;
        player.PreviousPosition = player.Position;

        while (_client.TryReceive(out DtoPlayerState[]? states)) _remotePlayers.Apply(states);
        _remotePlayers.Update();

        if (!paused)
        {
            _localPlayer.Move(input);
            _weapon.Update(input);
        }
        _localPlayer.Animate(paused ? new PlayerInput() : input);
        _bullets.Update();

        if (player.Health <= 0) _localPlayer.Spawn();

        if (++_tick % TICKS_PER_SEND == 0) _client.Send(player);
    }
}
