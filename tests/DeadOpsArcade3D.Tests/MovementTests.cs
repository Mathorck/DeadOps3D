namespace DeadOpsArcade3D.Tests;

using System.Numerics;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Services.Gameplay;
using DeadOpsArcade3D.Services.Settings;

/// <summary>The player slides along the walls and never gets stuck in them</summary>
public class MovementTests
{
    private const float RADIUS = 0.15f, TOLERANCE = 0.001f; // in cells

    private static readonly string[] _cells =
    {
        "############",
        "#    #     #",
        "# ##   # # #",
        "# #  #     #",
        "#   ## ### #",
        "# #    #   #",
        "#   #    # #",
        "############"
    };

    private readonly MapService _map = new();
    private readonly LocalPlayerService _service;

    /// <summary>Loads a small map with pillars, corners and dead ends</summary>
    public MovementTests()
    {
        bool[,] walls = new bool[_cells[0].Length, _cells.Length];
        for (int x = 0; x < _cells[0].Length; x++)
        for (int y = 0; y < _cells.Length; y++)
            walls[x, y] = _cells[y][x] == '#';
        _map.Load(walls);
        _service = new LocalPlayerService(_map, new NicknameService(), new SettingsService());
    }

    private Vector3 Position => _service.Player.Position;

    /// <summary>Walks at random for a long time: the body stays out of the walls, so there is always a way out</summary>
    [Fact]
    public void The_player_never_enters_a_wall()
    {
        Random random = new(1);
        Place(1, 1);
        LookTowards(1, 1);
        PlayerInput input = default;
        for (int step = 0; step < 200_000; step++)
        {
            if (step % 20 == 0)
                input = new PlayerInput
                {
                    Forward = random.Next(3) > 0, Backward = random.Next(4) == 0, Left = random.Next(3) == 0, Right = random.Next(3) == 0,
                    Sprint = random.Next(2) == 0, Jump = random.Next(4) == 0, JumpHeld = random.Next(2) == 0
                };
            _service.Look(random.NextSingle() * 12 - 6, 0);
            _service.Move(input);
            Assert.True(DistanceToWall() >= RADIUS - TOLERANCE, $"Step {step}: {DistanceToWall()} from a wall, at {Position}");
        }
    }

    /// <summary>The joints between the cells of a straight wall do not stop the player</summary>
    [Fact]
    public void The_player_slides_along_a_wall()
    {
        Place(1, 6);
        LookTowards(1, 1); // against the wall at the bottom of the map
        float start = Position.X;
        for (int step = 0; step < 60; step++) _service.Move(new PlayerInput { Forward = true, Sprint = true });
        Assert.InRange(Position.X - start, 1.8f, 2.15f); // 60 steps of 0.05 at 45 degrees, less the start
    }

    /// <summary>The corner of a wall pushes the player to the side instead of stopping him</summary>
    [Fact]
    public void The_player_goes_round_a_corner()
    {
        Place(5, 5, -0.4f, 0.2f); // a tenth of a cell beside the pillar at (4, 6): the body does not fit without moving
        LookTowards(0, 1);
        float start = Position.Z;
        for (int step = 0; step < 60; step++) _service.Move(new PlayerInput { Forward = true });
        Assert.True(Position.Z - start > 1, $"Stopped after {Position.Z - start}");
    }

    /// <summary>The player slides a little when the keys are released, and the slide has an end</summary>
    [Fact]
    public void The_player_does_not_stop_at_once()
    {
        Place(8, 1);
        LookTowards(1, 0);
        for (int step = 0; step < 20; step++) _service.Move(new PlayerInput { Forward = true, Sprint = true });
        float released = Position.X;
        for (int step = 0; step < 15; step++) _service.Move(default);
        float stopped = Position.X;
        Assert.InRange(stopped - released, 0.2f, 0.35f);

        for (int step = 0; step < 60; step++) _service.Move(default);
        Assert.Equal(stopped, Position.X);
    }

    /// <summary>Holding the jump key and turning to the side of the walk makes the player faster than a sprint, up to a limit</summary>
    [Fact]
    public void Bunny_hopping_gives_speed()
    {
        _map.Load(new bool[100, 100]);
        Place(50, 50);
        LookTowards(1, 0);
        float speed = 0, previousSpeed = 0;
        for (int step = 0; step < 600; step++)
        {
            bool toTheRight = step / 42 % 2 == 0; // the other side at each jump
            _service.Look(toTheRight ? 2 : -2, 0);
            Vector3 start = Position;
            _service.Move(new PlayerInput { Forward = true, Sprint = true, JumpHeld = step > 20, Left = !toTheRight, Right = toTheRight });
            Vector3 movement = Position - start;
            previousSpeed = speed;
            speed = new Vector2(movement.X, movement.Z).Length();
            Assert.True(speed < 0.101f, $"Step {step}: {speed}");
            if (step > 100) Assert.True(speed > previousSpeed - 0.002f, $"Step {step}: from {previousSpeed} to {speed}"); // nothing lost on the ground
        }
        Assert.True(speed > 0.09f, $"Only {speed}");
    }

    /// <summary>Holding the jump key without turning gives no speed</summary>
    [Fact]
    public void Jumping_straight_on_gives_no_speed()
    {
        _map.Load(new bool[100, 100]);
        Place(10, 50);
        LookTowards(1, 0);
        for (int step = 0; step < 300; step++) _service.Move(new PlayerInput { Forward = true, Sprint = true, JumpHeld = true });
        float start = Position.X;
        for (int step = 0; step < 100; step++) _service.Move(new PlayerInput { Forward = true, Sprint = true, JumpHeld = true });
        Assert.InRange(Position.X - start, 4.9f, 5.1f);
    }

    /// <summary>A jump goes on when the keys are released, at the same speed</summary>
    [Fact]
    public void A_jump_keeps_its_momentum()
    {
        Place(1, 1);
        LookTowards(1, 0);
        for (int step = 0; step < 12; step++) _service.Move(new PlayerInput { Forward = true, Sprint = true });
        float start = Position.X;
        _service.Move(new PlayerInput { Forward = true, Sprint = true, Jump = true });
        for (int step = 0; step < 20; step++) _service.Move(default);
        Assert.InRange(Position.X - start, 1.04f, 1.06f);
    }

    private void Place(int x, int y, float offsetX = 0, float offsetZ = 0)
    {
        _service.Player.Position = MapService.Origin + new Vector3(x + offsetX, 0.4f, y + offsetZ);
    }

    private void LookTowards(float x, float z)
    {
        Vector3 direction = _service.Player.Direction;
        _service.Look((MathF.Atan2(direction.X, direction.Z) - MathF.Atan2(x, z)) * 180 / MathF.PI, 0);
    }

    private float DistanceToWall()
    {
        float x = Position.X - MapService.Origin.X, z = Position.Z - MapService.Origin.Z, closest = float.MaxValue;
        for (int cx = 0; cx < _map.Width; cx++)
        for (int cy = 0; cy < _map.Depth; cy++)
        {
            if (!_map.IsWall(cx, cy)) continue;
            float dx = MathF.Max(MathF.Abs(x - cx) - 0.5f, 0), dz = MathF.Max(MathF.Abs(z - cy) - 0.5f, 0);
            closest = MathF.Min(closest, MathF.Sqrt(dx * dx + dz * dz));
        }
        return closest;
    }
}
