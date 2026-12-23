using System.Net.Sockets;
using DeadOpsArcade3D.Game.GameElement;
using DeadOpsArcade3D.Launcher.LauncherElement;
using DeadOpsArcade3D.Multiplayer;
using DeadOpsArcade3D.Options;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Launcher;

public class Launcher
{
    private static LauncherPage currentPage = LauncherPage.Play;

    private const int MAX_SERVERS_SHOWN = 10;

    // Computed every time, because the size of the window can change
    public static int FontSize => GetScreenWidth() / 50;
    public static int TopMenuHeight => FontSize * 2;
    public static int ServerWidth => GetScreenWidth() / 2;
    public static int ServerHeight => (int)(FontSize * 1.5);
    public static int SpaceBetweenServers => GetScreenHeight() / 75;

    private static readonly (LauncherPage Page, string Text)[] tabs =
    {
        (LauncherPage.Host, "Heberger"), (LauncherPage.Play, "Jouer"), (LauncherPage.Settings, "Paramètres")
    };

    /// <summary>Message shown at the bottom of the pages, for example when a connection failed</summary>
    public static string Error = "";

    private static LauncherResult? result;

    // Connection in progress, null if there is none
    private static Task<bool>? connection;
    private static string connectionHost = "";

    /// <summary>
    ///     Shows the launcher until the player joins a game or quits
    /// </summary>
    public static LauncherResult Show()
    {
        string serverName = "";
        using Discovery.Search search = new();

        while (result == null)
        {
            if (WindowShouldClose()) return LauncherResult.Quit;
            Display.Update();
            if (IsKeyPressed(KeyboardKey.Escape) && !SettingsMenu.IsWaitingForKey)
            {
                if (currentPage != LauncherPage.Settings) return LauncherResult.Quit;
                CloseSettings();
            }

            if (connection != null)
                WaitForConnection();
            else if (currentPage == LauncherPage.Host)
                Host(ref serverName);
            else if (currentPage == LauncherPage.Settings)
                Settings();
            else
                Play(search);
        }

        SetMouseCursor(MouseCursor.Default);
        return result.Value;
    }

    private static void Join(string host, int port)
    {
        Error = "";
        connectionHost = host;
        connection = Client.Connect(host, port);
    }

    /// <summary>The connection runs in the background, so the window never freezes</summary>
    private static void WaitForConnection()
    {
        Program.DrawMessage($"Connexion à {connectionHost}...", Color.RayWhite, Color.Gray);
        if (!connection!.IsCompleted) return;

        if (connection.Result) result = LauncherResult.Play;
        else Error = $"Connexion impossible à {connectionHost}";
        connection = null;
    }

    /// <summary>
    ///     Draws the buttons at the top, and changes page when one is clicked
    /// </summary>
    private static void TopButtons()
    {
        float x = (GetScreenWidth() - tabs.Sum(tab => CalculateButtonWidth(tab.Text))) / 2;
        MouseCursor cursor = MouseCursor.Default;
        LauncherPage page = currentPage;
        foreach ((LauncherPage tabPage, string text) in tabs)
        {
            Rectangle button = new(x, 0, CalculateButtonWidth(text), TopMenuHeight);
            x += button.Width;
            DrawButton(button, tabPage == currentPage ? Color.Red : Color.Gray, text);
            if (!CheckCollisionPointRec(GetMousePosition(), button)) continue;
            cursor = MouseCursor.PointingHand;
            if (IsMouseButtonPressed(MouseButton.Left)) page = tabPage;
        }
        SetMouseCursor(cursor);

        if (currentPage == LauncherPage.Settings && page != LauncherPage.Settings) CloseSettings();
        currentPage = page;
    }

    private static void Settings()
    {
        BeginDrawing();
        ClearBackground(Color.RayWhite);
        TopButtons();
        if (currentPage == LauncherPage.Settings && SettingsMenu.Draw("Retour") == 0) CloseSettings();
        EndDrawing();
    }

