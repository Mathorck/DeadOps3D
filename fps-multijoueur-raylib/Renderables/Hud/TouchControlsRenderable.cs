namespace DeadOpsArcade3D.Renderables.Hud;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Renderables.Widgets;
using static Raylib_cs.Raylib;

/// <summary>Draws the joystick and the buttons on a phone or a tablet. The game must stay visible through them</summary>
public class TouchControlsRenderable : IRenderable
{
    private const float CUT = 2, LED = 0.7f, TEXT_SIZE = 3f; // in units of the layout
    private const float ALPHA = 0.5f, DOWN_ALPHA = 0.55f;
    private const float KNOB = 0.42f; // part of the radius of the joystick

    private static readonly (TouchButton Button, string Text, Color Color)[] _buttons =
    {
        (TouchButton.Fire, "Tirer", UiColors.Pink), (TouchButton.Jump, "Sauter", UiColors.Cyan),
        (TouchButton.Crouch, "Accroupi", UiColors.Green), (TouchButton.Reload, "Recharger", UiColors.Orange),
        (TouchButton.Emote, "Emotes", UiColors.Cyan), (TouchButton.Menu, "Menu", UiColors.Text), (TouchButton.Scores, "Scores", UiColors.Text)
    };

    private readonly ITouchInputService _touch;

    /// <summary>Creates the display</summary>
    public TouchControlsRenderable(ITouchInputService touch)
    {
        _touch = touch;
    }

    /// <inheritdoc />
    public void Load()
    {
    }

    /// <inheritdoc />
    public void Draw(in Frame frame)
    {
        if (!_touch.IsActive) return; // there is a mouse and a keyboard, or the menu is open
        DrawStick();
        foreach ((TouchButton button, string text, Color color) in _buttons)
            DrawButton(_touch.Layout.Buttons[button], text, color, _touch.IsDown(button) || (button == TouchButton.Crouch && _touch.IsCrouching));
    }

    /// <inheritdoc />
    public void Unload()
    {
    }

    private void DrawStick()
    {
        TouchLayout layout = _touch.Layout;
        Finger? finger = _touch.Stick;
        Vector2 centre = finger?.Origin ?? layout.StickRest, knob = finger?.Position ?? centre;
        float radius = layout.StickRadius, line = LED * layout.Unit;
        Color color = finger == null ? UiColors.Text : UiColors.Cyan;
        DrawCircleV(centre, radius, ColorAlpha(UiColors.Panel, ALPHA * 0.7f));
        DrawRing(centre, radius - line, radius, 0, 360, 48, ColorAlpha(color, ALPHA));
        DrawCircleV(knob, radius * KNOB, ColorAlpha(color, DOWN_ALPHA));
    }

    private void DrawButton(Rectangle area, string text, Color color, bool isDown)
    {
        float unit = _touch.Layout.Unit, led = LED * unit;
        UiLayout.DrawCutRectangle(area, CUT * unit, isDown ? ColorAlpha(color, DOWN_ALPHA) : ColorAlpha(UiColors.Widget, ALPHA));
        Rectangle line = new(area.X, area.Y + area.Height - led, area.Width - CUT * unit, led);
        if (!isDown) DrawRectangleRec(line, ColorAlpha(color, 0.8f));
        UiText.DrawCentered(text, area, UiText.Fit(text, TEXT_SIZE * unit, area.Width - 2 * unit), isDown ? UiColors.Dark : UiColors.Text);
    }
}
