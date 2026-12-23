namespace DeadOpsArcade3D.Screens;

using System.Net.Sockets;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Models.Settings;
using DeadOpsArcade3D.Renderables.Widgets;
using static Raylib_cs.Raylib;

/// <summary>Hosts or joins a game, and changes the settings</summary>
public class LauncherScreen : IScreen
{
    private const int MAX_SERVERS_SHOWN = 10;

    private readonly IDisplayService _display;
    private readonly INicknameService _nickname;
    private readonly IClientService _client;
    private readonly IServerService _server;
    private readonly IDiscoveryService _discovery;
    private readonly SettingsMenu _settingsMenu;
    private readonly SkinSelector _skinSelector;
    private readonly TextField _directJoin = new("Direct Connect", 20, Color.Red);
    private LauncherPage _currentPage = LauncherPage.Play;

    private static readonly (LauncherPage Page, string Text)[] _tabs =
    {
        (LauncherPage.Host, "Heberger"), (LauncherPage.Play, "Jouer"), (LauncherPage.Skin, "Personnage"), (LauncherPage.Settings, "Paramètres")
    };

    // Message shown at the bottom of the pages, for example when a connection failed
    private string _error;

    private NextScreen? _result;

    // Connection in progress, null if there is none
    private Task<bool>? _connection;
    private string _connectionHost = "";

    private bool _serverOnly;

    /// <summary>Creates the launcher</summary>
    /// <param name="display">Window</param>
    /// <param name="nickname">Name of the player</param>
    /// <param name="client">Used to join a game</param>
    /// <param name="server">Used to host a game</param>
    /// <param name="discovery">Finds the games on the network</param>
    /// <param name="settingsMenu">Menu with a single button, to go back</param>
    /// <param name="skinSelector">Chooses the character</param>
    /// <param name="message">Message to show first, empty if there is none</param>
    public LauncherScreen(IDisplayService display, INicknameService nickname, IClientService client, IServerService server,
        IDiscoveryService discovery, SettingsMenu settingsMenu, SkinSelector skinSelector, string message)
    {
        _display = display;
        _nickname = nickname;
        _client = client;
        _server = server;
        _discovery = discovery;
        _settingsMenu = settingsMenu;
        _skinSelector = skinSelector;
        _error = message;
    }

    /// <inheritdoc />
    public NextScreen Show()
    {
        NextScreen next = Run();
        _skinSelector.Unload();
        SetMouseCursor(MouseCursor.Default);
        return next;
    }

    private NextScreen Run()
    {
        string serverName = "";
        using IDiscoverySearch search = _discovery.StartSearch();

        while (_result == null)
        {
            if (WindowShouldClose()) return NextScreen.Quit;
            _display.Update();
            if (IsKeyPressed(KeyboardKey.Escape) && !_settingsMenu.IsWaitingForKey)
            {
                if (_currentPage == LauncherPage.Settings) CloseSettings();
                else if (_currentPage == LauncherPage.Skin) _currentPage = LauncherPage.Play;
                else return NextScreen.Quit;
            }

            if (_connection != null)
                WaitForConnection();
            else if (_currentPage == LauncherPage.Host)
                Host(ref serverName);
            else if (_currentPage == LauncherPage.Settings)
                Settings();
            else if (_currentPage == LauncherPage.Skin)
                Skin();
            else
                Play(search);
        }

        return _result.Value;
    }

    private void Join(string host, int port)
    {
        _error = "";
        _connectionHost = host;
        _connection = _client.Connect(host, port);
    }

    /// <summary>The connection runs in the background, so the window never freezes</summary>
    private void WaitForConnection()
    {
        FullScreenMessage.Draw($"Connexion à {_connectionHost}...", Color.RayWhite, Color.Gray);
        if (!_connection!.IsCompleted) return;

        if (_connection.Result) _result = NextScreen.Game;
        else _error = $"Connexion impossible à {_connectionHost}";
        _connection = null;
    }

    /// <summary>
    ///     Draws the buttons at the top, and changes page when one is clicked
    /// </summary>
    private void TopButtons()
    {
        float x = (GetScreenWidth() - _tabs.Sum(tab => CalculateButtonWidth(tab.Text))) / 2;
        MouseCursor cursor = MouseCursor.Default;
        LauncherPage page = _currentPage;
        foreach ((LauncherPage tabPage, string text) in _tabs)
        {
            Rectangle button = new(x, 0, CalculateButtonWidth(text), WidgetLayout.TopMenuHeight);
            x += button.Width;
            DrawButton(button, tabPage == _currentPage ? Color.Red : Color.Gray, text);
            if (!CheckCollisionPointRec(GetMousePosition(), button)) continue;
            cursor = MouseCursor.PointingHand;
            if (IsMouseButtonPressed(MouseButton.Left)) page = tabPage;
        }
        SetMouseCursor(cursor);

        if (_currentPage == LauncherPage.Settings && page != LauncherPage.Settings) CloseSettings();
        _currentPage = page;
    }

    private void Settings()
    {
        BeginDrawing();
        ClearBackground(Color.RayWhite);
        TopButtons();
        if (_currentPage == LauncherPage.Settings)
        {
            _settingsMenu.Draw();
            if (_settingsMenu.ClickedButton == 0) CloseSettings();
        }
        EndDrawing();
    }

    /// <summary>
    ///     Shows the "Personnage" (character) page
    /// </summary>
    private void Skin()
    {
        BeginDrawing();
        ClearBackground(Color.Black);
        _skinSelector.Draw();
        TopButtons();
        if (_skinSelector.CheckCollision(GetMousePosition())) SetMouseCursor(MouseCursor.PointingHand);
        EndDrawing();
    }

