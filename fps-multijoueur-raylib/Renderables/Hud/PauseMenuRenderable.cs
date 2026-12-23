namespace DeadOpsArcade3D.Renderables.Hud;

using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Renderables.Widgets;
using static Raylib_cs.Raylib;

/// <summary>The settings menu during a game</summary>
public class PauseMenuRenderable : IRenderable
{
    private readonly SettingsMenu _menu;
    private readonly IDisplayService _display;

    /// <summary>Creates a closed menu</summary>
    /// <param name="menu">Menu whose buttons are "resume" then "quit"</param>
    /// <param name="display">Tells when the mouse is lost</param>
    public PauseMenuRenderable(SettingsMenu menu, IDisplayService display)
    {
        _display = display;
        _menu = menu;
    }

    /// <summary>True while the menu is on the screen</summary>
    public bool IsOpen { get; private set; }

    /// <summary>True once the player has clicked on the quit button</summary>
    public bool IsQuitRequested { get; private set; }

    /// <inheritdoc />
    public void Load()
    {
    }

    /// <summary>Opens or closes the menu when Escape is pressed. Call once per frame</summary>
    public void ReadKeyboard()
    {
        if (_display.IsMouseLost && !IsOpen) Open();
        else if (IsKeyPressed(KeyboardKey.Escape) && !_menu.IsWaitingForKey)
        {
            if (IsOpen) Close();
            else Open();
        }
    }

    /// <inheritdoc />
    public void Draw(in Frame frame)
    {
        if (!IsOpen) return;
        _menu.Draw();
        if (_menu.ClickedButton == 0) Close();
        else if (_menu.ClickedButton == 1) IsQuitRequested = true;
    }

    /// <inheritdoc />
    public void Unload()
    {
    }

    private void Open()
    {
        IsOpen = true;
        EnableCursor();
    }

    private void Close()
    {
        IsOpen = false;
        _menu.Close();
        DisableCursor();
    }
}
