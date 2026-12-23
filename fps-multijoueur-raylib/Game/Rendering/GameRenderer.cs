using System.Numerics;
using DeadOpsArcade3D.Game.GameElement;
using DeadOpsArcade3D.Options;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Game;

/// <summary>
///     All drawing and sound. Reads the game state but never changes it
/// </summary>
public static class GameRenderer
{
    private const float PLAYER_SCALE = 0.12f;
    private const float EYE_HEIGHT = 0.39f;

    private static AnimatedModel? character;
    private static Model bulletModel;
    private static Sound shotSound;
    private static Camera3D camera;

    public static void Init(Image mapImage)
    {
        Psx.Init();
        Lighting.Init();
        MapRenderer.Init(mapImage);

        character = new AnimatedModel("ressources/model3d/character/robot.glb", Psx.CharacterShader);
        bulletModel = LoadObject("ressources/model3d/ammo/bullet.glb");
        shotSound = LoadSound("./ressources/sound/bullet.wav");

        WeaponView.Init();
        Gui.Init(mapImage);

        GameLogic.Fired += Psx.Flash;
        GameLogic.ShotHeard += PlayShot;
    }

    public static void Unload()
    {
        Gui.Unload();
        WeaponView.Unload();
        UnloadSound(shotSound);
        UnloadModel(bulletModel);
        character!.Unload();
        MapRenderer.Unload();
        Lighting.Unload();
        Psx.Unload();
    }

    /// <summary>Loads a model without animation, using the game's rendering</summary>
    private static unsafe Model LoadObject(string file)
    {
        Model model = LoadModel(file);
        for (int i = 0; i < model.MaterialCount; i++)
        {
            model.Materials[i].Shader = Psx.ObjectShader;
            MeshBuilder.SetTexture(ref model.Materials[i], MaterialMapIndex.Metalness, Lighting.Texture);
        }
        return model;
    }

    /// <summary>
    ///     Draws one frame
    /// </summary>
    /// <param name="alpha">Between 0 and 1: how far we are between the last two logic steps</param>
    public static void Draw(float alpha)
    {
        Vector3 eye = Vector3.Lerp(GameLogic.PreviousPosition, GameLogic.Position, alpha);
        camera = new Camera3D(eye, eye + GameLogic.Direction, Vector3.UnitY, GameSettings.Current.FieldOfView, CameraProjection.Perspective);
        MapRenderer.FindVisible(camera, GetScreenWidth() / (float)Math.Max(1, GetScreenHeight()));

        BeginDrawing();
        Psx.Begin(camera);

        BeginMode3D(camera);
        DrawPlayers(alpha); // players first: the walls behind them are then skipped
        DrawBullets(alpha);
        MapRenderer.Draw();
        Lighting.DrawLeds();
        EndMode3D();

        bool walking = GameLogic.Position != GameLogic.PreviousPosition;
        WeaponView.Render(walking, Lighting.Tint(eye));
        Psx.End();

        Gui.Render();
        EndDrawing();
    }

    private static void DrawPlayers(float alpha)
    {
        foreach (Player player in Player.PlayerList.Values)
        {
            Vector3 position = Vector3.Lerp(player.PreviousPosition, player.Position, alpha);
            if (!MapRenderer.IsVisible(position, 0.45f)) continue;

            character!.Draw(player.animIndex, player.animCurrentFrame,
                Matrix4x4.CreateScale(PLAYER_SCALE) * Matrix4x4.CreateRotationY(player.Angle) *
                Matrix4x4.CreateTranslation(position - new Vector3(0, EYE_HEIGHT, 0)), Color.White);
        }
    }

    private static void DrawBullets(float alpha)
    {
        foreach (Bullet bullet in Bullet.BulletsList)
        {
            Vector3 position = Vector3.Lerp(bullet.PreviousPosition, bullet.Position, alpha);
            if (!MapRenderer.IsVisible(position, 0.1f)) continue;
            DrawModelEx(bulletModel, position, Vector3.UnitY, MathF.Atan2(bullet.Direction.X, bullet.Direction.Z) * 180f / MathF.PI,
                new Vector3(0.01f), Color.White);
        }
    }

    private static void PlayShot(Vector3 position)
    {
        SetSoundPitch(shotSound, 0.8f + Random.Shared.NextSingle() * 0.4f);
        SetSoundVolume(shotSound, Math.Clamp(1f / (Vector3.Distance(GameLogic.Position, position) + 1f), 0.1f, 1f));
        PlaySound(shotSound);
    }
}
