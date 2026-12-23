namespace DeadOpsArcade3D.Screens;

using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Renderables.Widgets;
using DeadOpsArcade3D.Services.Settings;
using static Raylib_cs.Raylib;

/// <summary>
///     First screen: nickname. It is remembered for next time
/// </summary>
public class NicknameScreen : IScreen
{
    private const string TITLE = "Bienvenue !";
    private const int MIN_LENGTH = 3;

    private readonly INicknameService _nickname;
    private readonly IDisplayService _display;
    private readonly TextField _field = new("Pseudo", NicknameService.MAX_LENGTH, Color.Black);
    private readonly Button _play = new("JOUER", Color.Blue, Color.DarkBlue, Color.White);

    /// <summary>Creates the screen</summary>
    public NicknameScreen(INicknameService nickname, IDisplayService display)
    {
        _nickname = nickname;
        _display = display;
    }

    /// <inheritdoc />
    public NextScreen Show()
    {
        _nickname.Load();
        _field.Text = _nickname.Nickname;
        string error = "";
        bool valid = false;

        while (!valid)
        {
            if (WindowShouldClose() || IsKeyPressed(KeyboardKey.Escape)) return NextScreen.Quit;
            _display.Update();

            // Computed every frame, because the size of the window can change
            int width = GetScreenWidth() / 2, height = GetScreenHeight() / 10, fontSize = GetScreenHeight() / 30;
            float x = (GetScreenWidth() - width) * 0.5f, y = GetScreenHeight() * 0.42f;
            _field.Area = new Rectangle(x, y, width, height);
            _play.Area = new Rectangle(x, y + height + fontSize, width, height);

            _field.CheckCollision(_field.Area.Position + _field.Area.Size / 2); // always active, there is only one field
            for (int key = GetCharPressed(); key > 0; key = GetCharPressed())
                if (key is not (',' or ';' or '|')) // separators used in network messages
                    _field.AddChar((char)key);
            if (IsKeyPressed(KeyboardKey.Backspace) || IsKeyPressedRepeat(KeyboardKey.Backspace))
                _field.RemoveChar();

            bool hovered = _play.CheckCollision(GetMousePosition());
            SetMouseCursor(hovered ? MouseCursor.PointingHand : MouseCursor.Default);

            if (IsKeyPressed(KeyboardKey.Enter) || (hovered && IsMouseButtonReleased(MouseButton.Left)))
            {
                valid = _field.Text.Trim().Length >= MIN_LENGTH;
                error = valid ? "" : $"Le pseudo doit contenir au moins {MIN_LENGTH} caractères";
            }

            BeginDrawing();
            ClearBackground(Color.RayWhite);
            int titleSize = Math.Min(GetScreenHeight() / 7, GetScreenWidth() / 10);
            DrawText(TITLE, (GetScreenWidth() - MeasureText(TITLE, titleSize)) / 2, GetScreenHeight() / 7, titleSize, Color.Black);
            _field.Draw();
            _field.DrawBorder(1);
            _play.Draw();
            DrawText(error, (GetScreenWidth() - MeasureText(error, fontSize)) / 2, (int)(y + 2 * height + 2 * fontSize), fontSize, Color.Red);
            EndDrawing();
        }

        _nickname.Save(_field.Text.Trim());
        return NextScreen.Launcher;
    }
}
