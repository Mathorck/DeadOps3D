namespace DeadOpsArcade3D.Web;

using System.Runtime.InteropServices.JavaScript;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Services.Gameplay;
using DeadOpsArcade3D.Services.Network;
using DeadOpsArcade3D.Services.Settings;
using static Raylib_cs.Raylib;

/// <summary>What main.js can call</summary>
public static partial class Host
{
    private static GameApplication? _game;
    private static WebDisplayService? _display;

    private static void Main()
    {
        // The page calls Start once its canvas is ready
    }

    /// <summary>Opens the game</summary>
    /// <param name="width">Width of the page</param>
    /// <param name="height">Height of the page</param>
    /// <param name="address">Address of the host given by the link, empty if there is none</param>
    [JSExport]
    internal static void Start(int width, int height, string address)
    {
        ISettingsService settings = new SettingsService();
        _display = new WebDisplayService(settings, width, height);
        _game = new GameApplication(settings, new NicknameService(), _display, new MapService(), new WebClientService(), address: address);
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
