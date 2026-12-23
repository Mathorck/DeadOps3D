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
    private readonly IEmoteService _emotes;
    private int _tick;
    private bool _knowsOthers;

    /// <summary>Groups the rules of the game</summary>
    public GameplayService(IClientService client, ILocalPlayerService localPlayer, IRemotePlayerService remotePlayers,
        IWeaponService weapon, IBulletService bullets, IEmoteService emotes)
    {
        _client = client;
        _localPlayer = localPlayer;
        _remotePlayers = remotePlayers;
        _weapon = weapon;
        _bullets = bullets;
        _emotes = emotes;
    }

    /// <inheritdoc />
    public void Update(in PlayerInput input, bool paused)
    {
        LocalPlayer player = _localPlayer.Player;
        player.PreviousPosition = player.Position;

        while (_client.TryReceive(out DtoPlayerState[]? states))
        {
            _remotePlayers.Apply(states);
            if (!_knowsOthers) Spawn(); // the first starting point was chosen without knowing where the others are
            _knowsOthers = true;
        }
        _remotePlayers.Update();

        // The menu stops the player, but a jump goes on until the ground
        PlayerInput move = paused ? new PlayerInput() : input;
        if (StopsEmote(move)) _emotes.Stop();
        _emotes.Update();
        move.Emote = _emotes.Current;
        _localPlayer.Move(move);
        if (!paused) _weapon.Update(input);
        _localPlayer.Animate(move);
        _bullets.Update();

        if (player.Health <= 0) Spawn();

        if (++_tick % TICKS_PER_SEND == 0) _client.Send(player);
    }

    private static bool StopsEmote(in PlayerInput input)
    {
        return input.Forward || input.Backward || input.Left || input.Right || input.Jump || input.Crouch || input.Fire || input.Reload;
    }

    private void Spawn()
    {
        _emotes.Stop();
        _localPlayer.Spawn(_remotePlayers.Players.Values.Select(player => player.ServerPosition));
    }
}
