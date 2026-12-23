namespace DeadOpsArcade3D.Services.Gameplay;

using DeadOpsArcade3D.Interfaces;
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
    private readonly IKillFeedService _killFeed;
    private int _tick;
    private bool _hasJoined;
    private bool _knowsOthers;
    private int? _id; // our number, null until the server has answered

    /// <summary>Groups the rules of the game</summary>
    public GameplayService(IClientService client, ILocalPlayerService localPlayer, IRemotePlayerService remotePlayers,
        IWeaponService weapon, IBulletService bullets, IEmoteService emotes, IKillFeedService killFeed)
    {
        _client = client;
        _localPlayer = localPlayer;
        _remotePlayers = remotePlayers;
        _weapon = weapon;
        _bullets = bullets;
        _emotes = emotes;
        _killFeed = killFeed;
    }

    /// <inheritdoc />
    public void Update(in PlayerInput input, bool paused)
    {
        LocalPlayer player = _localPlayer.Player;
        player.PreviousPosition = player.Position;

        if (!_hasJoined) _client.Join(player);
        _hasJoined = true;
        while (_client.TryReceive(out IServerMessage? message)) Apply(message);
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
        _killFeed.Update();

        if (player.Health <= 0)
        {
            if (player.LastAttackerId is { } killerId) _client.ReportDeath(killerId);
            Spawn();
        }

        if (++_tick % TICKS_PER_SEND == 0) _client.Send(player);
    }

    private static bool StopsEmote(in PlayerInput input)
    {
        return input.Forward || input.Backward || input.Left || input.Right || input.Jump || input.Crouch || input.Fire || input.Reload;
    }

    private void Apply(IServerMessage message)
    {
        switch (message)
        {
            case DtoWelcome welcome:
                _id = welcome.Id;
                break;
            case DtoPlayerJoined joined:
                _remotePlayers.Add(joined);
                break;
            case DtoPlayerLeft left:
                _remotePlayers.Remove(left.Id);
                break;
            case DtoShot shot:
                if (_remotePlayers.Find(shot.PlayerId) is { } sender) _bullets.Fire(shot.Position, shot.Direction, sender);
                break;
            case DtoKill kill:
                Apply(kill);
                break;
            case DtoSnapshot snapshot:
                _remotePlayers.Apply(snapshot.States);
                if (_knowsOthers || _id == null) break;
                Spawn(); // the first starting point was chosen without knowing where the others are
                _knowsOthers = true;
                break;
        }
    }

    /// <summary>The scores come from the server, so they are the same for everybody</summary>
    private void Apply(DtoKill kill)
    {
        LocalPlayer player = _localPlayer.Player;
        bool isLocalKiller = kill.KillerId == _id, isLocalVictim = kill.VictimId == _id;
        Player? killer = _remotePlayers.Find(kill.KillerId), victim = _remotePlayers.Find(kill.VictimId);

        if (isLocalKiller) player.Kills = kill.Kills;
        else if (killer != null) killer.Kills = kill.Kills;
        if (isLocalVictim) player.Deaths = kill.Deaths;
        else if (victim != null) victim.Deaths = kill.Deaths;

        string? killerName = isLocalKiller ? player.Name : killer?.Nickname, victimName = isLocalVictim ? player.Name : victim?.Nickname;
        if (killerName != null && victimName != null) _killFeed.Add(new KillMessage(killerName, victimName, isLocalKiller, isLocalVictim));
    }

    private void Spawn()
    {
        _emotes.Stop();
        _localPlayer.Spawn(_remotePlayers.Players.Values.Select(player => player.ServerPosition));
    }
}
