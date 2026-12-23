namespace DeadOpsArcade3D.Tests.Tools;

using System.Numerics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Services.Network;

/// <summary>A player with the real connection of the game, but without a window: a thread does what the game does 30 times per second</summary>
public sealed class TestPlayer : IDisposable
{
    private const string HOST = "127.0.0.1";
    private const int SEND_INTERVAL_MS = 33;

    // The numbers are rounded on the network
    private const float TOLERANCE = 0.05f;

    // A longer step is a new start somewhere else
    private const float LONGEST_STEP = 1f;

    private readonly ClientType _type;
    private readonly IClientService _client; // also the lock of everything below
    private readonly LocalPlayer _player;
    private readonly Dictionary<int, DtoPlayerJoined> _others = new();
    private readonly Dictionary<int, DtoPlayerState> _states = new();
    private readonly Dictionary<int, float> _walked = new();
    private readonly HashSet<int> _left = new();
    private readonly List<DtoShot> _shots = new();
    private readonly List<DtoKill> _kills = new();
    private NetworkRelay? _firewall;
    private int? _id;
    private bool _isStarted;
    private volatile bool _isStopped;

    /// <summary>Creates a player who is not connected</summary>
    public TestPlayer(ClientType type, string name, PlayerSkin skin)
    {
        _type = type;
        _client = type == ClientType.Web ? new WebClientService() : new ClientService();
        _player = new LocalPlayer(name, skin) { Direction = Vector3.UnitZ };
    }

    /// <summary>Name shown to the others</summary>
    public string Name => _player.Name;

    /// <summary>Character shown to the others</summary>
    public PlayerSkin Skin => _player.Skin;

    /// <summary>Number given by the server. Only once the player is in the game</summary>
    public int Id
    {
        get
        {
            lock (_client) return _id!.Value;
        }
    }

    /// <summary>False once the connection is lost</summary>
    public bool IsConnected => _client.IsConnected;

    /// <summary>Shots of the others, in the order of arrival</summary>
    public DtoShot[] Shots
    {
        get
        {
            lock (_client) return _shots.ToArray();
        }
    }

    /// <summary>Kills announced by the server, in the order of arrival</summary>
    public DtoKill[] Kills
    {
        get
        {
            lock (_client) return _kills.ToArray();
        }
    }

    /// <summary>Connects, enters the game, and waits for the answer of the server. Can be called again after Leave</summary>
    public async Task Join(int port)
    {
        if (_type == ClientType.PcTcp)
        {
            _firewall?.Dispose();
            _firewall = new NetworkRelay(port, false);
            port = _firewall.Port;
        }
        lock (_client) _id = null;
        // The tests have their own way to run what follows an await, the game does not
        Assert.True(await Task.Run(() => _client.Connect(HOST, port)), $"{Name} ({_type}) cannot connect");
        lock (_client) _client.Join(_player);
        if (!_isStarted) new Thread(Play) { IsBackground = true }.Start();
        _isStarted = true;
        await Wait.Until(() => IsInGame, $"{Name} ({_type}) is in the game");
    }

    /// <summary>Changes what the others see. The last position is sent again and again, like in the game</summary>
    /// <param name="position">Position of the eyes</param>
    /// <param name="direction">Look direction, of any length</param>
    /// <param name="animation">Animation in progress</param>
    /// <param name="feet">Height of the feet above the ground</param>
    public void Move(Vector3 position, Vector3 direction, AnimationState animation, float feet = 0)
    {
        lock (_client)
        {
            _player.Position = position;
            _player.Direction = Vector3.Normalize(direction);
            _player.Animation = animation;
            _player.Feet = feet;
        }
    }

    /// <summary>Fires a bullet</summary>
    public void Fire(Vector3 eye, Vector3 direction)
    {
        lock (_client) _client.Fire(eye, direction);
    }

    /// <summary>Is killed by this player</summary>
    public void Die(TestPlayer killer)
    {
        lock (_client) _client.ReportDeath(killer.Id);
    }

    /// <summary>Leaves the game</summary>
    public void Leave()
    {
        lock (_client) _client.Disconnect();
    }

    /// <summary>What the server has said about another player when it entered the game, null if nothing</summary>
    public DtoPlayerJoined? Find(int id)
    {
        lock (_client) return _others.GetValueOrDefault(id);
    }

    /// <summary>Same as Find, for a player who is not one of the tests</summary>
    public DtoPlayerJoined? Find(string name)
    {
        lock (_client) return _others.Values.LastOrDefault(other => other.Nickname == name);
    }

    /// <summary>True if the server has said that this player has left</summary>
    public bool HasSeenLeave(int id)
    {
        lock (_client) return _left.Contains(id);
    }

    /// <summary>Distance covered by another player with the animation of a walk or of a run</summary>
    public float GetWalkedDistance(int id)
    {
        lock (_client) return _walked.GetValueOrDefault(id);
    }

    /// <summary>True if the other player is seen where it is now, with the right direction and the right animation</summary>
    public bool Sees(TestPlayer other)
    {
        LocalPlayer real = other._player; // only changed by the test, which is waiting for this answer
        lock (_client)
        {
            return _states.TryGetValue(other.Id, out DtoPlayerState seen) && Vector3.Distance(seen.Position, real.Position) < TOLERANCE &&
                   Vector3.Distance(seen.Direction, real.Direction) < TOLERANCE && seen.Animation == real.Animation && MathF.Abs(seen.Feet - real.Feet) < TOLERANCE;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _isStopped = true;
        Leave();
        _firewall?.Dispose();
    }

    private bool IsInGame
    {
        get
        {
            lock (_client) return _id != null;
        }
    }

    private void Play()
    {
        while (!_isStopped)
        {
            lock (_client)
            {
                while (_client.TryReceive(out IServerMessage? message)) Apply(message);
                if (_id != null) _client.Send(_player);
            }
            Thread.Sleep(SEND_INTERVAL_MS);
        }
    }

    private void Apply(IServerMessage message)
    {
        switch (message)
        {
            case DtoWelcome welcome:
                _id = welcome.Id;
                break;
            case DtoPlayerJoined joined:
                _others[joined.Id] = joined;
                break;
            case DtoPlayerLeft left:
                _left.Add(left.Id);
                break;
            case DtoShot shot:
                _shots.Add(shot);
                break;
            case DtoKill kill:
                _kills.Add(kill);
                break;
            case DtoSnapshot snapshot:
                foreach (DtoPlayerState state in snapshot.States) Apply(state);
                break;
        }
    }

    private void Apply(DtoPlayerState state)
    {
        if (state.Animation is AnimationState.Walk or AnimationState.Run && _states.TryGetValue(state.Id, out DtoPlayerState previous))
        {
            float step = Vector3.Distance(previous.Position, state.Position);
            if (step < LONGEST_STEP) _walked[state.Id] = _walked.GetValueOrDefault(state.Id) + step;
        }
        _states[state.Id] = state;
    }
}
