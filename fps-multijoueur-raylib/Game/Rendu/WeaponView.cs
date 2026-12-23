using System.Numerics;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Game;

/// <summary>
///     Affiche l'arme 3D en vue à la première personne et joue ses animations
/// </summary>
public static class WeaponView
{
    // Même ordre que dans scattergun.glb
    private enum Anim { Idle, Walk, Fire, Reload, Draw }

    private const float ANIM_FPS = 1000f / 17f; // Raylib échantillonne les glTF toutes les 17 ms

    private static ModeleAnime? modele;
    private static Anim actuelle;
    private static float temps;
    private static bool premiereFrame;

    // Échelle 0.1 : l'arme reste plus proche que les murs, donc elle ne passe pas à travers
    private static readonly Matrix4x4 taille = Matrix4x4.CreateScale(0.1f);

    // Caméra fixe à l'origine : le modèle est déjà placé par rapport à l'oeil du joueur
    private static readonly Camera3D camera = new(Vector3.Zero, -Vector3.UnitZ, Vector3.UnitY, 60f, CameraProjection.Perspective);

    public static void Init()
    {
        modele = new ModeleAnime("ressources/model3d/scattergun.glb", Psx.ShaderArme);
        Jouer(Anim.Draw);
        GameLogic.Tir += () => Jouer(Anim.Fire);
        GameLogic.Rechargement += () => Jouer(Anim.Reload);
    }

    public static void Unload()
    {
        modele!.Unload();
    }

    /// <summary>À appeler entre EndMode3D() et Psx.Fin()</summary>
    public static void Render(bool marche, Color lumiere)
    {
        // La première frame est toujours affichée, sinon un ralentissement ferait sauter la flamme du tir
        if (premiereFrame) premiereFrame = false;
        else temps += GetFrameTime();
        int frame = (int)(temps * ANIM_FPS);

        Anim repos = marche ? Anim.Walk : Anim.Idle;
        bool enBoucle = actuelle is Anim.Idle or Anim.Walk;
        if (enBoucle ? actuelle != repos : frame >= modele!.Frames[(int)actuelle])
        {
            Jouer(repos);
            frame = 0;
        }

        BeginMode3D(camera);
        modele!.Dessiner((int)actuelle, frame, taille, lumiere);
        EndMode3D();
    }

    private static void Jouer(Anim anim)
    {
        actuelle = anim;
        temps = 0;
        premiereFrame = true;
    }
}
