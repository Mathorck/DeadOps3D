using System.Numerics;
using DeadOpsArcade3D.Game.GameElement;
using DeadOpsArcade3D.Multiplayer;

namespace DeadOpsArcade3D.Game;

/// <summary>What the player asks for during one logic step</summary>
public struct PlayerInput
{
    public PlayerInput()
    {
    }

    public bool Forward, Backward, Left, Right, Sprint;

    // Presses: true for a single step
    public bool Jump = false, Fire = false, Reload = false;

    /// <summary>Number of the requested animation, -1 if none</summary>
    public int Emote = -1;
}

/// <summary>
///     All the game rules, without any drawing. Always advances in steps of 1/60 s,
///     so the game runs at the same speed on every PC
/// </summary>
public static class GameLogic
{
    public const float STEP = 1f / 60f;

    private const int TICKS_PER_SEND = 2; // 30 sends per second
    private const float MAX_PITCH = 1.55f; // almost vertical

    public static readonly Vector3[] ListSpawn =
    {
        new(17, 0.4f, -7), new(-8, 0.4f, -7), new(-15, 0.4f, -7), new(-15, 0.4f, 15),
        new(-15, 0.4f, 25), new(0, 0.4f, 24), new(2, 0.4f, 25), new(17, 0.4f, 25)
    };

    private static readonly Weapon weapon = new();
    private static readonly Random random = new();
    private static float yaw, pitch;
    private static int tick;

    public static Vector3 Position;
    public static Vector3 PreviousPosition;

    /// <summary>Look direction (length 1)</summary>
    public static Vector3 Direction { get; private set; }

    // The renderer subscribes to these events for sounds and animations
    public static event Action? Fired;
    public static event Action? ReloadStarted;
    public static event Action<Vector3>? ShotHeard;

    public static void Init()
    {
        Spawn();
    }

    /// <summary>Advances the game by one step</summary>
    public static void Update(in PlayerInput input, bool paused)
    {
        PreviousPosition = Position;

        while (Client.TryReceive(out PlayerState[]? states)) Player.Apply(states!);
        Player.UpdateAll();

        if (!paused)
        {
            Player.Movement(input);
            weapon.Update(input);
        }
        Player.Animation(paused ? new PlayerInput() : input);
        Bullet.UpdateAll();

        if (Player.Health <= 0)
        {
            Player.Health = 100;
            Spawn();
        }

        if (++tick % TICKS_PER_SEND == 0) Client.SendInfo();
    }

    /// <summary>Turns the head. Called every frame rather than every step, so the mouse stays precise</summary>
    public static void Look(float right, float down)
    {
        yaw -= right * MathF.PI / 180f;
        pitch = Math.Clamp(pitch - down * MathF.PI / 180f, -MAX_PITCH, MAX_PITCH);
        Direction = new Vector3(MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch), MathF.Cos(yaw) * MathF.Cos(pitch));
    }

    private static void Spawn()
    {
        Position = PreviousPosition = ListSpawn[random.Next(ListSpawn.Length)];
        // Looks towards the centre of the map
        Vector3 toward = Vector3.Normalize(new Vector3(0, 1, 0) - Position);
        yaw = MathF.Atan2(toward.X, toward.Z);
        pitch = MathF.Asin(toward.Y);
        Look(0, 0);
    }

    public static void RaiseFired() => Fired?.Invoke();
    public static void RaiseReloadStarted() => ReloadStarted?.Invoke();
    public static void RaiseShotHeard(Vector3 position) => ShotHeard?.Invoke(position);
}
