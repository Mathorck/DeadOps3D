namespace DeadOpsArcade3D.Screens;

using System.Net.Sockets;
using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Helpers;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Models.Settings;
using DeadOpsArcade3D.Renderables;
using DeadOpsArcade3D.Renderables.Widgets;
using static Raylib_cs.Raylib;

/// <summary>Hosts or joins a game, and changes the settings</summary>
public class LauncherScreen : IScreen
{
    private const int MAX_ADDRESS_LENGTH = 20;
    private const float HEADING_SIZE = 4.6f, TEXT_SIZE = 3f, SMALL_SIZE = 2.4f; // in units of the layout
    private const float ROW_HEIGHT = 6.5f, ROW_STEP = 7.3f;
    private const float MIN_STAGE_WIDTH = 24;

    private static readonly Color _playColor = UiColors.Cyan, _hostColor = UiColors.Orange, _skinColor = UiColors.Green, _settingsColor = UiColors.Pink;

    private readonly IDisplayService _display;
    private readonly IClientService _client;
    private readonly IServerStatusService _mainServer;
    private readonly IServerService? _server;
    private readonly IDiscoverySearch? _search;
    private readonly SettingsMenu _settingsMenu;
    private readonly SkinSelector _skinSelector;
    private readonly LauncherScene _scene;
    private readonly TitleSign _title;

    // The last item, "Quitter", has no page
    private readonly LauncherPage[] _pages;
    private readonly SideMenu _menu;
    private LauncherPage _currentPage = LauncherPage.Play;

    private readonly TextField _address = new("Adresse IP", MAX_ADDRESS_LENGTH, _playColor, character => character > ' ');
    private readonly Button _join = new("Rejoindre", _playColor);
    private readonly Button _joinMain = new("Rejoindre le serveur principal", _playColor);
    private int _firstServer;

    private readonly TextField _serverName;
    private readonly CheckBox _serverOnly = new("Serveur seul, sans jouer", _hostColor);
    private readonly Button _host = new("Héberger", _hostColor);
    private readonly Button _copyLink = new("Copier le lien");
    private readonly string? _localAddress;
    private bool _isLinkCopied;

    // Message shown at the bottom of the panel, for example when a connection failed
    private string _error;

    private NextScreen? _result;

    // Connection in progress, null if there is none
    private Task<bool>? _connection;
    private string _connectionHost = "";

    /// <summary>Creates the launcher</summary>
    /// <param name="display">Window</param>
    /// <param name="nickname">Name of the player</param>
    /// <param name="client">Used to join a game</param>
    /// <param name="server">Used to host a game, null in a browser</param>
    /// <param name="discovery">Finds the games on the network, null in a browser</param>
    /// <param name="settingsMenu">Menu without any button of its own</param>
    /// <param name="skinSelector">Chooses the character</param>
    /// <param name="scene">Background, already loaded</param>
    /// <param name="title">Name of the game</param>
    /// <param name="message">Message to show first, empty if there is none</param>
    /// <param name="address">Address already known, given by the link of the web version</param>
    /// <param name="mainServer">State of the main server</param>
    public LauncherScreen(IDisplayService display, INicknameService nickname, IClientService client, IServerService? server,
        IDiscoveryService? discovery, SettingsMenu settingsMenu, SkinSelector skinSelector, LauncherScene scene, TitleSign title,
        string message, string address, IServerStatusService mainServer)
    {
        _display = display;
        _mainServer = mainServer;
        _client = client;
        _server = server;
        _search = discovery?.StartSearch();
        _localAddress = IsWeb ? null : NetworkHelper.GetLocalAddress();
        _settingsMenu = settingsMenu;
        _skinSelector = skinSelector;
        _scene = scene;
        _title = title;
        _error = message;
        _address.Text = address;
        _serverName = new TextField($"Partie de {nickname.Nickname}", NetworkSettings.MAX_SERVER_NAME_LENGTH, _hostColor, character => character is >= ' ' and <= '}');

        List<(LauncherPage Page, string Text, Color Color)> items = new()
        {
            (LauncherPage.Play, "Jouer", _playColor), (LauncherPage.Skin, "Personnage", _skinColor), (LauncherPage.Settings, "Paramètres", _settingsColor)
        };
        if (!IsWeb) items.Insert(1, (LauncherPage.Host, "Héberger", _hostColor));
        _pages = items.Select(item => item.Page).ToArray();
        IEnumerable<(string, Color)> texts = items.Select(item => (item.Text, item.Color));
        if (display.HasWindow) texts = texts.Append(("Quitter", UiColors.Text));
        _menu = new SideMenu(texts.ToArray());
    }

