using DeadOpsArcade3D.Game.GameElement;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Game;

/// <summary>
///     Boucle principale : lit les touches, fait avancer la logique (GameLogic) puis dessine (GameRenderer).
///     La logique tourne à 60 étapes par seconde, le dessin aussi vite que l'écran le permet
/// </summary>
public static class GameLoop
{
    /// <summary>Variable qui dit si la fenêtre devrait se fermer </summary>
    public static bool ferme;

    // sera sûrement mise dans les param
    public static float sensibilite = 0.05f;
    public const float MIN_SENSI = 0.1f, MAX_SENSI = 10;

    private static Entrees entrees = new();

    /// <summary>
    ///     Démarre le jeu
    /// </summary>
    public static void StartGame()
    {
        SetConfigFlags(ConfigFlags.VSyncHint);
        InitWindow(GetScreenWidth(), GetScreenHeight(), "Dead Ops 3D");
        SetExitKey(KeyboardKey.Null); // ESC ouvre les paramètres
        ToggleFullscreen();
        SetTargetFPS(Math.Max(60, GetMonitorRefreshRate(GetCurrentMonitor())));
        InitAudioDevice();

        Image imageMap = LoadImage("./ressources/textures/Map.png");
        Map.Init(LireMurs(imageMap));
        GameLogic.Init();
        GameRenderer.Init(imageMap);
        UnloadImage(imageMap);
        DisableCursor();

        float retard = 0;
        while (!ferme)
        {
            LireTouches();

            // Maximum 0.1 s d'un coup, pour ne pas s'emballer après un blocage
            retard = Math.Min(retard + GetFrameTime(), 0.1f);
            while (retard >= GameLogic.PAS)
            {
                GameLogic.Update(entrees, Gui.IsParamOppended);
                OublierAppuis();
                retard -= GameLogic.PAS;
            }

            GameRenderer.Dessiner(retard / GameLogic.PAS);

            if (WindowShouldClose()) ferme = true;
        }

        GameRenderer.Unload();
        CloseAudioDevice();
        CloseWindow();
        File.WriteAllText("sensi.txt", sensibilite + Environment.NewLine);
        Environment.Exit(0);
    }

    /// <summary>Un pixel blanc est un mur</summary>
    private static bool[,] LireMurs(Image image)
    {
        bool[,] murs = new bool[image.Width, image.Height];
        for (int x = 0; x < image.Width; x++)
        for (int y = 0; y < image.Height; y++)
            murs[x, y] = GetImageColor(image, x, y).R == 255;
        return murs;
    }

    private static void LireTouches()
    {
        if (IsKeyPressed(KeyboardKey.F11))
            ToggleFullscreen();

        Gui.IsTabOppened = IsKeyDown(KeyboardKey.Tab);

        if (IsKeyPressed(KeyboardKey.Escape))
        {
            Gui.IsParamOppended = !Gui.IsParamOppended;
            if (Gui.IsParamOppended) EnableCursor();
            else DisableCursor();
        }

        if (Gui.IsParamOppended)
        {
            entrees = new Entrees();
            return;
        }

        GameLogic.Regarder(GetMouseDelta().X * sensibilite, GetMouseDelta().Y * sensibilite);

        entrees.Avancer = IsKeyDown(KeyboardKey.W);
        entrees.Reculer = IsKeyDown(KeyboardKey.S);
        entrees.Gauche = IsKeyDown(KeyboardKey.A);
        entrees.Droite = IsKeyDown(KeyboardKey.D);
        entrees.Sprint = IsKeyDown(KeyboardKey.LeftShift);

        // Un appui est gardé jusqu'à la prochaine étape de logique, sinon il pourrait être perdu
        entrees.Sauter |= IsKeyPressed(KeyboardKey.Space);
        entrees.Tirer |= IsMouseButtonPressed(MouseButton.Left);
        entrees.Recharger |= IsKeyPressed(KeyboardKey.R);
        entrees.Emote = IsKeyDown(KeyboardKey.LeftControl) ? LireEmote() : -1;
    }

    private static int LireEmote()
    {
        if (IsKeyDown(KeyboardKey.One)) return Anim.DANSE;
        if (IsKeyDown(KeyboardKey.Two)) return Anim.POUCE;
        if (IsKeyDown(KeyboardKey.Three)) return Anim.SAUTER_MARCHE;
        if (IsKeyDown(KeyboardKey.Four)) return Anim.SALUT;
        if (IsKeyDown(KeyboardKey.Five)) return Anim.NON;
        if (IsKeyDown(KeyboardKey.Six)) return Anim.OUI;
        return -1;
    }

    private static void OublierAppuis()
    {
        entrees.Sauter = entrees.Tirer = entrees.Recharger = false;
    }
}
