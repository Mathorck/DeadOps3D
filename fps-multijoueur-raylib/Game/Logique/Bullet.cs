using System.Numerics;

namespace DeadOpsArcade3D.Game.GameElement;

/// <summary>
///     Une balle (logique). L'affichage est dans GameRenderer
/// </summary>
public class Bullet
{
    public static readonly List<Bullet> BulletsList = new();

    private const float VITESSE = 25f;
    private const float DEMI_TAILLE = 0.05f;

    // Une balle avance de 40 cm par étape : on découpe pour ne pas traverser un joueur sans le toucher
    private const int SOUS_ETAPES = 5;

    public readonly Vector3 Direction;
    public readonly Player? Sender;
    public Vector3 Position;
    public Vector3 PositionPrecedente;

    private Bullet(Vector3 position, Vector3 direction, Player? sender)
    {
        Position = PositionPrecedente = position;
        Direction = direction;
        Sender = sender;
    }

    /// <param name="sender">Joueur qui a tiré, null si c'est le joueur local</param>
    public static void Tirer(Vector3 oeil, Vector3 direction, Player? sender)
    {
        BulletsList.Add(new Bullet(oeil - new Vector3(0, 0.05f, 0), direction, sender));
        GameLogic.SignalerBruitTir(oeil);
    }

    public static void UpdateAll()
    {
        for (int i = BulletsList.Count - 1; i >= 0; i--)
        {
            if (!BulletsList[i].Update()) continue;
            // L'ordre n'a pas d'importance : échanger avec la dernière évite de décaler toute la liste
            BulletsList[i] = BulletsList[^1];
            BulletsList.RemoveAt(BulletsList.Count - 1);
        }
    }

    /// <returns>True si la balle doit être supprimée</returns>
    private bool Update()
    {
        PositionPrecedente = Position;
        for (int i = 0; i < SOUS_ETAPES; i++)
        {
            Position += Direction * (VITESSE * GameLogic.PAS / SOUS_ETAPES);

            if (Position.Y is < 0 or > 1 || Map.ToucheMur(Position.X, Position.Z, DEMI_TAILLE, DEMI_TAILLE))
                return true;

            // Seules les balles des autres blessent le joueur local
            if (Sender != null && Player.Touche(Position, DEMI_TAILLE))
            {
                Player.Health -= Weapon.DEGATS;
                return true;
            }
        }
        return false;
    }
}