    /// <summary>True in a browser, which can neither host a game nor find one by itself</summary>
    private bool IsWeb => _server == null;

    private bool IsOnline => _connectionHost == NetworkSettings.ONLINE_HOST;

    /// <inheritdoc />
    public NextScreen? RunFrame()
    {
        if (_display.IsCloseRequested) return NextScreen.Quit;
        _display.Update();

        if (_connection == null) ReadMenu();
        if (_result != null) return _result;

        MouseCursor cursor = MouseCursor.Default;
        BeginDrawing();
        DrawBackground();
        if (_connection != null)
            WaitForConnection();
        else
            cursor = DrawPage();
        EndDrawing();
        // The settings already choose the cursor when the mouse is over them
        if (_currentPage != LauncherPage.Settings || cursor != MouseCursor.Default) SetMouseCursor(cursor);
        return _result;
    }

    /// <inheritdoc />
    public void Unload()
    {
        if (_currentPage == LauncherPage.Settings) _settingsMenu.Close();
        _search?.Dispose();
        SetMouseCursor(MouseCursor.Default);
    }

    /// <inheritdoc />
    public TextField? FindTextField(Vector2 point)
    {
        return _connection == null && _currentPage == LauncherPage.Play && _address.CheckCollision(point) ? _address : null;
    }

    private void ReadMenu()
    {
        _menu.Current = Array.IndexOf(_pages, _currentPage);
        int item = _menu.ClickedItem;
        if (!_settingsMenu.IsWaitingForKey)
        {
            if (IsKeyPressed(KeyboardKey.Up)) item = Math.Max(_menu.Current - 1, 0);
            if (IsKeyPressed(KeyboardKey.Down)) item = Math.Min(_menu.Current + 1, _pages.Length - 1);
            if (IsKeyPressed(KeyboardKey.Escape))
            {
                if (_currentPage is LauncherPage.Settings or LauncherPage.Skin) item = 0;
                else _result = NextScreen.Quit;
            }
        }
        if (item < 0) return;
        if (item == _pages.Length) _result = NextScreen.Quit;
        else OpenPage(_pages[item]);
    }

    private void OpenPage(LauncherPage page)
    {
        if (page == _currentPage) return;
        if (_currentPage == LauncherPage.Settings) _settingsMenu.Close();
        _currentPage = page;
        _menu.Current = Array.IndexOf(_pages, page);
        _error = "";
        _isLinkCopied = false;
    }

    private void Join(string host)
    {
        _error = "";
        _connectionHost = host;
        _connection = _client.Connect(host, NetworkSettings.GAME_PORT);
    }

    /// <summary>The connection runs in the background, so the window never freezes</summary>
    private void WaitForConnection()
    {
        float unit = UiLayout.Unit;
        Rectangle panel = UiLayout.Panel;
        UiLayout.DrawCutRectangle(panel, 3 * unit, UiColors.Panel);
        string text = IsOnline ? "Connexion au serveur principal..." : $"Connexion à {_connectionHost}...";
        UiText.DrawCentered(text, panel, UiText.Fit(text, HEADING_SIZE * unit, panel.Width - 6 * unit), UiColors.Text);
        if (!_connection!.IsCompleted) return;

        if (_connection.IsCompletedSuccessfully && _connection.Result) _result = NextScreen.Game;
        else _error = IsOnline ? "Le serveur principal ne répond pas" : _display.IsNetworkBlocked ? "L'iPhone et l'iPad bloquent la connexion au PC" : $"Connexion impossible à {_connectionHost}";
        _connection = null;
    }

