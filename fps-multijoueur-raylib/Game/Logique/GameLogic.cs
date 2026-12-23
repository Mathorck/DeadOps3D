using System.Numerics;
using DeadOpsArcade3D.Game.GameElement;
using DeadOpsArcade3D.Multiplayer;

namespace DeadOpsArcade3D.Game;

/// <summary>Ce que le joueur demande pendant une étape de logique</summary>
public struct Entrees
{
    public Entrees()
    {
    }

    public bool Avancer, Reculer, Gauche, Droite, Sprint;

    // Appuis : vrais pendant une seule étape
    public bool Sauter = false, Tirer = false, Recharger = false;

    /// <summary>Numéro de l'animation demandée, -1 si aucune</summary>
    public int Emote = -1;
}

/// <summary>
///     Toutes les règles du jeu, sans aucun dessin. Avance toujours par étapes de 1/60 s,
///     donc le jeu va à la même vitesse sur tous les PC
/// </summary>
public static class GameLogic
{
    public const float PAS = 1f / 60f;

    private const int ETAPES_PAR_ENVOI = 2; // 30 envois par seconde
    private const float ANGLE_MAX = 1.55f; // presque à la verticale

    public static readonly Vector3[] ListSpawn =
    {
        new(17, 0.4f, -7), new(-8, 0.4f, -7), new(-15, 0.4f, -7), new(-15, 0.4f, 15),
        new(-15, 0.4f, 25), new(0, 0.4f, 24), new(2, 0.4f, 25), new(17, 0.4f, 25)
    };

    private static readonly Weapon weapon = new();
    private static readonly Random random = new();
    private static float lacet, tangage;
    private static int etape;

    public static Vector3 Position;
    public static Vector3 PositionPrecedente;

    /// <summary>Direction du regard (longueur 1)</summary>
    public static Vector3 Direction { get; private set; }

    // Le rendu s'abonne à ces événements pour les sons et les animations
    public static event Action? Tir;
    public static event Action? Rechargement;
    public static event Action<Vector3>? BruitTir;

    public static void Init()
    {
        Apparaitre();
    }

    /// <summary>Avance le jeu d'une étape</summary>
    public static void Update(in Entrees entrees, bool enPause)
    {
        PositionPrecedente = Position;

        while (Client.Recevoir(out EtatJoueur[]? etats)) Player.Appliquer(etats!);
        Player.UpdateAll();

        if (!enPause)
        {
            Player.Movement(entrees);
            weapon.Update(entrees);
        }
        Player.Animation(enPause ? new Entrees() : entrees);
        Bullet.UpdateAll();

        if (Player.Health <= 0)
        {
            Player.Health = 100;
            Apparaitre();
        }

        if (++etape % ETAPES_PAR_ENVOI == 0) Client.SendInfo();
    }

    /// <summary>Tourne la tête. Appelé à chaque image et pas à chaque étape, pour que la souris soit précise</summary>
    public static void Regarder(float droite, float bas)
    {
        lacet -= droite * MathF.PI / 180f;
        tangage = Math.Clamp(tangage - bas * MathF.PI / 180f, -ANGLE_MAX, ANGLE_MAX);
        Direction = new Vector3(MathF.Sin(lacet) * MathF.Cos(tangage), MathF.Sin(tangage), MathF.Cos(lacet) * MathF.Cos(tangage));
    }

    private static void Apparaitre()
    {
        Position = PositionPrecedente = ListSpawn[random.Next(ListSpawn.Length)];
        // Regarde vers le centre de la map
        Vector3 vers = Vector3.Normalize(new Vector3(0, 1, 0) - Position);
        lacet = MathF.Atan2(vers.X, vers.Z);
        tangage = MathF.Asin(vers.Y);
        Regarder(0, 0);
    }

    public static void SignalerTir() => Tir?.Invoke();
    public static void SignalerRechargement() => Rechargement?.Invoke();
    public static void SignalerBruitTir(Vector3 position) => BruitTir?.Invoke(position);
}
