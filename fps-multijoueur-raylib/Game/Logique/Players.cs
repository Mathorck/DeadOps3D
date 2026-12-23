using System.Numerics;
using DeadOpsArcade3D.Multiplayer;

namespace DeadOpsArcade3D.Game.GameElement;

/// <summary>
///     Les joueurs (logique). Statique : le joueur local. Instances : les autres joueurs.
///     L'affichage est dans GameRenderer
/// </summary>
public class Player
{
    // Distance par étape (60 étapes par seconde)
    public const float PLAYER_SPEED = 0.03f;
    public const float SPRINT_SPEED = 0.05f;

    /// <summary>Boîte de collision du joueur local pour les balles (moitié de la taille)</summary>
    private static readonly Vector3 demiTaille = new(0.496f, 0.681f, 0.196f);

    #region Joueur local

    public static float Health = 100;
    public static int Bullet = Weapon.CHARGEUR;
    public static string Nom = "Player";

    public static int AnimIndex = Anim.IDLE;
    public static int AnimFrame;

    private static readonly Timer coupTimer = new(1f);

    /// <summary>Déplace le joueur local, avec les collisions</summary>
    public static void Movement(in Entrees entrees)
    {
        float vitesse = entrees.Sprint ? SPRINT_SPEED : PLAYER_SPEED;
        float avant = (entrees.Avancer ? vitesse : 0) - (entrees.Reculer ? PLAYER_SPEED : 0);
        float cote = (entrees.Droite ? PLAYER_SPEED : 0) - (entrees.Gauche ? PLAYER_SPEED : 0);
        if (avant == 0 && cote == 0) return;

        Vector3 devant = Vector3.Normalize(new Vector3(GameLogic.Direction.X, 0, GameLogic.Direction.Z));
        Vector3 droite = new(-devant.Z, 0, devant.X);
        Vector3 deplacement = devant * avant + droite * cote;

        // Chaque axe est testé séparément, pour glisser le long des murs
        const float GRAND = 0.15f, PETIT = 0.05f;
        Vector3 position = GameLogic.Position;
        if (!Map.ToucheMur(position.X + deplacement.X, position.Z, GRAND, PETIT)) position.X += deplacement.X;
        if (!Map.ToucheMur(position.X, position.Z + deplacement.Z, PETIT, GRAND)) position.Z += deplacement.Z;
        GameLogic.Position = position;
    }

    /// <summary>Choisit l'animation que les autres joueurs verront</summary>
    public static void Animation(in Entrees entrees)
    {
        coupTimer.Update(GameLogic.PAS);

        int nouvelle;
        if (coupTimer.IsRunning) nouvelle = Anim.TAPER;
        else if (entrees.Avancer || entrees.Reculer || entrees.Gauche || entrees.Droite) nouvelle = Anim.MARCHER;
        else if (entrees.Sauter) nouvelle = Anim.SAUTER;
        else if (entrees.Tirer)
        {
            coupTimer.Start();
            nouvelle = Anim.TAPER;
        }
        else nouvelle = entrees.Emote >= 0 ? entrees.Emote : Anim.IDLE;

        AnimFrame = nouvelle == AnimIndex ? AnimFrame + 1 : 0;
        AnimIndex = nouvelle;
    }

    public static bool Touche(Vector3 point, float marge)
    {
        Vector3 ecart = Vector3.Abs(point - GameLogic.Position);
        return ecart.X <= demiTaille.X + marge && ecart.Y <= demiTaille.Y + marge && ecart.Z <= demiTaille.Z + marge;
    }

    #endregion

    #region Autres joueurs

    /// <summary>Les autres joueurs, par identifiant</summary>
    public static readonly Dictionary<int, Player> PlayerList = new();

    private static readonly List<int> partis = new();

    public int animCurrentFrame;
    public int animIndex;
    public string Pseudo = "";
    public Vector3 Position;
    public Vector3 PositionPrecedente;

    /// <summary>Angle vers lequel le joueur regarde, en radians</summary>
    public float Angle;

    private Vector3 positionServeur;
    private bool present;

    /// <summary>Applique un message du serveur : il contient tous les joueurs connectés sauf nous</summary>
    public static void Appliquer(EtatJoueur[] etats)
    {
        foreach (Player joueur in PlayerList.Values) joueur.present = false;

        foreach (EtatJoueur etat in etats)
        {
            if (!PlayerList.TryGetValue(etat.Id, out Player? joueur))
            {
                PlayerList[etat.Id] = joueur = new Player();
                joueur.Position = joueur.PositionPrecedente = etat.Position;
            }

            joueur.present = true;
            joueur.Pseudo = etat.Pseudo;
            joueur.positionServeur = etat.Position;
            joueur.Angle = MathF.Atan2(etat.Direction.X, etat.Direction.Z);
            // On garde notre propre compteur, sauf s'il s'éloigne trop
            if (joueur.animIndex != etat.Anim || Math.Abs(joueur.animCurrentFrame - etat.Frame) > 6)
                joueur.animCurrentFrame = etat.Frame;
            joueur.animIndex = etat.Anim;

            if (etat.Tir) GameElement.Bullet.Tirer(etat.Position, etat.Direction, joueur);
        }

        partis.Clear();
        foreach ((int id, Player joueur) in PlayerList)
            if (!joueur.present)
                partis.Add(id);
        foreach (int id in partis) PlayerList.Remove(id);
    }

    /// <summary>Le serveur envoie 30 positions par seconde : on glisse de l'une à l'autre</summary>
    public static void UpdateAll()
    {
        foreach (Player joueur in PlayerList.Values)
        {
            joueur.PositionPrecedente = joueur.Position;
            joueur.animCurrentFrame++;
            if (Vector3.DistanceSquared(joueur.Position, joueur.positionServeur) > 4f)
                joueur.Position = joueur.PositionPrecedente = joueur.positionServeur; // réapparition
            else
                joueur.Position = Vector3.Lerp(joueur.Position, joueur.positionServeur, 0.4f);
        }
    }

    #endregion
}

/// <summary>Numéros des animations dans les .glb des personnages</summary>
public static class Anim
{
    public const int DANSE = 0, MORT = 1, IDLE = 2, SAUTER = 3, NON = 4, TAPER = 5, COURIR = 6, ASSEOIR = 7,
        LEVER = 8, POUCE = 9, MARCHER = 10, SAUTER_MARCHE = 11, SALUT = 12, OUI = 13;
}
