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
    private const float CROUCH_SPEED = 0.017f;

    // Change of the speed at each step. From a sprint, the player needs 0.2 s to stop, and slides for a third of a cell
    private const float ACCELERATION = 0.006f;
    private const float FRICTION = 0.0042f;

    // In the air there is no friction, and the limit is only the speed in the wanted direction, as in Quake:
    // turning while walking to the same side makes the player faster at each jump. Below the sprint, so the keys alone give almost nothing
    private const float AIR_ACCELERATION = 0.0006f;
    private const float AIR_WANTED_SPEED = 0.04f;
    private const float MAX_AIR_SPEED = 2 * SPRINT_SPEED; // less than the radius of the body, see MoveHorizontally

    private const float MAX_PITCH = 1.55f; // almost vertical

    private const float BODY_RADIUS = 0.15f; // against the walls

    // Height of the eyes above the feet
    private const float STAND_EYES = 0.4f;
    private const float CROUCH_EYES = 0.27f;
    private const float CROUCH_TIME = 0.15f; // seconds to go from one to the other

    // Jump: about 0.28 high, for 0.7 s. The ceiling is at 1
    private const float JUMP_SPEED = 1.6f;
    private const float GRAVITY = 4.6f;

    // A jump asked in the air only counts just before the ground. Asked too early, it delays the next one:
    // pressing the key all the time does not work
    private const int EARLY_JUMP_STEPS = 3;
    private const int MISSED_JUMP_STEPS = 6;

    // Hitbox against bullets. Its height follows the eyes, so it is smaller when crouching
    private const float HALF_WIDTH = 0.496f;
    private const float HALF_DEPTH = 0.196f;
    private const float HEAD_ABOVE_EYES = 0.18f;

    private static readonly Vector3[] _spawnPoints =
    {
        new(17, 0.4f, -7), new(-8, 0.4f, -7), new(-15, 0.4f, -7), new(-15, 0.4f, 15),
        new(-15, 0.4f, 25), new(0, 0.4f, 24), new(2, 0.4f, 25), new(17, 0.4f, 25)
    };

    private readonly IMapService _map;
    private readonly Timer _punchTimer = new(1f);
    private float _yaw, _pitch;
    private float _verticalSpeed;
    private int _askedJump, _jumpDelay; // in steps
    private Vector3 _velocity; // along the ground, for one step
    private float _eyes = STAND_EYES;

    /// <summary>Creates the player at a starting point</summary>
    public LocalPlayerService(IMapService map, INicknameService nickname, ISettingsService settings)
    {
        _map = map;
        Player = new LocalPlayer(nickname.Nickname, settings.Current.Skin);
        Spawn(Array.Empty<Vector3>());
    }

    /// <inheritdoc />
    public LocalPlayer Player { get; }

    /// <inheritdoc />
    public void Spawn(IEnumerable<Vector3> others)
    {
        Player.Health = LocalPlayer.MAX_HEALTH;
        Player.LastAttackerId = null;
        Player.Position = Player.PreviousPosition = ChooseSpawnPoint(others.ToArray());
        Player.Feet = _verticalSpeed = 0;
        _velocity = Vector3.Zero;
        _askedJump = _jumpDelay = 0;
        _eyes = STAND_EYES;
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
        Player.IsCrouching = input.Crouch;
        // The step that lands is still in the air: jumping again right after it loses no speed
        bool wasOnGround = Player.IsOnGround;
        MoveVertically(input.Jump);
        MoveHorizontally(input, wasOnGround && Player.IsOnGround);
    }

    private void MoveVertically(bool jump)
    {
        ReadJump(jump);
        Player.Feet = MathF.Max(Player.Feet + _verticalSpeed * GameplayService.STEP, 0);
        _verticalSpeed = Player.IsOnGround ? 0 : _verticalSpeed - GRAVITY * GameplayService.STEP;

        const float STEP_SIZE = (STAND_EYES - CROUCH_EYES) / CROUCH_TIME * GameplayService.STEP;
        _eyes = Player.IsCrouching ? MathF.Max(_eyes - STEP_SIZE, CROUCH_EYES) : MathF.Min(_eyes + STEP_SIZE, STAND_EYES);
        Player.Position = Player.Position with { Y = Player.Feet + _eyes };
    }

    private void ReadJump(bool jump)
    {
        if (Player.IsOnGround)
        {
            if (jump) _askedJump = EARLY_JUMP_STEPS;
            if (_jumpDelay > 0) _jumpDelay--;
            else if (_askedJump > 0)
            {
                _verticalSpeed = JUMP_SPEED;
                _askedJump = 0;
            }
        }
        else if (_askedJump > 0)
        {
            if (--_askedJump == 0) _jumpDelay = MISSED_JUMP_STEPS;
        }
        else if (jump && _jumpDelay == 0) _askedJump = EARLY_JUMP_STEPS;
    }

    private void MoveHorizontally(in PlayerInput input, bool hasFriction)
    {
        // A crouched player keeps the speed of the jump until the ground
        bool slow = Player.IsCrouching && Player.IsOnGround;
        float walkSpeed = slow ? CROUCH_SPEED : WALK_SPEED;
        float speed = input.Sprint && !slow ? SPRINT_SPEED : walkSpeed;
        float forwardSpeed = (input.Forward ? speed : 0) - (input.Backward ? walkSpeed : 0);
        float sideSpeed = (input.Right ? walkSpeed : 0) - (input.Left ? walkSpeed : 0);

        Vector3 forward = Vector3.Normalize(new Vector3(Player.Direction.X, 0, Player.Direction.Z));
        Vector3 right = new(-forward.Z, 0, forward.X);
        Vector3 wanted = forward * forwardSpeed + right * sideSpeed;

        if (!hasFriction) _velocity = AccelerateInAir(_velocity, wanted);
        else _velocity = Approach(_velocity, wanted, wanted.LengthSquared() < _velocity.LengthSquared() ? FRICTION : ACCELERATION);
        if (_velocity == Vector3.Zero) return;

        // A step is shorter than the radius, so the body cannot go through a wall
        Vector3 start = Player.Position;
        Player.Position = _map.PushOutOfWalls(start + _velocity, BODY_RADIUS);
        _velocity = Player.Position - start; // a wall stops the speed towards it
    }

    private static Vector3 AccelerateInAir(Vector3 velocity, Vector3 wanted)
    {
        float length = wanted.Length();
        if (length == 0) return velocity;

        Vector3 direction = wanted / length;
        float missing = MathF.Min(length, AIR_WANTED_SPEED) - Vector3.Dot(velocity, direction);
        if (missing > 0) velocity += direction * MathF.Min(missing, AIR_ACCELERATION);

        float speed = velocity.Length();
        return speed > MAX_AIR_SPEED ? velocity * (MAX_AIR_SPEED / speed) : velocity;
    }

    private static Vector3 Approach(Vector3 value, Vector3 target, float step)
    {
        Vector3 difference = target - value;
        float distance = difference.Length();
        return distance <= step ? target : value + difference / distance * step;
    }

    /// <inheritdoc />
    public void Animate(in PlayerInput input)
    {
        _punchTimer.Update(GameplayService.STEP);
        if (input.Emote != null) _punchTimer.Reset(); // an emote right after a shot must be seen

        AnimationState animation;
        bool crouching = Player.IsCrouching && Player.IsOnGround;
        bool walking = input.Forward || input.Backward || input.Left || input.Right;
        if (input.Fire && !_punchTimer.IsRunning && !walking) _punchTimer.Start();

        if (_punchTimer.IsRunning) animation = crouching ? AnimationState.CrouchShoot : AnimationState.Punch;
        else if (!Player.IsOnGround) animation = AnimationState.Jump;
        else if (walking) animation = crouching ? AnimationState.CrouchWalk : AnimationState.Walk;
        else if (crouching) animation = AnimationState.CrouchIdle;
        else animation = input.Emote ?? AnimationState.Idle;

        // Standing up while shooting must not start the recoil again
        bool same = animation == Player.Animation || (IsShooting(animation) && IsShooting(Player.Animation));
        Player.AnimationFrame = same ? Player.AnimationFrame + 1 : 0;
        Player.Animation = animation;
    }

    /// <inheritdoc />
    public bool IsHit(Vector3 point, float margin)
    {
        Vector3 offset = Vector3.Abs(point - Player.Position);
        return offset.X <= HALF_WIDTH + margin && offset.Z <= HALF_DEPTH + margin &&
               point.Y >= Player.Feet - margin && point.Y <= Player.Position.Y + HEAD_ABOVE_EYES + margin;
    }

    /// <summary>The point whose closest player is the farthest away, or a random one if the player is alone</summary>
    private static Vector3 ChooseSpawnPoint(Vector3[] others)
    {
        if (others.Length == 0) return _spawnPoints[Random.Shared.Next(_spawnPoints.Length)];
        return _spawnPoints.MaxBy(point => others.Min(other => Vector3.DistanceSquared(point, other)));
    }

    private static bool IsShooting(AnimationState animation)
    {
        return animation is AnimationState.Punch or AnimationState.CrouchShoot;
    }
}