    private static void CloseSettings()
    {
        SettingsMenu.Close();
        currentPage = LauncherPage.Play;
    }

    private static InputButton directJoin = new(new Rectangle(), "Direct Connect", 20, Color.LightGray,
        Color.Black, Color.Black, Color.LightGray, Color.Black, Color.Red, false);

    /// <summary>
    ///     Shows the "Jouer" (play) page
    /// </summary>
    private static void Play(Discovery.Search search)
    {
        BeginDrawing();
        ClearBackground(Color.RayWhite);
        TopButtons();

        MouseCursor mouseCursor = MouseCursor.Default;

        FoundServer[] servers = search.Servers;
        for (int i = 0; i < Math.Min(servers.Length, MAX_SERVERS_SHOWN); i++)
        {
            ServerObject row = new(servers[i], i);
            row.Draw();

            if (row.CheckCollision(GetMousePosition()))
            {
                mouseCursor = MouseCursor.PointingHand;
                if (IsMouseButtonPressed(MouseButton.Left))
                    Join(servers[i].Ip, servers[i].Port);
            }
        }

        if (servers.Length == 0)
        {
            string text = "Recherche de parties sur le réseau" + new string('.', (int)(GetTime() * 2) % 4);
            DrawText(text, (GetScreenWidth() - MeasureText(text, FontSize)) / 2, GetScreenHeight() / 3, FontSize, Color.Gray);
        }
        DrawError();
        DrawHelp();
        directJoin.rectangle = new Rectangle(GetScreenWidth() * 0.24f, GetScreenHeight() * 0.86f, GetScreenWidth() * 0.47f, GetScreenHeight() * 0.1f);
        directJoin.Draw();
        if (directJoin.CheckCollision(GetMousePosition()))
        {
            int key = GetCharPressed();
            SetMouseCursor(MouseCursor.IBeam);
            
            directJoin.DrawBorder(1);
            
            if (key > 0)
                directJoin.AddChar((char)key);
            
            if (IsKeyPressed(KeyboardKey.Backspace))
                directJoin.RemoveChar();

            if (IsKeyPressed(KeyboardKey.Enter))
                Join(directJoin.inputText.Trim(), Program.DEFAULT_PORT);
                
        }
        SetMouseCursor(mouseCursor);
        EndDrawing();
    }
    
    private static bool serverOnly = false;

