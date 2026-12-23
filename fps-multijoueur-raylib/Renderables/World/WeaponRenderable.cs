namespace DeadOpsArcade3D.Renderables.World;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;
using static Raylib_cs.Raylib;

/// <summary>
///     Draws the first-person 3D weapon and plays its animations. It has its own camera
/// </summary>
public class WeaponRenderable : IRenderable
{
    private const float ANIM_FPS = 60f; // Raylib samples glTF animations 60 times per second

    // Scale 0.1: the weapon stays closer than the walls, so it does not go through them
    private static readonly Matrix4x4 _scale = Matrix4x4.CreateScale(0.1f);

    // Fixed camera at the origin: the model is already placed relative to the player's eye
    private static readonly Camera3D _camera = new(Vector3.Zero, -Vector3.UnitZ, Vector3.UnitY, 60f, CameraProjection.Perspective);

    private readonly IWeaponService _weapon;
    private readonly LocalPlayer _player;
    private readonly Psx _psx;
    private readonly Lighting _lighting;
    private AnimatedModel? _model;
    private WeaponAnimation _current;
    private float _time;
    private bool _firstFrame;

    /// <summary>Creates the weapon of the local player</summary>
    public WeaponRenderable(IWeaponService weapon, ILocalPlayerService localPlayer, Psx psx, Lighting lighting)
    {
        _weapon = weapon;
        _player = localPlayer.Player;
        _psx = psx;
        _lighting = lighting;
    }

    /// <inheritdoc />
    public void Load()
    {
        _model = new AnimatedModel("ressources/model3d/scattergun.glb", _psx.WeaponShader, _lighting.Texture);
        Play(WeaponAnimation.Draw);
        _weapon.Fired += OnFired;
        _weapon.ReloadStarted += OnReloadStarted;
    }

    /// <inheritdoc />
    public void Draw(in Frame frame)
    {
        // The first frame is always shown, otherwise a slowdown could skip the muzzle flash
        if (_firstFrame) _firstFrame = false;
        else _time += GetFrameTime();
        int animationFrame = (int)(_time * ANIM_FPS);

        WeaponAnimation resting = _player.IsWalking ? WeaponAnimation.Walk : WeaponAnimation.Idle;
        bool looping = _current is WeaponAnimation.Idle or WeaponAnimation.Walk;
        if (looping ? _current != resting : animationFrame >= _model!.Frames[(int)_current])
        {
            Play(resting);
            animationFrame = 0;
        }

        BeginMode3D(_camera);
        _model!.Draw((int)_current, animationFrame, _scale, _lighting.Tint(frame.Eye));
        EndMode3D();
    }

    /// <inheritdoc />
    public void Unload()
    {
        _weapon.Fired -= OnFired;
        _weapon.ReloadStarted -= OnReloadStarted;
        _model!.Unload();
    }

    private void OnFired()
    {
        Play(WeaponAnimation.Fire);
        _psx.Flash();
    }

    private void OnReloadStarted()
    {
        Play(WeaponAnimation.Reload);
    }

    private void Play(WeaponAnimation animation)
    {
        _current = animation;
        _time = 0;
        _firstFrame = true;
    }
}