    #region Drawing

    /// <summary>The scene, the title and the menu, which are the same on every page</summary>
    private void DrawBackground()
    {
        float unit = UiLayout.Unit;
        bool isSkinPage = _currentPage == LauncherPage.Skin;
        Rectangle panel = _currentPage == LauncherPage.Settings ? UiLayout.WidePanel : UiLayout.Panel;
        Rectangle stage = isSkinPage ? UiLayout.Stage : UiLayout.RightOf(panel);
        if (stage.Width < MIN_STAGE_WIDTH * unit) stage.X += MIN_STAGE_WIDTH * unit; // no space: the character leaves the window
        _scene.Draw(stage, isSkinPage);

        // The menu must be readable over any wall
        DrawRectangleGradientH(0, 0, (int)(56 * unit), GetScreenHeight(), UiColors.Panel, ColorAlpha(UiColors.Panel, 0));
        _title.Draw(UiLayout.Margin, UiLayout.Margin, 8 * unit);
        _menu.Draw();
        if (!_display.HasWindow) return;
        float size = SMALL_SIZE * unit;
        UiText.Draw("F11 : plein écran ou fenêtre", UiLayout.Margin, GetScreenHeight() - UiLayout.Margin - size, size, UiColors.Dim);
    }

    /// <returns>Cursor to show</returns>
    private MouseCursor DrawPage()
    {
        bool isClickable = _currentPage switch
        {
            LauncherPage.Host => DrawHost(),
            LauncherPage.Settings => DrawSettings(),
            LauncherPage.Skin => DrawSkin(),
            _ => IsWeb ? DrawPlayWeb() : DrawPlay()
        };
        return isClickable || _menu.CheckCollision(GetMousePosition()) ? MouseCursor.PointingHand : MouseCursor.Default;
    }

    private bool DrawSettings()
    {
        _settingsMenu.Area = UiLayout.WidePanel;
        _settingsMenu.Draw();
        return false;
    }

    private bool DrawSkin()
    {
        _skinSelector.Draw();
        return _skinSelector.CheckCollision(GetMousePosition());
    }

    /// <summary>Shows the games of the network</summary>
    private bool DrawPlay()
    {
        float unit = UiLayout.Unit;
        Rectangle content = DrawPanel("Jouer");
        Rectangle direct = new(content.X, content.Y + content.Height - 8 * unit, content.Width, 8 * unit);
        bool isClickable = DrawAddress(direct) | DrawJoinMain(content);
        content.Y += 15.5f * unit;
        UiText.Draw("Parties sur le réseau", content.X, content.Y, TEXT_SIZE * unit, UiColors.Dim);
        content.Y += 5 * unit;
        UiText.Draw("Ou entrez l'adresse du PC hôte", content.X, direct.Y - 4.5f * unit, TEXT_SIZE * unit, UiColors.Dim);

        DtoFoundServer[] servers = _search!.Servers;
        if (servers.Length == 0)
        {
            string dots = new('.', (int)(GetTime() * 2) % 4);
            UiText.Draw("Recherche" + dots, content.X, content.Y, TEXT_SIZE * unit, UiColors.Text);
            UiText.Draw("Les parties du réseau apparaissent ici.", content.X, content.Y + 5 * unit, SMALL_SIZE * unit, UiColors.Dim);
            return isClickable;
        }

        // The mouse wheel goes through the list when it is too long
        int shown = Math.Max(1, (int)((direct.Y - 6 * unit - content.Y) / (ROW_STEP * unit)));
        _firstServer = Math.Clamp(_firstServer - (int)GetMouseWheelMove(), 0, Math.Max(0, servers.Length - shown));
        for (int i = 0; i < Math.Min(shown, servers.Length); i++)
        {
            DtoFoundServer server = servers[_firstServer + i];
            ServerRow row = new(server, new Rectangle(content.X, content.Y + i * ROW_STEP * unit, content.Width, ROW_HEIGHT * unit), _playColor);
            row.Draw();
            if (!row.CheckCollision(GetMousePosition())) continue;
            isClickable = true;
            if (IsMouseButtonPressed(MouseButton.Left)) Join(server.Ip);
        }
        return isClickable;
    }

