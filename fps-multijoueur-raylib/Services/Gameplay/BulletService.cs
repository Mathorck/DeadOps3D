namespace DeadOpsArcade3D.Services.Gameplay;

using System.Numerics;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;

/// <inheritdoc />
public class BulletService : IBulletService
{
    private const float DAMAGE = 15f;
    private const float SPEED = 25f;
    private const float HALF_SIZE = 0.05f;

    // A bullet moves 40 cm per step: split it up so it cannot pass through a player without hitting
    private const int SUBSTEPS = 5;

    private readonly IMapService _map;
    private readonly ILocalPlayerService _localPlayer;
    private readonly List<Bullet> _bullets = new();

    /// <summary>Creates an empty list of bullets</summary>
    public BulletService(IMapService map, ILocalPlayerService localPlayer)
    {
        _map = map;
        _localPlayer = localPlayer;
    }

    /// <inheritdoc />
    public event Action<Vector3>? ShotHeard;

    /// <inheritdoc />
    public IReadOnlyList<Bullet> Bullets => _bullets;

    /// <inheritdoc />
    public void Fire(Vector3 eye, Vector3 direction, Player? sender)
    {
        _bullets.Add(new Bullet(eye - new Vector3(0, 0.05f, 0), direction, sender));
        ShotHeard?.Invoke(eye);
    }

    /// <inheritdoc />
    public void Update()
    {
        for (int i = _bullets.Count - 1; i >= 0; i--)
        {
            if (!Advance(_bullets[i])) continue;
            // Order does not matter: swapping with the last one avoids shifting the whole list
            _bullets[i] = _bullets[^1];
            _bullets.RemoveAt(_bullets.Count - 1);
        }
    }

    /// <returns>True if the bullet must be removed</returns>
    private bool Advance(Bullet bullet)
    {
        bullet.PreviousPosition = bullet.Position;
        for (int i = 0; i < SUBSTEPS; i++)
        {
            Vector3 position = bullet.Position += bullet.Direction * (SPEED * GameplayService.STEP / SUBSTEPS);

            if (position.Y is < 0 or > 1 || _map.HitsWall(position.X, position.Z, HALF_SIZE, HALF_SIZE))
                return true;

            // Only other players' bullets hurt the local player
            if (bullet.Sender != null && _localPlayer.IsHit(position, HALF_SIZE))
            {
                LocalPlayer player = _localPlayer.Player;
                if (player.Health > 0) player.LastAttackerId = bullet.Sender.Id; // the next bullets do not kill twice
                player.Health -= DAMAGE;
                return true;
            }
        }
        return false;
    }
}
