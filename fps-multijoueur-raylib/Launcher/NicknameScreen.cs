using DeadOpsArcade3D.Game.GameElement;
using DeadOpsArcade3D.Launcher.LauncherElement;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Launcher;

/// <summary>
///     First screen: nickname. It is remembered for next time
/// </summary>
public static class NicknameScreen
{
    private const string FILE = "nickname.txt";
    private const string TITLE = "Bienvenue !";
    private const int MIN = 3, MAX = 25;

    public static void Start()
    {
        InitWindow(GetScreenWidth(), GetScreenHeight(), "Dead Ops 3D");
        SetTargetFPS(60);

        int width = GetScreenWidth() / 2, height = GetScreenHeight() / 10, fontSize = GetScreenHeight() / 30;
        float x = (GetScreenWidth() - width) * 0.5f, y = GetScreenHeight() * 0.42f;

        InputButton fieldOfView = new(new Rectangle(x, y, width, height), "Pseudo", MAX, Color.LightGray,
            Color.Black, Color.Black, Color.LightGray, Color.Black, Color.Black, false);
        fieldOfView.inputText = Load();
        Button play = new(new Rectangle(x, y + height + fontSize, width, height), "JOUER", Color.Blue, Color.White, Color.DarkBlue, Color.White);
        string error = "";
        bool valid = false;

        while (!valid && !WindowShouldClose())
        {
            fieldOfView.CheckCollision(fieldOfView.rectangle.Position + fieldOfView.rectangle.Size / 2); // always active, there is only one field
            for (int key = GetCharPressed(); key > 0; key = GetCharPressed())
                if (key is not (',' or ';' or '|')) // separators used in network messages
                    fieldOfView.AddChar((char)key);
            if (IsKeyPressed(KeyboardKey.Backspace) || IsKeyPressedRepeat(KeyboardKey.Backspace))
                fieldOfView.RemoveChar();

            bool hovered = play.CheckCollision(GetMousePosition());
            SetMouseCursor(hovered ? MouseCursor.PointingHand : MouseCursor.Default);

            if (IsKeyPressed(KeyboardKey.Enter) || (hovered && IsMouseButtonReleased(MouseButton.Left)))
            {
                valid = fieldOfView.inputText.Trim().Length >= MIN;
                error = valid ? "" : $"Le pseudo doit contenir au moins {MIN} caractères";
            }

            BeginDrawing();
            ClearBackground(Color.RayWhite);
            int titleSize = GetScreenHeight() / 7;
            DrawText(TITLE, (GetScreenWidth() - MeasureText(TITLE, titleSize)) / 2, GetScreenHeight() / 7, titleSize, Color.Black);
            fieldOfView.Draw();
            fieldOfView.DrawBorder(1);
            play.Draw();
            DrawText(error, (GetScreenWidth() - MeasureText(error, fontSize)) / 2, (int)(y + 2 * height + 2 * fontSize), fontSize, Color.Red);
            EndDrawing();
        }

        CloseWindow();
        if (!valid) return;

        Player.Name = fieldOfView.inputText.Trim();
        Save(Player.Name);
        Launcher.Init();
    }

    private static string Load()
    {
        try
        {
            string nickname = File.Exists(FILE) ? File.ReadAllText(FILE).Trim() : "";
            return nickname.Length > MAX ? nickname[..MAX] : nickname;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return "";
        }
    }

    private static void Save(string nickname)
    {
        try
        {
            File.WriteAllText(FILE, nickname);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Too bad, it will have to be typed again next time
        }
    }
}
