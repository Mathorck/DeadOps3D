namespace DeadOpsArcade3D.Renderables.Hud;

using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;
using static Raylib_cs.Raylib;

/// <summary>Draws the health and the bullets left</summary>
public class HealthAndAmmoRenderable : IRenderable
{
    private readonly LocalPlayer _player;
    private readonly ISettingsService _settings;
    private readonly CachedText<float> _health = new(health => $"{health}");
    private readonly CachedText<int> _ammo = new(ammo => $"Balles: {ammo}");

    /// <summary>Creates the display</summary>
    public HealthAndAmmoRenderable(ILocalPlayerService localPlayer, ISettingsService settings)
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
        int screenWidth = GetScreenWidth(), screenHeight = GetScreenHeight();

        DrawRectangleRounded(new Rectangle(20, screenHeight - 80, 180, 60), 0.3f, 2, new Color(100, 100, 100, 100));
        DrawText("Vie", 40, screenHeight - 50, 20, Color.Yellow);
        DrawText(_health.Get(_player.Health), 90, screenHeight - 70, 50, Color.Yellow);

        DrawRectangle(screenWidth - 220, screenHeight - 60, 200, 40, Color.Gray);
        DrawText(_ammo.Get(_player.Ammo), screenWidth - 215, screenHeight - 55, 20, Color.White);

        if (_player.Ammo == 0)
            DrawText($"Recharger [{_settings.Current.Keys[GameAction.Reload].Label}]", screenWidth - 230, screenHeight - 100, 32, Color.Red);
    }

    /// <inheritdoc />
    public void Unload()
    {
    }
}
