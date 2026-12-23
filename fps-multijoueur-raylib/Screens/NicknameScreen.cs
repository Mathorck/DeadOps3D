namespace DeadOpsArcade3D.Screens;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Renderables;
using DeadOpsArcade3D.Renderables.Widgets;
using DeadOpsArcade3D.Services.Settings;
using static Raylib_cs.Raylib;

/// <summary>
///     First screen: nickname. It is remembered for next time
/// </summary>
public class NicknameScreen : IScreen
{
    private const int MIN_LENGTH = 3;
    private const string SEPARATORS = ",;|"; // used in network messages

    private readonly INicknameService _nickname;
    private readonly IDisplayService _display;
    private readonly LauncherScene _scene;
    private readonly TitleSign _title;
    private readonly TextField _field = new("Pseudo", NicknameService.MAX_LENGTH, UiColors.Cyan, character => character >= ' ' && !SEPARATORS.Contains(character));
    private readonly Button _continue = new("Continuer", UiColors.Cyan);
    private string _error = "";

    /// <summary>Creates the screen</summary>
    /// <param name="nickname">Name to ask for</param>
    /// <param name="display">Window</param>
    /// <param name="scene">Background, already loaded</param>
    /// <param name="title">Name of the game</param>
    public NicknameScreen(INicknameService nickname, IDisplayService display, LauncherScene scene, TitleSign title)
    {
        _nickname = nickname;
        _display = display;
        _scene = scene;
        _title = title;
        _nickname.Load();
        _field.Text = _nickname.Nickname;
        _field.IsActive = true; // always, there is only one field
    }

    /// <inheritdoc />
    public NextScreen? RunFrame()
    {
        if (_display.IsCloseRequested || IsKeyPressed(KeyboardKey.Escape)) return NextScreen.Quit;
        _display.Update();

        float unit = UiLayout.Unit, x = UiLayout.Margin, y = 40 * unit, width = 58 * unit;
        _field.Area = new Rectangle(x, y, width, 9 * unit);
        _continue.Area = new Rectangle(x, y + 12 * unit, 30 * unit, 8 * unit);
        _field.ReadKeyboard();

        bool isValid = false;
        if (_field.IsEntered || _continue.IsClicked)
        {
            isValid = _field.Text.Trim().Length >= MIN_LENGTH;
            _error = isValid ? "" : $"Le pseudo doit contenir au moins {MIN_LENGTH} caractères";
        }
        SetMouseCursor(_continue.CheckCollision(GetMousePosition()) ? MouseCursor.PointingHand : MouseCursor.Default);

        BeginDrawing();
        _scene.Draw(UiLayout.RightOf(new Rectangle(x, y, width, 0)), false);
        DrawRectangleGradientH(0, 0, (int)(x + width * 1.6f), GetScreenHeight(), UiColors.Panel, ColorAlpha(UiColors.Panel, 0));
        _title.Draw(x, x, 8 * unit);
        UiText.Draw("Choisissez votre pseudo", x, y - 8 * unit, 4.6f * unit, UiColors.Text);
        _field.Draw();
        _continue.Draw();
        UiText.Draw(_error, x, y + 23 * unit, 3 * unit, UiColors.Error);
        EndDrawing();

        if (!isValid) return null;
        _nickname.Save(_field.Text.Trim());
        return NextScreen.Launcher;
    }

    /// <inheritdoc />
    public void Unload()
    {
        SetMouseCursor(MouseCursor.Default);
    }

    /// <inheritdoc />
    public TextField? FindTextField(Vector2 point)
    {
        return _field.CheckCollision(point) ? _field : null;
    }
}
