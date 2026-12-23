namespace DeadOpsArcade3D.Renderables.Hud;

using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Renderables.Widgets;
using static Raylib_cs.Raylib;

/// <summary>Draws the health, the number of players killed and the bullets left</summary>
public class HealthAndAmmoRenderable : IRenderable
{
    private const string KILLS_LABEL = "Éliminations";

    private readonly LocalPlayer _player;
    private readonly ISettingsService _settings;
    private readonly CachedText<float> _health = new(health => $"{health}");
    private readonly CachedText<int> _kills = new(kills => $"{kills}");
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
        // Sizes in pixels of the HUD
        float scale = UiLayout.HudScale, right = GetScreenWidth() - 20 * scale, bottom = GetScreenHeight() - 20 * scale;

        DrawBox(new Rectangle(20 * scale, bottom - 60 * scale, 180 * scale, 60 * scale));
        UiText.Draw("Vie", 40 * scale, bottom - 30 * scale, 20 * scale, Color.Yellow);
        UiText.Draw(_health.Get(_player.Health), 90 * scale, bottom - 50 * scale, 50 * scale, Color.Yellow);

        string kills = _kills.Get(_player.Kills);
        float killsX = 210 * scale, labelWidth = UiText.Measure(KILLS_LABEL, 20 * scale), valueX = killsX + labelWidth + 40 * scale;
        DrawBox(new Rectangle(killsX, bottom - 60 * scale, valueX + UiText.Measure(kills, 50 * scale) + 20 * scale - killsX, 60 * scale));
        UiText.Draw(KILLS_LABEL, killsX + 20 * scale, bottom - 30 * scale, 20 * scale, Color.Yellow);
        UiText.Draw(kills, valueX, bottom - 50 * scale, 50 * scale, Color.Yellow);

        DrawRectangleRec(new Rectangle(right - 200 * scale, bottom - 40 * scale, 200 * scale, 40 * scale), Color.Gray);
        UiText.Draw(_ammo.Get(_player.Ammo), right - 195 * scale, bottom - 35 * scale, 20 * scale, Color.White);

        if (_player.Ammo > 0) return;
        string reload = $"Recharger [{_settings.Current.Keys[GameAction.Reload].Label}]";
        UiText.Draw(reload, right - UiText.Measure(reload, 32 * scale), bottom - 80 * scale, 32 * scale, Color.Red);
    }

    /// <inheritdoc />
    public void Unload()
    {
    }

    private static void DrawBox(Rectangle area)
    {
        DrawRectangleRounded(area, 0.3f, 2, new Color(100, 100, 100, 100));
    }
}
