namespace DeadOpsArcade3D.Renderables;

using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using System.Numerics;
using static Raylib_cs.Raylib;

/// <summary>
///     Draws a whole frame of the game: the world, then the weapon, then the HUD.
///     The order inside each list is the drawing order
/// </summary>
public class GameRenderer
{
    private readonly ISettingsService _settings;
    private readonly LocalPlayer _player;
    private readonly Psx _psx;
    private readonly Lighting _lighting;
    private readonly Visibility _visibility;
    private readonly IRenderable[] _world;
    private readonly IRenderable _weapon;
    private readonly IRenderable[] _hud;

    /// <summary>Creates the renderer</summary>
    /// <param name="settings">Field of view</param>
    /// <param name="localPlayer">Point of view</param>
    /// <param name="psx">PS1 style rendering</param>
    /// <param name="lighting">Light of the LEDs</param>
    /// <param name="visibility">What the player can see</param>
    /// <param name="world">Drawn with the player's camera</param>
    /// <param name="weapon">Drawn over the world, with its own camera</param>
    /// <param name="hud">Drawn over the finished 3D image, at the resolution of the screen</param>
    public GameRenderer(ISettingsService settings, ILocalPlayerService localPlayer, Psx psx, Lighting lighting, Visibility visibility,
        IRenderable[] world, IRenderable weapon, IRenderable[] hud)
    {
        _settings = settings;
        _player = localPlayer.Player;
        _psx = psx;
        _lighting = lighting;
        _visibility = visibility;
        _world = world;
        _weapon = weapon;
        _hud = hud;
    }

    private IEnumerable<IRenderable> All => _world.Append(_weapon).Concat(_hud);

    /// <summary>Call once the map is loaded</summary>
    public void Load()
    {
        _psx.Load();
        _lighting.Load();
        _visibility.Load();
        foreach (IRenderable renderable in All) renderable.Load();
    }

    /// <summary>Draws one frame</summary>
    /// <param name="alpha">Between 0 and 1: how far we are between the last two logic steps</param>
    public void Draw(float alpha)
    {
        Vector3 eye = Vector3.Lerp(_player.PreviousPosition, _player.Position, alpha);
        Camera3D camera = new(eye, eye + _player.Direction, Vector3.UnitY, _settings.Current.FieldOfView, CameraProjection.Perspective);
        Frame frame = new(alpha, camera);
        _visibility.Update(camera, GetScreenWidth() / (float)Math.Max(1, GetScreenHeight()));

        BeginDrawing();
        _psx.Begin(camera);

        BeginMode3D(camera);
        foreach (IRenderable renderable in _world) renderable.Draw(frame);
        EndMode3D();
        _weapon.Draw(frame);

        _psx.End();
        foreach (IRenderable renderable in _hud) renderable.Draw(frame);
        EndDrawing();
    }

    /// <summary>Frees everything</summary>
    public void Unload()
    {
        foreach (IRenderable renderable in All) renderable.Unload();
        _lighting.Unload();
        _psx.Unload();
    }
}
