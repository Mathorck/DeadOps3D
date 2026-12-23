namespace DeadOpsArcade3D.Renderables.Hud;

using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Renderables.Widgets;
using static Raylib_cs.Raylib;

/// <summary>Draws the scores of the players while the key is held, the best first</summary>
public class PlayerListRenderable : IRenderable
{
    // In units of the layout
    private const float SIDE = 25, MAX_WIDTH = 110; // the sides are left to the map
    private const float TOP = 14; // the top and the bottom are left to the boxes of the HUD
    private const float PADDING = 4, HEADER_HEIGHT = 17, ROW_STEP = 6.4f, ROW_PADDING = 2, KILLS_RIGHT = 15;
    private const float HEADING_SIZE = 4.6f, TEXT_SIZE = 3f, SMALL_SIZE = 2.4f;

    private static readonly Color _color = UiColors.Cyan;

    private readonly LocalPlayer _localPlayer;
    private readonly IRemotePlayerService _remotePlayers;
    private readonly ISettingsService _settings;
    private readonly ITouchInputService _touch;
    private readonly List<(string Name, int Kills, int Deaths, bool IsLocal)> _rows = new();
    private readonly CachedText<int> _count = new(count => count == 1 ? "1 joueur" : $"{count} joueurs");

    /// <summary>Creates the list</summary>
    public PlayerListRenderable(ILocalPlayerService localPlayer, IRemotePlayerService remotePlayers, ISettingsService settings, ITouchInputService touch)
    {
        _localPlayer = localPlayer.Player;
        _remotePlayers = remotePlayers;
        _settings = settings;
        _touch = touch;
    }

    /// <summary>True while the key or the button is held</summary>
    public bool IsShown => _touch.IsPlayerListRequested || IsKeyDown(_settings.Current.Keys[GameAction.PlayerList].Key);

    /// <inheritdoc />
    public void Load()
    {
    }

    /// <inheritdoc />
    public void Draw(in Frame frame)
    {
        if (!IsShown) return;
        SortPlayers();

        // The panel grows with the number of players, then the rows get smaller
        float unit = UiLayout.Unit, padding = PADDING * unit;
        float width = Math.Min(GetScreenWidth() - 2 * SIDE * unit, MAX_WIDTH * unit);
        float maxRows = GetScreenHeight() - (2 * TOP + HEADER_HEIGHT + PADDING) * unit;
        float step = Math.Min(ROW_STEP * unit, maxRows / _rows.Count);
        float height = (HEADER_HEIGHT + PADDING) * unit + step * _rows.Count;
        Rectangle panel = new((GetScreenWidth() - width) / 2, (GetScreenHeight() - height) / 2, width, height);
        UiLayout.DrawCutRectangle(panel, 3 * unit, UiColors.Panel);

        Rectangle content = new(panel.X + padding, panel.Y, width - 2 * padding, height);
        DrawHeader(content);
        for (int i = 0; i < _rows.Count; i++)
            DrawRow(_rows[i], new Rectangle(content.X, panel.Y + HEADER_HEIGHT * unit + i * step, content.Width, step * 0.88f));
    }

    /// <inheritdoc />
    public void Unload()
    {
    }

    private void SortPlayers()
    {
        _rows.Clear();
        _rows.Add((_localPlayer.Name, _localPlayer.Kills, _localPlayer.Deaths, true));
        foreach (Player player in _remotePlayers.Players.Values) _rows.Add((player.Nickname, player.Kills, player.Deaths, false));
        _rows.Sort((a, b) =>
        {
            if (a.Kills != b.Kills) return b.Kills.CompareTo(a.Kills);
            return a.Deaths != b.Deaths ? a.Deaths.CompareTo(b.Deaths) : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        });
    }

    private void DrawHeader(Rectangle content)
    {
        float unit = UiLayout.Unit, small = SMALL_SIZE * unit, right = content.X + content.Width;
        UiText.Draw("Scores", content.X, content.Y + 3.4f * unit, HEADING_SIZE * unit, UiColors.Text);
        DrawRight(_count.Get(_rows.Count), right, content.Y + 5 * unit, small, UiColors.Dim);
        DrawRectangleRec(new Rectangle(content.X, content.Y + 9.6f * unit, content.Width, 0.6f * unit), _color);

        float y = content.Y + 12.6f * unit;
        UiText.Draw("Joueur", content.X + ROW_PADDING * unit, y, small, UiColors.Dim);
        DrawRight("Éliminations", right - KILLS_RIGHT * unit, y, small, UiColors.Dim);
        DrawRight("Morts", right - ROW_PADDING * unit, y, small, UiColors.Dim);
    }

    private static void DrawRow((string Name, int Kills, int Deaths, bool IsLocal) row, Rectangle area)
    {
        float unit = UiLayout.Unit, right = area.X + area.Width, size = Math.Min(TEXT_SIZE * unit, area.Height * 0.75f);
        DrawRectangleRec(area, row.IsLocal ? ColorAlpha(_color, 0.24f) : UiColors.Row);
        if (row.IsLocal) DrawRectangleRec(area with { Width = 0.7f * unit }, _color);

        Color color = row.IsLocal ? _color : UiColors.Text;
        float nameX = area.X + ROW_PADDING * unit;
        float nameWidth = right - (KILLS_RIGHT + 8) * unit - nameX; // 8: place of the kills
        float nameSize = UiText.Fit(row.Name, size, nameWidth);
        UiText.Draw(row.Name, nameX, area.Y + (area.Height - nameSize) / 2, nameSize, color);

        float y = area.Y + (area.Height - size) / 2;
        DrawRight(row.Kills.ToString(), right - KILLS_RIGHT * unit, y, size, color);
        DrawRight(row.Deaths.ToString(), right - ROW_PADDING * unit, y, size, color);
    }

    private static void DrawRight(string text, float right, float y, float size, Color color)
    {
        UiText.Draw(text, right - UiText.Measure(text, size), y, size, color);
    }
}
