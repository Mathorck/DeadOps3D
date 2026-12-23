using System.Numerics;

namespace DeadOpsArcade3D.Game.GameElement;

/// <summary>
///     A bullet (logic). It is drawn by GameRenderer
/// </summary>
public class Bullet
{
    public static readonly List<Bullet> BulletsList = new();

    private const float SPEED = 25f;
    private const float HALF_SIZE = 0.05f;

    // A bullet moves 40 cm per step: split it up so it cannot pass through a player without hitting
    private const int SUBSTEPS = 5;

    public readonly Vector3 Direction;
    public readonly Player? Sender;
    public Vector3 Position;
    public Vector3 PreviousPosition;

    private Bullet(Vector3 position, Vector3 direction, Player? sender)
    {
        Position = PreviousPosition = position;
        Direction = direction;
        Sender = sender;
    }

    /// <param name="sender">Player who fired, null for the local player</param>
    public static void Fire(Vector3 eye, Vector3 direction, Player? sender)
    {
        BulletsList.Add(new Bullet(eye - new Vector3(0, 0.05f, 0), direction, sender));
        GameLogic.RaiseShotHeard(eye);
    }

    public static void UpdateAll()
    {
        for (int i = BulletsList.Count - 1; i >= 0; i--)
        {
            if (!BulletsList[i].Update()) continue;
            // Order does not matter: swapping with the last one avoids shifting the whole list
            BulletsList[i] = BulletsList[^1];
            BulletsList.RemoveAt(BulletsList.Count - 1);
        }
    }

    /// <returns>True if the bullet must be removed</returns>
    private bool Update()
    {
        PreviousPosition = Position;
        for (int i = 0; i < SUBSTEPS; i++)
        {
            Position += Direction * (SPEED * GameLogic.STEP / SUBSTEPS);

            if (Position.Y is < 0 or > 1 || Map.HitsWall(Position.X, Position.Z, HALF_SIZE, HALF_SIZE))
                return true;

            // Only other players' bullets hurt the local player
            if (Sender != null && Player.IsHit(Position, HALF_SIZE))
            {
                Player.Health -= Weapon.DAMAGE;
                return true;
            }
        }
        return false;
    }
}
