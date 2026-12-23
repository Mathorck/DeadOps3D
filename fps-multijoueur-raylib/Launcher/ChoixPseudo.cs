using DeadOpsArcade3D.Game.GameElement;
using DeadOpsArcade3D.Launcher.LauncherElement;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Launcher;

/// <summary>
///     Premier écran : choix du pseudo. Il est gardé pour la prochaine fois
/// </summary>
public static class ChoixPseudo
{
    private const string FICHIER = "pseudo.txt";
    private const string TITRE = "Bienvenue !";
    private const int MIN = 3, MAX = 25;

    public static void Start()
    {
        InitWindow(GetScreenWidth(), GetScreenHeight(), "Dead Ops 3D");
        SetTargetFPS(60);

        int largeur = GetScreenWidth() / 2, hauteur = GetScreenHeight() / 10, police = GetScreenHeight() / 30;
        float x = (GetScreenWidth() - largeur) * 0.5f, y = GetScreenHeight() * 0.42f;

        InputButton champ = new(new Rectangle(x, y, largeur, hauteur), "Pseudo", MAX, Color.LightGray,
            Color.Black, Color.Black, Color.LightGray, Color.Black, Color.Black, false);
        champ.inputText = Charger();
        Boutton jouer = new(new Rectangle(x, y + hauteur + police, largeur, hauteur), "JOUER", Color.Blue, Color.White, Color.DarkBlue, Color.White);
        string erreur = "";
        bool valide = false;

        while (!valide && !WindowShouldClose())
        {
            champ.CheckCollision(champ.rectangle.Position + champ.rectangle.Size / 2); // toujours actif, il n'y a qu'un champ
            for (int touche = GetCharPressed(); touche > 0; touche = GetCharPressed())
                if (touche is not (',' or ';' or '|')) // séparateurs des messages réseau
                    champ.AddChar((char)touche);
            if (IsKeyPressed(KeyboardKey.Backspace) || IsKeyPressedRepeat(KeyboardKey.Backspace))
                champ.RemoveChar();

            bool survol = jouer.CheckCollision(GetMousePosition());
            SetMouseCursor(survol ? MouseCursor.PointingHand : MouseCursor.Default);

            if (IsKeyPressed(KeyboardKey.Enter) || (survol && IsMouseButtonReleased(MouseButton.Left)))
            {
                valide = champ.inputText.Trim().Length >= MIN;
                erreur = valide ? "" : $"Le pseudo doit contenir au moins {MIN} caractères";
            }

            BeginDrawing();
            ClearBackground(Color.RayWhite);
            int titre = GetScreenHeight() / 7;
            DrawText(TITRE, (GetScreenWidth() - MeasureText(TITRE, titre)) / 2, GetScreenHeight() / 7, titre, Color.Black);
            champ.Draw();
            champ.DrawBorder(1);
            jouer.Draw();
            DrawText(erreur, (GetScreenWidth() - MeasureText(erreur, police)) / 2, (int)(y + 2 * hauteur + 2 * police), police, Color.Red);
            EndDrawing();
        }

        CloseWindow();
        if (!valide) return;

        Player.Nom = champ.inputText.Trim();
        Enregistrer(Player.Nom);
        Launcher.Init();
    }

    private static string Charger()
    {
        try
        {
            string pseudo = File.Exists(FICHIER) ? File.ReadAllText(FICHIER).Trim() : "";
            return pseudo.Length > MAX ? pseudo[..MAX] : pseudo;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return "";
        }
    }

    private static void Enregistrer(string pseudo)
    {
        try
        {
            File.WriteAllText(FICHIER, pseudo);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Tant pis, il faudra le retaper la prochaine fois
        }
    }
}
