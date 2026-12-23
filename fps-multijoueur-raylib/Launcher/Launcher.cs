using System.Net.Sockets;
using DeadOpsArcade3D.Game.GameElement;
using DeadOpsArcade3D.Launcher.LauncherElement;
using DeadOpsArcade3D.Multiplayer;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Launcher;

public class Launcher
{
    #region Buttons

    private static Rectangle recBack = new(0, 0, GetScreenWidth() / 15, GetScreenHeight() / 15);

    #endregion

    private static LauncherPage currentPage = LauncherPage.Play;

    public static int FONT_SIZE = GetScreenWidth() / 50, MAX_SERVERS_SHOWN = 10;

    private static readonly float BTN_HOST_WIDTH = CalculateButtonWidth(TEXT_HOST);

    private static float BTN_HOST_HEIGHT = (int)(FONT_SIZE * 1.5),
        BTN_PLAY_WIDTH = CalculateButtonWidth(TEXT_PLAY);

    private static readonly float BTN_PLAY_HEIGHT = FONT_SIZE * 2;

    public static int TopMenuHeight = TopButtons(TEXT_PLAY);
    public static int btnServerWidth = GetScreenWidth() / 2, btnServerHeight = (int)(FONT_SIZE * 1.5);
    public static int spaceBetweenServer = GetScreenHeight() / 75;

    /// <summary>
    ///     Buttons of the user interface
    /// </summary>
    private static readonly Rectangle btnPlay = CreateButton(TEXT_PLAY);

    private static readonly Rectangle btnHost = CreateButton(TEXT_HOST, btnPlay.X - BTN_HOST_WIDTH);

    /// <summary>Message shown at the bottom of the pages, for example when a connection failed</summary>
    public static string Error = "";

    /// <summary>
    ///     Starts the launcher
    /// </summary>
    public static void Init()
    {
        InitWindow(GetScreenWidth(), GetScreenHeight(), "Launcher");
        SetTargetFPS(60);

        bool close = false;
        bool joinServer = false;
        string joinIp = "127.0.0.1";
        int joinPort = Program.DEFAULT_PORT;
        string serverName = "";

        using Discovery.Search search = new();

        while (!WindowShouldClose() && !close)
        {
            ClearBackground(Color.RayWhite);
            switch (currentPage)
            {
                case LauncherPage.Host:
                    Host(ref serverName, ref close, ref joinServer);
                    break;

                case LauncherPage.Play:
                    Play(search, ref joinIp, ref joinPort, ref close, ref joinServer);
                    break;

                default:
                    close = true;
                    break;
            }
        }

        CloseWindow();
        search.Dispose();

        if (joinServer)
            Client.StartClient(joinIp, joinPort);
    }

    /// <summary>
    ///     Draws the top buttons depending on the active page
    /// </summary>
    /// <param name="BtnActive">Text of the active button</param>
    /// <returns>Height of the top menu</returns>
    private static int TopButtons(string BtnActive)
    {
        if (BtnActive == TEXT_PLAY)
        {
            DrawButton(btnPlay, Color.Red, TEXT_PLAY);
            DrawButton(btnHost, Color.Gray, TEXT_HOST);
        }
        else if (BtnActive == TEXT_HOST)
        {
            DrawButton(btnPlay, Color.Gray, TEXT_PLAY);
            DrawButton(btnHost, Color.Red, TEXT_HOST);
        }

        if (CheckCollisionPointRec(GetMousePosition(), btnPlay) ||
            CheckCollisionPointRec(GetMousePosition(), btnHost))
        {
            SetMouseCursor(MouseCursor.PointingHand);
            if (CheckCollisionPointRec(GetMousePosition(), btnPlay) && IsMouseButtonDown(MouseButton.Left))
            {
                currentPage = LauncherPage.Play;
            }
            else if (CheckCollisionPointRec(GetMousePosition(), btnHost) && IsMouseButtonDown(MouseButton.Left))
            {
                currentPage = LauncherPage.Host;
            }
        }
        else
        {
            SetMouseCursor(MouseCursor.Default);
        }

        return (int)BTN_PLAY_HEIGHT;
    }
    
