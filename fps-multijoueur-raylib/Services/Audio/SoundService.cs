namespace DeadOpsArcade3D.Services.Audio;

using System.Numerics;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;

/// <inheritdoc />
public class SoundService : ISoundService
{
    private const float HEARING_DISTANCE = 9; // of the steps and the jumps of the others, in cells
    private const float MIN_SHOT_VOLUME = 0.1f; // a shot is heard in the whole map
    private const float MAX_PAN = 0.7f; // both ears always hear something
    private const float OWN_VOLUME = 0.45f; // our own steps must not hide those of the others

    private readonly IBulletService _bullets;
    private readonly IWeaponService _weapon;
    private readonly IRemotePlayerService _others;
    private readonly LocalPlayer _player;

    private readonly SoundVoices _shot = new("bullet.wav", 8, 1, 0.2f);
    private readonly SoundVoices _step = new("step.wav", 8, 0.7f, 0.15f), _jump = new("jump.wav", 4, 0.6f, 0.1f), _land = new("land.wav", 4, 0.8f, 0.1f);
    private readonly SoundVoices _reload = new("reload.wav", 1, 0.6f, 0), _hurt = new("hurt.wav", 3, 0.8f, 0.1f);
    private readonly SoundVoices _death = new("death.wav", 1, 0.8f, 0), _kill = new("kill.wav", 2, 0.6f, 0);
    private readonly SoundVoices[] _all;

    private readonly BodySoundTracker _body = new();
    private readonly Dictionary<int, BodySoundTracker> _otherBodies = new();
    private float _health;
    private int _kills, _deaths;

    /// <summary>Creates the sounds, heard from the position of the local player</summary>
    public SoundService(IBulletService bullets, IWeaponService weapon, ILocalPlayerService localPlayer, IRemotePlayerService others)
    {
        _bullets = bullets;
        _weapon = weapon;
        _others = others;
        _player = localPlayer.Player;
        _health = _player.Health;
        _all = new[] { _shot, _step, _jump, _land, _reload, _hurt, _death, _kill };
    }

    /// <inheritdoc />
    public void Load()
    {
        foreach (SoundVoices sound in _all) sound.Load();
        _bullets.ShotHeard += PlayShot;
        _weapon.ReloadStarted += PlayReload;
    }

    /// <inheritdoc />
    public void Unload()
    {
        _bullets.ShotHeard -= PlayShot;
        _weapon.ReloadStarted -= PlayReload;
        foreach (SoundVoices sound in _all) sound.Unload();
    }

    /// <inheritdoc />
    public void Update()
    {
        if (_player.Deaths > _deaths) _death.Play();
        else if (_player.Health < _health) _hurt.Play();
        if (_player.Kills > _kills) _kill.Play();
        _deaths = _player.Deaths;
        _kills = _player.Kills;
        _health = _player.Health;

        Find(_body.Update(_player.Position, _player.Feet, _player.IsCrouching))?.Play(OWN_VOLUME);

        foreach (int id in _otherBodies.Keys)
            if (!_others.Players.ContainsKey(id)) _otherBodies.Remove(id);
        foreach ((int id, Player other) in _others.Players)
        {
            if (!_otherBodies.TryGetValue(id, out BodySoundTracker? body)) _otherBodies[id] = body = new BodySoundTracker();
            bool isCrouching = other.Animation is AnimationState.CrouchIdle or AnimationState.CrouchWalk or AnimationState.CrouchShoot;
            SoundVoices? sound = Find(body.Update(other.Position, other.Feet, isCrouching));

            float closeness = 1 - Vector3.Distance(_player.Position, other.Position) / HEARING_DISTANCE;
            if (closeness > 0) sound?.Play(closeness * closeness, GetPan(other.Position));
        }
    }

    private void PlayShot(Vector3 position)
    {
        _shot.Play(Math.Clamp(1f / (Vector3.Distance(_player.Position, position) + 1f), MIN_SHOT_VOLUME, 1f), GetPan(position));
    }

    private void PlayReload()
    {
        _reload.Play();
    }

    private SoundVoices? Find(BodySound sound)
    {
        return sound switch
        {
            BodySound.Step => _step,
            BodySound.Jump => _jump,
            BodySound.Land => _land,
            _ => null
        };
    }

    /// <summary>Side the sound comes from: -1 is on the left of the player, 1 on the right</summary>
    private float GetPan(Vector3 source)
    {
        Vector2 offset = new(source.X - _player.Position.X, source.Z - _player.Position.Z);
        Vector2 right = new(-_player.Direction.Z, _player.Direction.X);
        float length = offset.Length() * right.Length();
        return length < 0.01f ? 0 : MAX_PAN * Vector2.Dot(offset, right) / length;
    }
}
