namespace DeadOpsArcade3D.Renderables.Hud;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Renderables.Widgets;
using static Raylib_cs.Raylib;

/// <summary>Draws the number of images per second and the position, if they are enabled in the settings</summary>
public class DebugInfoRenderable : IRenderable
{
    private readonly LocalPlayer _player;
    private readonly ISettingsService _settings;
    private readonly CachedText<Vector3> _position = new(p => $"Position: [{p.X} | {p.Y} | {p.Z}]");
    private readonly CachedText<int> _fps = new(fps => $"{fps} FPS");

    /// <summary>Creates the display</summary>
    public DebugInfoRenderable(ILocalPlayerService localPlayer, ISettingsService settings)
    {
        _player = localPlayer.Player;
        _settings = settings;
    }

    /// <inheritdoc />
    public void Load()
    {
    }

    /// <inheritdoc />
    public void Draw(in Frame frame)
    {
        float scale = UiLayout.HudScale;
        Vector3 p = _player.Position;
        if (_settings.Current.ShowPosition)
            UiText.Draw(_position.Get(new Vector3(MathF.Round(p.X, 1), MathF.Round(p.Y, 1), MathF.Round(p.Z, 1))), 20 * scale, 30 * scale, 20 * scale, Color.RayWhite);
        if (_settings.Current.ShowFps)
            UiText.Draw(_fps.Get(GetFPS()), 10 * scale, 10 * scale, 20 * scale, Color.Lime);
    }

    /// <inheritdoc />
    public void Unload()
    {
    }
}