    private void CloseSettings()
    {
        _settingsMenu.Close();
        _currentPage = LauncherPage.Play;
    }

    /// <summary>
    ///     Shows the "Jouer" (play) page
    /// </summary>
    private void Play(IDiscoverySearch search)
    {
        BeginDrawing();
        ClearBackground(Color.RayWhite);
        TopButtons();

        MouseCursor mouseCursor = MouseCursor.Default;

        DtoFoundServer[] servers = search.Servers;
        for (int i = 0; i < Math.Min(servers.Length, MAX_SERVERS_SHOWN); i++)
        {
            ServerRow row = new(servers[i], i);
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
            DrawText(text, (GetScreenWidth() - MeasureText(text, WidgetLayout.FontSize)) / 2, GetScreenHeight() / 3, WidgetLayout.FontSize, Color.Gray);
        }
        DrawError();
        DrawHelp();
        _directJoin.Area = new Rectangle(GetScreenWidth() * 0.24f, GetScreenHeight() * 0.86f, GetScreenWidth() * 0.47f, GetScreenHeight() * 0.1f);
        _directJoin.Draw();
        if (_directJoin.CheckCollision(GetMousePosition()))
        {
            int key = GetCharPressed();
            SetMouseCursor(MouseCursor.IBeam);

            _directJoin.DrawBorder(1);

            if (key > 0)
                _directJoin.AddChar((char)key);

            if (IsKeyPressed(KeyboardKey.Backspace))
                _directJoin.RemoveChar();

            if (IsKeyPressed(KeyboardKey.Enter))
                Join(_directJoin.Text.Trim(), NetworkSettings.GAME_PORT);
        }
        SetMouseCursor(mouseCursor);
        EndDrawing();
    }

    /// <summary>
    ///     Shows the "Heberger" (host) page
    /// </summary>
    /// <param name="serverName">Name typed for the server</param>
    private void Host(ref string serverName)
    {
        Rectangle textBox = new(GetScreenWidth() * 0.11f, GetScreenHeight() * 0.5f - 25, GetScreenWidth() * 0.78f, 50);
        Rectangle serverOnlyRec = new(50, GetScreenHeight() - 100, 50, 50);
        int framesCounter = 0;
        int key = GetCharPressed();

        if (key >= 32 && key <= 125 && serverName.Count() < NetworkSettings.MAX_SERVER_NAME_LENGTH)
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
            $"CARACTÈRES ENTRÉS : {serverName.Count()}/{NetworkSettings.MAX_SERVER_NAME_LENGTH}",
            GetScreenWidth() / 2 - MeasureText($"CARACTÈRES ENTRÉS : {serverName.Count()}/{NetworkSettings.MAX_SERVER_NAME_LENGTH}", 20) / 2,
            GetScreenHeight() / 2 - 20 / 2 + 50,
            20,
            Color.DarkGray
        );

        if (serverName.Count() < NetworkSettings.MAX_SERVER_NAME_LENGTH)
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
        if (_serverOnly)
            DrawRectangleRec(serverOnlyRec, Color.Blue);
        DrawRectangleLines((int)serverOnlyRec.X, (int)serverOnlyRec.Y, (int)serverOnlyRec.Width, (int)serverOnlyRec.Height, Color.Black);
        DrawText("Server Only",(int)(serverOnlyRec.X+ serverOnlyRec.Width + 10), (int)(serverOnlyRec.Y), 40, Color.Red);

        EndDrawing();

        if (CheckCollisionPointRec(GetMousePosition(),serverOnlyRec) && IsMouseButtonPressed(MouseButton.Left))
            _serverOnly = !_serverOnly;

        if (IsKeyPressed(KeyboardKey.Enter))
        {
            string name = string.IsNullOrWhiteSpace(serverName) ? $"Partie de {_nickname.Nickname}" : serverName;
            try
            {
                _server.Start(NetworkSettings.GAME_PORT, name);
            }
            catch (SocketException)
            {
                _error = "Impossible d'héberger : une partie est déjà ouverte sur ce PC";
                return;
            }

            if (_serverOnly) _result = NextScreen.ServerOnly;
            else Join("127.0.0.1", NetworkSettings.GAME_PORT);
        }
    }

    private void DrawHelp()
    {
        const string HELP = "Échap : quitter   F11 : fenêtre";
        int size = WidgetLayout.FontSize / 2;
        DrawText(HELP, GetScreenWidth() - MeasureText(HELP, size) - size, GetScreenHeight() - 2 * size, size, Color.Gray);
    }

    private void DrawError()
    {
        DrawText(_error, (GetScreenWidth() - MeasureText(_error, WidgetLayout.FontSize)) / 2, GetScreenHeight() * 3 / 4, WidgetLayout.FontSize, Color.Red);
    }

    /// <summary>
    ///     Draws a button with a text
    /// </summary>
    /// <param name="button">Rectangle of the button</param>
    /// <param name="color">Colour of the button</param>
    /// <param name="text">Text of the button</param>
    private void DrawButton(Rectangle button, Color color, string text)
    {
        DrawRectangleRec(button, color);
        DrawText(
            text,
            (int)(button.X + button.Width / 2 - MeasureText(text, WidgetLayout.FontSize) / 2),
            (int)(button.Y + button.Height / 2 - WidgetLayout.FontSize / 2),
            WidgetLayout.FontSize,
            Color.Black
        );
    }

    /// <summary>
    ///     Computes the width of the button from its text
    /// </summary>
    /// <param name="text">Text of the button</param>
    /// <returns>Width of the button</returns>
    private float CalculateButtonWidth(string text)
    {
        return MeasureText(text, WidgetLayout.FontSize) + 2 * WidgetLayout.FontSize;
    }
}
