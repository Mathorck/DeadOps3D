namespace DeadOpsArcade3D.Web;

using System.Numerics;
using System.Runtime.InteropServices.JavaScript;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Renderables.Widgets;
using DeadOpsArcade3D.Services.Gameplay;
using DeadOpsArcade3D.Services.Network;
using DeadOpsArcade3D.Services.Settings;
using static Raylib_cs.Raylib;

/// <summary>What main.js can call</summary>
public static partial class Host
{
    private static GameApplication? _game;
    private static WebDisplayService? _display;
    private static readonly TouchInputService _touch = new();
    private static TextField? _field; // receives the keyboard of the phone

    private static void Main()
    {
        // The page calls Start once its canvas is ready
    }

    /// <summary>Opens the game</summary>
    /// <param name="width">Width of the page</param>
    /// <param name="height">Height of the page</param>
    /// <param name="address">Address of the host given by the link, empty if there is none</param>
    /// <param name="isTouch">True on a phone or a tablet</param>
    /// <param name="isNetworkBlocked">True if this browser cannot reach a PC of the network</param>
    [JSExport]
    internal static void Start(int width, int height, string address, bool isTouch, bool isNetworkBlocked)
    {
        ISettingsService settings = new SettingsService();
        _display = new WebDisplayService(settings, width, height) { IsTouch = isTouch, IsNetworkBlocked = isNetworkBlocked };
        _game = new GameApplication(settings, new NicknameService(), _display, new MapService(), new WebClientService(), address: address, touch: _touch);
        _game.Open();
    }

    /// <summary>Runs one frame</summary>
    [JSExport]
    internal static void Frame()
    {
        _game!.RunFrame();
    }

    /// <summary>Call when the size of the page changes</summary>
    [JSExport]
    internal static void Resize(int width, int height)
    {
        _display!.Resize(width, height);
    }

    /// <summary>True if the game wants to keep the mouse for itself</summary>
    [JSExport]
    internal static bool WantsMouse()
    {
        return IsCursorHidden();
    }

    /// <summary>Tells the game that the browser took the mouse back</summary>
    [JSExport]
    internal static void SetMouseLost(bool lost)
    {
        _display!.IsMouseLost = lost;
    }

    /// <summary>True if the fingers control the player, false if they use a menu</summary>
    [JSExport]
    internal static bool WantsFingers()
    {
        return _touch.IsActive;
    }

    /// <summary>A finger lands on the screen during the game</summary>
    [JSExport]
    internal static void PressFinger(int id, float x, float y)
    {
        _touch.Press(id, new Vector2(x, y));
    }

    /// <summary>A finger moves during the game</summary>
    [JSExport]
    internal static void MoveFinger(int id, float x, float y)
    {
        _touch.Move(id, new Vector2(x, y));
    }

    /// <summary>A finger is lifted during the game</summary>
    [JSExport]
    internal static void ReleaseFinger(int id)
    {
        _touch.Release(id);
    }

    /// <summary>Puts the mouse of the menus under a finger</summary>
    [JSExport]
    internal static void MoveMouse(float x, float y)
    {
        SetMousePosition((int)x, (int)y);
    }

    /// <summary>Finds the text field under a finger. The keyboard of the phone then writes in it</summary>
    /// <returns>Text of the field, null if there is none here</returns>
    [JSExport]
    internal static string? OpenField(float x, float y)
    {
        _field = _game!.FindTextField(new Vector2(x, y));
        return _field?.Text;
    }

    /// <summary>Changes the text of this field</summary>
    /// <returns>What the field has accepted</returns>
    [JSExport]
    internal static string WriteField(string text)
    {
        _field?.SetText(text);
        return _field?.Text ?? "";
    }

    /// <summary>Enter was pressed on the keyboard of the phone</summary>
    [JSExport]
    internal static void SubmitField()
    {
        _field?.Submit();
    }

    /// <summary>Reads a file of the game, which only exists while the page is open</summary>
    /// <returns>Empty if there is no such file</returns>
    [JSExport]
    internal static string ReadFile(string name)
    {
        return File.Exists(name) ? File.ReadAllText(name) : "";
    }

    /// <summary>Puts back a file kept by the browser</summary>
    [JSExport]
    internal static void WriteFile(string name, string text)
    {
        File.WriteAllText(name, text);
    }
}
