namespace DeadOpsArcade3D.Services.Audio;

using System.Numerics;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using static Raylib_cs.Raylib;

/// <inheritdoc />
public class SoundService : ISoundService
{
    private readonly IBulletService _bullets;
    private readonly LocalPlayer _player;
    private Sound _shot;

    /// <summary>Creates the sounds, heard from the position of the local player</summary>
    public SoundService(IBulletService bullets, ILocalPlayerService localPlayer)
    {
        _bullets = bullets;
        _player = localPlayer.Player;
    }

    /// <inheritdoc />
    public void Load()
    {
        _shot = LoadSound("./ressources/sound/bullet.wav");
        _bullets.ShotHeard += PlayShot;
    }

    /// <inheritdoc />
    public void Unload()
    {
        _bullets.ShotHeard -= PlayShot;
        UnloadSound(_shot);
    }

    private void PlayShot(Vector3 position)
    {
        SetSoundPitch(_shot, 0.8f + Random.Shared.NextSingle() * 0.4f);
        SetSoundVolume(_shot, Math.Clamp(1f / (Vector3.Distance(_player.Position, position) + 1f), 0.1f, 1f));
        PlaySound(_shot);
    }
}
