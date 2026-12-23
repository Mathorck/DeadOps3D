namespace DeadOpsArcade3D.Renderables.Hud;

using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;
using static Raylib_cs.Raylib;

/// <summary>Draws the names of the players while the key is held</summary>
public class PlayerListRenderable : IRenderable
{
    private readonly LocalPlayer _localPlayer;
    private readonly IRemotePlayerService _remotePlayers;
    private readonly ISettingsService _settings;

    /// <summary>Creates the list</summary>
    public PlayerListRenderable(ILocalPlayerService localPlayer, IRemotePlayerService remotePlayers, ISettingsService settings)
    {
        _localPlayer = localPlayer.Player;
        _remotePlayers = remotePlayers;
        _settings = settings;
    }

    /// <inheritdoc />
    public void Load()
    {
    }

    /// <inheritdoc />
    public void Draw(in Frame frame)
    {
        if (!IsKeyDown(_settings.Current.Keys[GameAction.PlayerList].Key)) return;

        int x = (int)(GetScreenWidth() * 0.3f), width = GetScreenWidth() - x * 2;
        DrawRectangle(x, 50, width, GetScreenHeight() - 100, new Color(0, 0, 0, 100));

        int y = 60;
        DrawName(_localPlayer.Name, x, width, ref y);
        foreach (Player player in _remotePlayers.Players.Values) DrawName(player.Nickname, x, width, ref y);
    }

    /// <inheritdoc />
    public void Unload()
    {
    }

    private static void DrawName(string nickname, int x, int width, ref int y)
    {
        const int HEIGHT = 30;
        DrawRectangle(x + 5, y, width - 10, HEIGHT, new Color(0, 0, 0, 100));
        DrawText(nickname, x + 10, y + 5, 20, Color.White);
        y += HEIGHT + 20;
    }
}