    private static InputButton directJoin = new(new (300,GetScreenHeight()-100,600,75), "Direct Connect", 20, Color.LightGray,
        Color.Black, Color.Black, Color.LightGray, Color.Black, Color.Red, false);

    /// <summary>
    ///     Shows the "Jouer" (play) page
    /// </summary>
    /// <param name="close">Set to true to close the window</param>
    private static void Play(Discovery.Search search, ref string joinIp, ref int joinPort, ref bool close, ref bool joinServer)
    {
        BeginDrawing();
        TopButtons(TEXT_PLAY);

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
                {
                    close = true;
                    joinServer = true;
                    joinIp = servers[i].Ip;
                    joinPort = servers[i].Port;
                }
            }
        }

        if (servers.Length == 0)
        {
            string text = "Recherche de parties sur le réseau" + new string('.', (int)(GetTime() * 2) % 4);
            DrawText(text, (GetScreenWidth() - MeasureText(text, FONT_SIZE)) / 2, GetScreenHeight() / 3, FONT_SIZE, Color.Gray);
        }
        DrawError();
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
            {
                close = true;
                joinServer = true;
                joinIp = directJoin.inputText.Trim();
                joinPort = Program.DEFAULT_PORT;
            }
                
        }
        SetMouseCursor(mouseCursor);
        EndDrawing();
    }
    
    private static Rectangle serverOnlyRec = new Rectangle(50, GetScreenHeight()-100, 50,50);
    private static bool serverOnly = false;

    /// <summary>
    ///     Shows the "Heberger" (host) page
    /// </summary>
    /// <param name="serverName">Name typed for the server</param>
    /// <param name="close"></param>
    /// <param name="joinServer"></param>
    private static void Host(ref string serverName, ref bool close, ref bool joinServer)
    {
        Rectangle textBox = new(GetScreenWidth() * 0.5f - 500, GetScreenHeight() * 0.5f - 25, 1000, 50);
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

        TopButtons(TEXT_HOST);
        DrawError();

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

            close = true;
            joinServer = !serverOnly;
            if (serverOnly)
            {
                CloseWindow();
                Thread.Sleep(Timeout.Infinite); // the server runs in its own threads
            }
        }
    }

    private static void DrawError()
    {
        DrawText(Error, (GetScreenWidth() - MeasureText(Error, FONT_SIZE)) / 2, GetScreenHeight() * 3 / 4, FONT_SIZE, Color.Red);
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
            (int)(button.X + button.Width / 2 - MeasureText(text, FONT_SIZE) / 2),
            (int)(button.Y + button.Height / 2 - FONT_SIZE / 2),
            FONT_SIZE,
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
        return MeasureText(text, FONT_SIZE) + 2 * FONT_SIZE;
    }

    /// <summary>
    ///     Creates the rectangle of a button
    /// </summary>
    /// <param name="text">Text of the button</param>
    /// <param name="xPosition">Optional X position</param>
    /// <returns>Rectangle of the button</returns>
    private static Rectangle CreateButton(string text, float xPosition = -1)
    {
        return new Rectangle(
            xPosition == -1 ? GetScreenWidth() * 0.5f - CalculateButtonWidth(text) * 0.5f : xPosition,
            0,
            CalculateButtonWidth(text),
            BTN_PLAY_HEIGHT
        );
    }

    #region Constants

    /// <summary>
    ///     Button texts and other constants
    /// </summary>
    private const string TEXT_HOST = "Heberger", TEXT_PLAY = "Jouer"; // ↩


    private const int MAX_INPUT_CHARS_NAME = Discovery.MAX_NAME_LENGTH;

    #endregion
}