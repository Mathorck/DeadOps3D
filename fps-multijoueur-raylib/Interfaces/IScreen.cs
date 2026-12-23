namespace DeadOpsArcade3D.Interfaces;

using DeadOpsArcade3D.Models.Enums;

/// <summary>A full page of the program. It never blocks: a browser must get the control back after each frame</summary>
public interface IScreen
{
    /// <summary>Handles the input and draws one frame</summary>
    /// <returns>What to show next, null to stay on this screen</returns>
    NextScreen? RunFrame();

    /// <summary>Frees everything, call once the screen is left</summary>
    void Unload();
}
