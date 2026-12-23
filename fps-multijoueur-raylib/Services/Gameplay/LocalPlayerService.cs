namespace DeadOpsArcade3D.Services.Gameplay;

using System.Numerics;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;

/// <inheritdoc />
public class LocalPlayerService : ILocalPlayerService
{
    // Distance per step (60 steps per second)
    private const float WALK_SPEED = 0.03f;
    private const float SPRINT_SPEED = 0.05f;
    private const float MAX_PITCH = 1.55f; // almost vertical

    /// <summary>Hitbox against bullets (half size)</summary>
    private static readonly Vector3 _halfSize = new(0.496f, 0.681f, 0.196f);

    private static readonly Vector3[] _spawnPoints =
    {
        new(17, 0.4f, -7), new(-8, 0.4f, -7), new(-15, 0.4f, -7), new(-15, 0.4f, 15),
        new(-15, 0.4f, 25), new(0, 0.4f, 24), new(2, 0.4f, 25), new(17, 0.4f, 25)
    };

    private readonly IMapService _map;
    private readonly Timer _punchTimer = new(1f);
    private float _yaw, _pitch;

    /// <summary>Creates the player at a starting point</summary>
    public LocalPlayerService(IMapService map, INicknameService nickname, ISettingsService settings)
    {
        _map = map;
        Player = new LocalPlayer(nickname.Nickname, settings.Current.Skin);
        Spawn();
    }

    /// <inheritdoc />
    public LocalPlayer Player { get; }

    /// <inheritdoc />
    public void Spawn()
    {
        Player.Health = LocalPlayer.MAX_HEALTH;
        Player.Position = Player.PreviousPosition = _spawnPoints[Random.Shared.Next(_spawnPoints.Length)];
        // Looks towards the centre of the map
        Vector3 toward = Vector3.Normalize(new Vector3(0, 1, 0) - Player.Position);
        _yaw = MathF.Atan2(toward.X, toward.Z);
        _pitch = MathF.Asin(toward.Y);
        Look(0, 0);
    }

    /// <inheritdoc />
    public void Look(float right, float down)
    {
        _yaw -= right * MathF.PI / 180f;
        _pitch = Math.Clamp(_pitch - down * MathF.PI / 180f, -MAX_PITCH, MAX_PITCH);
        Player.Direction = new Vector3(MathF.Sin(_yaw) * MathF.Cos(_pitch), MathF.Sin(_pitch), MathF.Cos(_yaw) * MathF.Cos(_pitch));
    }

    /// <inheritdoc />
    public void Move(in PlayerInput input)
    {
        float speed = input.Sprint ? SPRINT_SPEED : WALK_SPEED;
        float forwardSpeed = (input.Forward ? speed : 0) - (input.Backward ? WALK_SPEED : 0);
        float sideSpeed = (input.Right ? WALK_SPEED : 0) - (input.Left ? WALK_SPEED : 0);
        if (forwardSpeed == 0 && sideSpeed == 0) return;

        Vector3 forward = Vector3.Normalize(new Vector3(Player.Direction.X, 0, Player.Direction.Z));
        Vector3 right = new(-forward.Z, 0, forward.X);
        Vector3 movement = forward * forwardSpeed + right * sideSpeed;

        // Each axis is tested separately, to slide along walls
        const float WIDE = 0.15f, NARROW = 0.05f;
        Vector3 position = Player.Position;
        if (!_map.HitsWall(position.X + movement.X, position.Z, WIDE, NARROW)) position.X += movement.X;
        if (!_map.HitsWall(position.X, position.Z + movement.Z, NARROW, WIDE)) position.Z += movement.Z;
        Player.Position = position;
    }

    /// <inheritdoc />
    public void Animate(in PlayerInput input)
    {
        _punchTimer.Update(GameplayService.STEP);

        AnimationState animation;
        if (_punchTimer.IsRunning) animation = AnimationState.Punch;
        else if (input.Forward || input.Backward || input.Left || input.Right) animation = AnimationState.Walk;
        else if (input.Jump) animation = AnimationState.Jump;
        else if (input.Fire)
        {
            _punchTimer.Start();
            animation = AnimationState.Punch;
        }
        else animation = input.Emote ?? AnimationState.Idle;

        Player.AnimationFrame = animation == Player.Animation ? Player.AnimationFrame + 1 : 0;
        Player.Animation = animation;
    }

    /// <inheritdoc />
    public bool IsHit(Vector3 point, float margin)
    {
        Vector3 offset = Vector3.Abs(point - Player.Position);
        return offset.X <= _halfSize.X + margin && offset.Y <= _halfSize.Y + margin && offset.Z <= _halfSize.Z + margin;
    }
}
