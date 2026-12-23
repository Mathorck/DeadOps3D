namespace DeadOpsArcade3D.Renderables.Hud;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Renderables.Widgets;
using DeadOpsArcade3D.Services.Gameplay;
using static Raylib_cs.Raylib;

/// <summary>Draws the emote wheel while it is open, and the name of the emote being played</summary>
public class EmoteWheelRenderable : IRenderable
{
    // In units
    private const float RADIUS = 35;
    private const float GAP = 0.7f; // from the centre lines to each segment
    private const float LED = 0.9f; // thickness of the bright line
    private const float SELECTED_OFFSET = 1.8f, SELECTED_GROWTH = 1.5f;
    private const float TEXT = 3.2f, CENTRE_TEXT = 3.6f;

    // Two segments side by side never have the same colour
    private static readonly Color[] _colors = { UiColors.Cyan, UiColors.Pink, UiColors.Orange, UiColors.Green };

    private readonly IEmoteService _emotes;

    /// <summary>Creates the wheel</summary>
    public EmoteWheelRenderable(IEmoteService emotes)
    {
        _emotes = emotes;
    }

    /// <summary>Centre of the wheel, in pixels</summary>
    public static Vector2 Centre => new(GetScreenWidth() / 2f, GetScreenHeight() / 2f);

    /// <summary>Radius of the wheel, in pixels</summary>
    public static float OuterRadius => RADIUS * UiLayout.Unit;

    /// <summary>Radius of the centre, where nothing is selected, in pixels</summary>
    public static float InnerRadius => OuterRadius * EmoteService.DEAD_ZONE;

    /// <inheritdoc />
    public void Load()
    {
    }

    /// <inheritdoc />
    public void Draw(in Frame frame)
    {
        if (_emotes.IsOpen) DrawWheel();
        else if (_emotes.Current is { } current) DrawCurrent(GetName(current));
    }

    /// <inheritdoc />
    public void Unload()
    {
    }

    private void DrawWheel()
    {
        AnimationState? selected = _emotes.Selected;
        for (int i = 0; i < _emotes.Emotes.Count; i++)
            DrawSegment(i, _emotes.Emotes[i].Animation == selected);

        float unit = UiLayout.Unit, inner = InnerRadius;
        Vector2 centre = Centre;
        DrawPoly(centre, 6, inner - unit, 0, UiColors.Panel);
        string text = selected is { } emote ? GetName(emote) : "Emotes";
        float width = 1.6f * inner;
        Rectangle area = new(centre.X - width / 2, centre.Y - inner / 2, width, inner);
        UiText.DrawCentered(text, area, UiText.Fit(text, CENTRE_TEXT * unit, width), selected == null ? UiColors.Dim : UiColors.Text);
    }

    /// <summary>A straight piece of the ring, like the models of the game which have few polygons</summary>
    private void DrawSegment(int index, bool isSelected)
    {
        float unit = UiLayout.Unit, size = 360f / _emotes.Emotes.Count, angle = index * size - 90;
        Vector2 direction = new(MathF.Cos(angle * MathF.PI / 180), MathF.Sin(angle * MathF.PI / 180));
        Vector2 centre = Centre + direction * (isSelected ? SELECTED_OFFSET : GAP) * unit;
        float inner = InnerRadius, outer = OuterRadius + (isSelected ? SELECTED_GROWTH * unit : 0);
        float start = angle - size / 2, end = angle + size / 2;

        Color color = _colors[index % _colors.Length];
        DrawRing(centre, inner, outer, start, end, 1, isSelected ? color : UiColors.Panel);
        if (!isSelected) DrawRing(centre, outer - LED * unit, outer, start, end, 1, color);

        // The sides are straight: their middle is closer to the centre than their corners
        float flat = MathF.Cos(size / 2 * MathF.PI / 180);
        Vector2 middle = centre + direction * (inner + outer) / 2 * flat;
        float width = outer - inner - 3 * unit, height = 6 * unit;
        string name = _emotes.Emotes[index].Name;
        UiText.DrawCentered(name, new Rectangle(middle.X - width / 2, middle.Y - height / 2, width, height),
            UiText.Fit(name, TEXT * unit, width), isSelected ? UiColors.Dark : UiColors.Text);
    }

    /// <summary>The player does not see their own character: tells them what the others see</summary>
    private static void DrawCurrent(string name)
    {
        float unit = UiLayout.Unit, size = 2.8f * unit, width = UiText.Measure(name, size) + 6 * unit, height = 5 * unit;
        Rectangle area = new((GetScreenWidth() - width) / 2, GetScreenHeight() - 5 * unit - height, width, height);
        UiLayout.DrawCutRectangle(area, 1.5f * unit, UiColors.Panel);
        UiText.DrawCentered(name, area, size, UiColors.Cyan);
    }

    private string GetName(AnimationState animation)
    {
        foreach (Emote emote in _emotes.Emotes)
            if (emote.Animation == animation) return emote.Name;
        return "";
    }
}