    /// <summary>In a browser, the address of the host must be typed</summary>
    private bool DrawPlayWeb()
    {
        float unit = UiLayout.Unit;
        Rectangle content = DrawPanel("Jouer");
        bool isClickable = DrawJoinMain(content);
        content.Y += 16.5f * unit;
        UiText.Draw("Ou entrez l'adresse du PC hôte", content.X, content.Y, TEXT_SIZE * unit, UiColors.Dim);
        _address.IsActive = true; // always, there is only one field
        isClickable |= DrawAddress(new Rectangle(content.X, content.Y + 5 * unit, content.Width, 8 * unit));
        string[] help = _display.IsNetworkBlocked
            ? new[] { "L'iPhone et l'iPad bloquent la connexion", "à un PC du réseau local." }
            : new[] { "Acceptez l'accès au réseau local si le", "navigateur le demande : la partie est", "sur un PC du même réseau." };
        DrawLines(content.X, content.Y + 16 * unit, content.Width, help);
        return isClickable;
    }

    /// <summary>Button to join the main server</summary>
    private bool DrawJoinMain(Rectangle content)
    {
        float unit = UiLayout.Unit;
        _joinMain.Area = content with { Height = 9 * unit };
        _joinMain.Draw();

        _mainServer.Update();
        (string text, Color color) = _mainServer.State switch
        {
            ServerState.Online => (_mainServer.PlayerCount == 1 ? "En ligne, 1 joueur" : $"En ligne, {_mainServer.PlayerCount} joueurs", UiColors.Green),
            ServerState.OtherVersion => ("En ligne, avec une autre version du jeu", UiColors.Orange),
            ServerState.Offline => ("Hors ligne", UiColors.Error),
            _ => ("Vérification...", UiColors.Dim)
        };
        float radius = 0.9f * unit, y = content.Y + 11.7f * unit;
        DrawCircleV(new Vector2(content.X + radius, y), 1.7f * radius, ColorAlpha(color, 0.25f)); // light around the dot
        DrawCircleV(new Vector2(content.X + radius, y), radius, color);
        UiText.Draw(text, content.X + 3 * unit, y - SMALL_SIZE * unit / 2, SMALL_SIZE * unit, UiColors.Text);
        if (_joinMain.IsClicked) Join(NetworkSettings.ONLINE_HOST);
        return _joinMain.CheckCollision(GetMousePosition());
    }

    /// <summary>Field and button to join a game with its address</summary>
    private bool DrawAddress(Rectangle area)
    {
        float unit = UiLayout.Unit, buttonWidth = 20 * unit;
        _address.Area = area with { Width = area.Width - buttonWidth - 2 * unit };
        _join.Area = area with { X = area.X + area.Width - buttonWidth, Width = buttonWidth };
        if (IsMouseButtonPressed(MouseButton.Left)) _address.IsActive = _address.CheckCollision(GetMousePosition());
        _address.ReadKeyboard();
        _address.Draw();
        _join.Draw();

        string address = _address.Text;
        if (_join.IsClicked && address.Length == 0) _error = "Entrez une adresse, comme 192.168.1.20";
        else if (address.Length > 0 && (_join.IsClicked || _address.IsEntered)) Join(address);
        return _join.CheckCollision(GetMousePosition());
    }

