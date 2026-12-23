using System.Numerics;
using DeadOpsArcade3D.Game.GameElement;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Game;

/// <summary>
///     Tout l'affichage et les sons. Lit l'état du jeu mais ne le modifie jamais
/// </summary>
public static class GameRenderer
{
    private const float TAILLE_JOUEUR = 0.12f;
    private const float HAUTEUR_OEIL = 0.39f;

    private static ModeleAnime? personnage;
    private static Model modeleBalle;
    private static Sound sonTir;
    private static Camera3D camera;

    public static void Init(Image imageMap)
    {
        Psx.Init();
        Lumiere.Init();
        MapRendu.Init(imageMap);

        personnage = new ModeleAnime("ressources/model3d/character/robot.glb", Psx.ShaderPerso);
        modeleBalle = ChargerObjet("ressources/model3d/ammo/bullet.glb");
        sonTir = LoadSound("./ressources/sound/bullet.wav");

        WeaponView.Init();
        Gui.Init(imageMap);

        GameLogic.Tir += Psx.Flash;
        GameLogic.BruitTir += JouerTir;
    }

    public static void Unload()
    {
        Gui.Unload();
        WeaponView.Unload();
        UnloadSound(sonTir);
        UnloadModel(modeleBalle);
        personnage!.Unload();
        MapRendu.Unload();
        Lumiere.Unload();
        Psx.Unload();
    }

    /// <summary>Charge un modèle sans animation avec le rendu du jeu</summary>
    private static unsafe Model ChargerObjet(string fichier)
    {
        Model modele = LoadModel(fichier);
        for (int i = 0; i < modele.MaterialCount; i++)
        {
            modele.Materials[i].Shader = Psx.ShaderObjet;
            Geometrie.ChangerTexture(ref modele.Materials[i], MaterialMapIndex.Metalness, Lumiere.Texture);
        }
        return modele;
    }

    /// <summary>
    ///     Dessine une image
    /// </summary>
    /// <param name="avance">Entre 0 et 1 : où on en est entre les deux dernières étapes de la logique</param>
    public static void Dessiner(float avance)
    {
        Vector3 oeil = Vector3.Lerp(GameLogic.PositionPrecedente, GameLogic.Position, avance);
        camera = new Camera3D(oeil, oeil + GameLogic.Direction, Vector3.UnitY, 60f, CameraProjection.Perspective);
        MapRendu.ChercherVisibles(camera, GetScreenWidth() / (float)Math.Max(1, GetScreenHeight()));

        BeginDrawing();
        Psx.Debut(camera);

        BeginMode3D(camera);
        DessinerJoueurs(avance); // d'abord les joueurs : les murs derrière eux ne sont pas calculés
        DessinerBalles(avance);
        MapRendu.Dessiner();
        Lumiere.DessinerLeds();
        EndMode3D();

        bool marche = GameLogic.Position != GameLogic.PositionPrecedente;
        WeaponView.Render(marche, Lumiere.Teinte(oeil));
        Psx.Fin();

        Gui.Render();
        EndDrawing();
    }

    private static void DessinerJoueurs(float avance)
    {
        foreach (Player joueur in Player.PlayerList.Values)
        {
            Vector3 position = Vector3.Lerp(joueur.PositionPrecedente, joueur.Position, avance);
            if (!MapRendu.EstVisible(position, 0.45f)) continue;

            personnage!.Dessiner(joueur.animIndex, joueur.animCurrentFrame,
                Matrix4x4.CreateScale(TAILLE_JOUEUR) * Matrix4x4.CreateRotationY(joueur.Angle) *
                Matrix4x4.CreateTranslation(position - new Vector3(0, HAUTEUR_OEIL, 0)), Color.White);
        }
    }

    private static void DessinerBalles(float avance)
    {
        foreach (Bullet balle in Bullet.BulletsList)
        {
            Vector3 position = Vector3.Lerp(balle.PositionPrecedente, balle.Position, avance);
            if (!MapRendu.EstVisible(position, 0.1f)) continue;
            DrawModelEx(modeleBalle, position, Vector3.UnitY, MathF.Atan2(balle.Direction.X, balle.Direction.Z) * 180f / MathF.PI,
                new Vector3(0.01f), Color.White);
        }
    }

    private static void JouerTir(Vector3 position)
    {
        SetSoundPitch(sonTir, 0.8f + Random.Shared.NextSingle() * 0.4f);
        SetSoundVolume(sonTir, Math.Clamp(1f / (Vector3.Distance(GameLogic.Position, position) + 1f), 0.1f, 1f));
        PlaySound(sonTir);
    }
}
