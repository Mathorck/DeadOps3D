namespace DeadOpsArcade3D.Interfaces;

using System.Numerics;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Renderables.Widgets;

/// <summary>A full page of the program. It never blocks: a browser must get the control back after each frame</summary>
public interface IScreen
{
    /// <summary>Handles the input and draws one frame</summary>
    /// <returns>What to show next, null to stay on this screen</returns>
    NextScreen? RunFrame();

    /// <summary>Frees everything, call once the screen is left</summary>
    void Unload();

    /// <summary>Text field under a point: a phone only shows its keyboard if the page knows that there is one</summary>
    /// <returns>Null if there is none</returns>
    TextField? FindTextField(Vector2 point)
    {
        return null;
    }
}
