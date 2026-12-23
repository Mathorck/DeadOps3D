using System.Numerics;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Game;

/// <summary>
///     Affiche l'arme 3D en vue à la première personne et joue ses animations
/// </summary>
public static unsafe class WeaponView
{
    // Même ordre que dans scattergun.glb
    private enum Anim { Idle, Walk, Fire, Reload, Draw }

    private const string FICHIER = "ressources/model3d/scattergun.glb";
    private const float ANIM_FPS = 1000f / 17f; // Raylib 5.5 échantillonne les glTF toutes les 17 ms

    private static Model model;
    private static ModelAnimation* anims;
    private static int animCount;
    private static Anim actuelle;
    private static float temps;
    private static bool premiereFrame;

    // Caméra fixe à l'origine : le modèle est déjà placé par rapport à l'oeil du joueur
    private static readonly Camera3D camera = new(Vector3.Zero, -Vector3.UnitZ, Vector3.UnitY, 60f, CameraProjection.Perspective);

    public static void Init()
    {
        model = LoadModel(FICHIER);
        anims = LoadModelAnimations(FICHIER, ref animCount);
        Jouer(Anim.Draw);
    }

    public static void Unload()
    {
        UnloadModelAnimations(anims, animCount);
        UnloadModel(model);
    }

    public static void Tirer()
    {
        Jouer(Anim.Fire);
        Psx.Flash();
    }

    public static void Recharger() => Jouer(Anim.Reload);

    /// <summary>À appeler entre EndMode3D() et Psx.Fin()</summary>
    public static void Render(bool marche)
    {
        // La première frame est toujours affichée, sinon un ralentissement ferait sauter la flamme du tir
        if (premiereFrame) premiereFrame = false;
        else temps += GetFrameTime();
        int frame = (int)(temps * ANIM_FPS);

        if (actuelle is Anim.Idle or Anim.Walk)
        {
            Anim voulue = marche ? Anim.Walk : Anim.Idle;
            if (voulue != actuelle)
            {
                Jouer(voulue);
                frame = 0;
            }
            frame %= anims[(int)actuelle].FrameCount;
        }
        else if (frame >= anims[(int)actuelle].FrameCount)
        {
            Jouer(marche ? Anim.Walk : Anim.Idle);
            frame = 0;
        }

        UpdateModelAnimation(model, anims[(int)actuelle], frame);

        // Échelle 0.1 : l'arme reste plus proche que les murs, donc elle ne passe pas à travers
        BeginMode3D(camera);
        DrawModel(model, Vector3.Zero, 0.1f, Psx.Teinte(GameLoop.camera.Position));
        EndMode3D();
    }

    private static void Jouer(Anim anim)
    {
        actuelle = anim;
        temps = 0;
        premiereFrame = true;
    }
}