    /// <summary>
    ///     Shows the "Heberger" (host) page
    /// </summary>
    /// <param name="serverName">Name typed for the server</param>
    private static void Host(ref string serverName)
    {
        Rectangle textBox = new(GetScreenWidth() * 0.11f, GetScreenHeight() * 0.5f - 25, GetScreenWidth() * 0.78f, 50);
        Rectangle serverOnlyRec = new(50, GetScreenHeight() - 100, 50, 50);
        int framesCounter = 0;
        int key = GetCharPressed();

        if (key >= 32 && key <= 125 && serverName.Count() < MAX_INPUT_CHARS_NAME)
            serverName += (char)key; // Add a character

        if (IsKeyPressed(KeyboardKey.Backspace))
            if (serverName.Count() > 0)
                serverName = serverName.Substring(0, serverName.Count() - 1); // Remove the last character

        framesCounter++;

        BeginDrawing();
        ClearBackground(Color.RayWhite);

        TopButtons();
        DrawError();
        DrawHelp();

        DrawText(
            "ENTREZ LE NOM DU SERVEUR",
            GetScreenWidth() / 2 - MeasureText("ENTREZ LE NOM DU SERVEUR", 20) / 2,
            GetScreenHeight() / 2 - 100 / 2,
            20,
            Color.Gray
        );

        DrawRectangleRec(textBox, Color.LightGray);
        DrawRectangleLines((int)textBox.X, (int)textBox.Y, (int)textBox.Width, (int)textBox.Height, Color.Red);

        DrawText(serverName, (int)textBox.X + 5, (int)textBox.Y + 8, 40, Color.Maroon);

        DrawText(
            $"CARACTÈRES ENTRÉS : {serverName.Count()}/{MAX_INPUT_CHARS_NAME}",
            GetScreenWidth() / 2 - MeasureText($"CARACTÈRES ENTRÉS : {serverName.Count()}/{MAX_INPUT_CHARS_NAME}", 20) / 2,
            GetScreenHeight() / 2 - 20 / 2 + 50,
            20,
            Color.DarkGray
        );

        if (serverName.Count() < MAX_INPUT_CHARS_NAME)
        {
            if (framesCounter / 20 % 2 == 0)
                DrawText("_", (int)textBox.X + 8 + MeasureText(serverName, 40), (int)textBox.Y + 12, 40, Color.Maroon);
        }
        else
        {
            DrawText("Appuyez sur RETOUR pour supprimer des caractères...",
                GetScreenWidth() / 2 - MeasureText("Appuyez sur RETOUR pour supprimer des caractères...", 20) / 2,
                GetScreenHeight() / 2 - 300, 20, Color.Gray);
        }
        
        // Server only
        if (serverOnly)
            DrawRectangleRec(serverOnlyRec, Color.Blue);
        DrawRectangleLines((int)serverOnlyRec.X, (int)serverOnlyRec.Y, (int)serverOnlyRec.Width, (int)serverOnlyRec.Height, Color.Black);
        DrawText("Server Only",(int)(serverOnlyRec.X+ serverOnlyRec.Width + 10), (int)(serverOnlyRec.Y), 40, Color.Red);

        EndDrawing();
        
        if (CheckCollisionPointRec(GetMousePosition(),serverOnlyRec) && IsMouseButtonPressed(MouseButton.Left))
            serverOnly = !serverOnly;

        if (IsKeyPressed(KeyboardKey.Enter))
        {
            string name = string.IsNullOrWhiteSpace(serverName) ? $"Partie de {Player.Name}" : serverName;
            try
            {
                Server.StartServer(Program.DEFAULT_PORT, name);
            }
            catch (SocketException)
            {
                Error = "Impossible d'héberger : une partie est déjà ouverte sur ce PC";
                return;
            }

            if (serverOnly) result = LauncherResult.ServerOnly;
            else Join("127.0.0.1", Program.DEFAULT_PORT);
        }
    }

    private static void DrawHelp()
    {
        const string HELP = "Échap : quitter   F11 : fenêtre";
        int size = FontSize / 2;
        DrawText(HELP, GetScreenWidth() - MeasureText(HELP, size) - size, GetScreenHeight() - 2 * size, size, Color.Gray);
    }

    private static void DrawError()
    {
        DrawText(Error, (GetScreenWidth() - MeasureText(Error, FontSize)) / 2, GetScreenHeight() * 3 / 4, FontSize, Color.Red);
    }

    /// <summary>
    ///     Draws a button with a text
    /// </summary>
    /// <param name="button">Rectangle of the button</param>
    /// <param name="color">Colour of the button</param>
    /// <param name="text">Text of the button</param>
    private static void DrawButton(Rectangle button, Color color, string text)
    {
        DrawRectangleRec(button, color);
        DrawText(
            text,
            (int)(button.X + button.Width / 2 - MeasureText(text, FontSize) / 2),
            (int)(button.Y + button.Height / 2 - FontSize / 2),
            FontSize,
            Color.Black
        );
    }

    /// <summary>
    ///     Computes the width of the button from its text
    /// </summary>
    /// <param name="text">Text of the button</param>
    /// <returns>Width of the button</returns>
    private static float CalculateButtonWidth(string text)
    {
        return MeasureText(text, FontSize) + 2 * FontSize;
    }

    #region Constants

    private const int MAX_INPUT_CHARS_NAME = Discovery.MAX_NAME_LENGTH;

    #endregion
}