    /// <summary>Opens a game on this PC</summary>
    private bool DrawHost()
    {
        Rectangle content = DrawPanel("Héberger une partie");
        float unit = UiLayout.Unit, x = content.X, y = content.Y;

        UiText.Draw("Nom de la partie", x, y, TEXT_SIZE * unit, UiColors.Dim);
        _serverName.IsActive = true; // always, there is only one field
        _serverName.Area = new Rectangle(x, y + 4.5f * unit, content.Width, 8 * unit);
        _serverName.ReadKeyboard();
        _serverName.Draw();

        _serverOnly.Area = new Rectangle(x, y + 15.5f * unit, content.Width, 4 * unit);
        _serverOnly.ReadMouse();
        _serverOnly.Draw();
        DrawLines(x + 6 * unit, y + 20.3f * unit, content.Width - 6 * unit, "Le jeu se ferme, le serveur continue.");
        _host.Area = new Rectangle(x, y + 25 * unit, 26 * unit, 8 * unit);
        _host.Draw();

        DrawWebLink(content with { Y = y + 36.5f * unit });
        if (_host.IsClicked || IsKeyPressed(KeyboardKey.Enter)) Host();
        Vector2 mouse = GetMousePosition();
        return _host.CheckCollision(mouse) || _serverOnly.CheckCollision(mouse) || (_localAddress != null && _copyLink.CheckCollision(mouse));
    }

    private void Host()
    {
        string name = string.IsNullOrWhiteSpace(_serverName.Text) ? _serverName.Placeholder : _serverName.Text;
        try
        {
            _server!.Start(NetworkSettings.GAME_PORT, name);
        }
        catch (SocketException)
        {
            _error = "Une partie est déjà ouverte sur ce PC";
            return;
        }

        if (_serverOnly.IsChecked) _result = NextScreen.ServerOnly;
        else Join("127.0.0.1");
    }

    /// <summary>The host gives this link to the players without the game: it already contains the address of this PC</summary>
    private void DrawWebLink(Rectangle area)
    {
        if (_localAddress == null) return;
        float unit = UiLayout.Unit;
        UiText.Draw($"Adresse de ce PC : {_localAddress}", area.X, area.Y, TEXT_SIZE * unit, UiColors.Text);
        string help = _isLinkCopied ? "Lien copié. À ouvrir dans Chrome ou Edge." : "Le lien permet de jouer dans un navigateur.";
        UiText.Draw(help, area.X, area.Y + 4 * unit, UiText.Fit(help, SMALL_SIZE * unit, area.Width), _isLinkCopied ? _hostColor : UiColors.Dim);

        _copyLink.Area = new Rectangle(area.X, area.Y + 7.6f * unit, 26 * unit, 7 * unit);
        _copyLink.Draw();
        if (!_copyLink.IsClicked) return;
        SetClipboardText($"{NetworkSettings.WEB_URL}?join={_localAddress}");
        _isLinkCopied = true;
    }

    /// <summary>Draws the panel of a page, with the error if there is one</summary>
    /// <returns>Where the content of the page goes</returns>
    private Rectangle DrawPanel(string heading)
    {
        float unit = UiLayout.Unit, padding = 4 * unit;
        Rectangle panel = UiLayout.Panel;
        UiLayout.DrawCutRectangle(panel, 3 * unit, UiColors.Panel);
        UiText.Draw(heading, panel.X + padding, panel.Y + padding, HEADING_SIZE * unit, UiColors.Text);

        Rectangle content = new(panel.X + padding, panel.Y + 13 * unit, panel.Width - 2 * padding, panel.Height - 21 * unit);
        UiText.Draw(_error, content.X, panel.Y + panel.Height - 5.8f * unit, UiText.Fit(_error, TEXT_SIZE * unit, content.Width), UiColors.Error);
        return content;
    }

    private static void DrawLines(float x, float y, float width, params string[] lines)
    {
        float unit = UiLayout.Unit;
        foreach (string line in lines)
        {
            UiText.Draw(line, x, y, UiText.Fit(line, SMALL_SIZE * unit, width), UiColors.Dim);
            y += 3.6f * unit;
        }
    }

    #endregion
}
