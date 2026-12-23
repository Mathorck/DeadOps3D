namespace DeadOpsArcade3D.Renderables.Hud;

using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Renderables.Widgets;
using DeadOpsArcade3D.Services.Gameplay;
using static Raylib_cs.Raylib;

/// <summary>Draws the latest kills under the map, and a larger message when the player of this PC kills or dies</summary>
public class KillFeedRenderable : IRenderable
{
    private const string KILLED = " a tué ", YOU_KILLED = "Vous avez tué ", KILLED_YOU = " vous a tué";
    private const float LINE_FADE = 1f, MESSAGE_DURATION = 2.5f, MESSAGE_FADE = 0.4f; // in seconds
    private const float TOP = 2, LINE_HEIGHT = 4, LINE_STEP = 4.6f, TEXT_SIZE = 2.6f, PADDING = 1.4f, LINE_WIDTH = 60; // in units of the layout
    private const float MESSAGE_TOP = 12, MESSAGE_HEIGHT = 8, MESSAGE_SIZE = 4.6f, MESSAGE_PADDING = 4, MESSAGE_WIDTH = 76;

    private readonly IKillFeedService _killFeed;
    private readonly MiniMapRenderable _miniMap;
    private readonly PlayerListRenderable _playerList;

    /// <summary>Creates the display</summary>
    /// <param name="killFeed">Latest kills</param>
    /// <param name="miniMap">The lines are under it</param>
    /// <param name="playerList">Nothing is drawn under it</param>
    public KillFeedRenderable(IKillFeedService killFeed, MiniMapRenderable miniMap, PlayerListRenderable playerList)
    {
        _killFeed = killFeed;
        _miniMap = miniMap;
        _playerList = playerList;
    }

    /// <inheritdoc />
    public void Load()
    {
    }

    /// <inheritdoc />
    public void Draw(in Frame frame)
    {
        if (_playerList.IsShown) return;

        Rectangle map = _miniMap.Area;
        float y = map.Y + map.Height + TOP * UiLayout.Unit;
        KillMessage? latest = null; // about the player of this PC
        foreach (KillMessage message in _killFeed.Messages)
        {
            DrawLine(message, map.X + map.Width, y);
            y += LINE_STEP * UiLayout.Unit;
            if (message.IsLocalKiller || message.IsLocalVictim) latest ??= message;
        }
        if (latest is { Age: < MESSAGE_DURATION }) DrawMessage(latest);
    }

    /// <inheritdoc />
    public void Unload()
    {
    }

    private static void DrawLine(KillMessage message, float right, float y)
    {
        float unit = UiLayout.Unit, padding = PADDING * unit, height = LINE_HEIGHT * unit;
        float alpha = Math.Clamp((KillFeedService.DURATION - message.Age) / LINE_FADE, 0, 1);
        bool isLocal = message.IsLocalKiller || message.IsLocalVictim;
        Color color = GetColor(message);

        float size = Fit(message.Killer, KILLED, message.Victim, TEXT_SIZE * unit, (LINE_WIDTH - 2 * PADDING) * unit);
        float width = Measure(message.Killer, KILLED, message.Victim, size) + 2 * padding;
        Rectangle area = new(right - width, y, width, height);
        UiLayout.DrawCutRectangle(area, unit, ColorAlpha(UiColors.Panel, (isLocal ? 0.85f : 0.55f) * alpha));
        if (isLocal) DrawRectangleRec(new Rectangle(right - 0.6f * unit, y, 0.6f * unit, height - unit), ColorAlpha(color, alpha));

        float x = area.X + padding, textY = y + (height - size) / 2;
        x = DrawPart(message.Killer, x, textY, size, ColorAlpha(message.IsLocalKiller ? color : UiColors.Text, alpha));
        x = DrawPart(KILLED, x, textY, size, ColorAlpha(UiColors.Dim, alpha));
        DrawPart(message.Victim, x, textY, size, ColorAlpha(message.IsLocalVictim ? color : UiColors.Text, alpha));
    }

    private static void DrawMessage(KillMessage message)
    {
        float unit = UiLayout.Unit, height = MESSAGE_HEIGHT * unit;
        float alpha = Math.Clamp((MESSAGE_DURATION - message.Age) / MESSAGE_FADE, 0, 1);
        Color color = GetColor(message);
        string before = message.IsLocalKiller ? YOU_KILLED : "", after = message.IsLocalKiller ? "" : KILLED_YOU;
        string name = message.IsLocalKiller ? message.Victim : message.Killer;

        float size = Fit(before, name, after, MESSAGE_SIZE * unit, (MESSAGE_WIDTH - 2 * MESSAGE_PADDING) * unit);
        float textWidth = Measure(before, name, after, size), width = textWidth + 2 * MESSAGE_PADDING * unit;
        Rectangle area = new((GetScreenWidth() - width) / 2, MESSAGE_TOP * unit, width, height);
        UiLayout.DrawCutRectangle(area, 2 * unit, ColorAlpha(UiColors.Panel, 0.8f * alpha));
        DrawRectangleRec(new Rectangle(area.X, area.Y + height - 0.6f * unit, width - 2 * unit, 0.6f * unit), ColorAlpha(color, alpha));

        float x = (GetScreenWidth() - textWidth) / 2, y = area.Y + (height - size) / 2;
        x = DrawPart(before, x, y, size, ColorAlpha(UiColors.Text, alpha));
        x = DrawPart(name, x, y, size, ColorAlpha(color, alpha));
        DrawPart(after, x, y, size, ColorAlpha(UiColors.Text, alpha));
    }

    private static Color GetColor(KillMessage message)
    {
        return message.IsLocalKiller ? UiColors.Cyan : UiColors.Error;
    }

    #region Text in three parts

    private static float Fit(string first, string second, string third, float size, float width)
    {
        float measured = Measure(first, second, third, size);
        return measured <= width ? size : MathF.Floor(size * width / measured);
    }

    private static float Measure(string first, string second, string third, float size)
    {
        return UiText.Measure(first, size) + UiText.Measure(second, size) + UiText.Measure(third, size);
    }

    /// <returns>Where the next part starts</returns>
    private static float DrawPart(string text, float x, float y, float size, Color color)
    {
        UiText.Draw(text, x, y, size, color);
        return x + UiText.Measure(text, size);
    }

    #endregion
}
