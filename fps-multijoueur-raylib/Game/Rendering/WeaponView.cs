using System.Numerics;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Game;

/// <summary>
///     Draws the first-person 3D weapon and plays its animations
/// </summary>
public static class WeaponView
{
    // Same order as in scattergun.glb
    private enum Anim { Idle, Walk, Fire, Reload, Draw }

    private const float ANIM_FPS = 1000f / 17f; // Raylib samples glTF animations every 17 ms

    private static AnimatedModel? model;
    private static Anim current;
    private static float time;
    private static bool firstFrame;

    // Scale 0.1: the weapon stays closer than the walls, so it does not go through them
    private static readonly Matrix4x4 scale = Matrix4x4.CreateScale(0.1f);

    // Fixed camera at the origin: the model is already placed relative to the player's eye
    private static readonly Camera3D camera = new(Vector3.Zero, -Vector3.UnitZ, Vector3.UnitY, 60f, CameraProjection.Perspective);

    public static void Init()
    {
        model = new AnimatedModel("ressources/model3d/scattergun.glb", Psx.WeaponShader);
        Play(Anim.Draw);
        GameLogic.Fired += () => Play(Anim.Fire);
        GameLogic.ReloadStarted += () => Play(Anim.Reload);
    }

    public static void Unload()
    {
        model!.Unload();
    }

    /// <summary>Call between EndMode3D() and Psx.End()</summary>
    public static void Render(bool walking, Color light)
    {
        // The first frame is always shown, otherwise a slowdown could skip the muzzle flash
        if (firstFrame) firstFrame = false;
        else time += GetFrameTime();
        int frame = (int)(time * ANIM_FPS);

        Anim resting = walking ? Anim.Walk : Anim.Idle;
        bool looping = current is Anim.Idle or Anim.Walk;
        if (looping ? current != resting : frame >= model!.Frames[(int)current])
        {
            Play(resting);
            frame = 0;
        }

        BeginMode3D(camera);
        model!.Draw((int)current, frame, scale, light);
        EndMode3D();
    }

    private static void Play(Anim anim)
    {
        current = anim;
        time = 0;
        firstFrame = true;
    }
}
