namespace DeadOpsArcade3D.Interfaces;

using DeadOpsArcade3D.Models.Enums;

/// <summary>A full page of the program, with its own loop</summary>
public interface IScreen
{
    /// <summary>Runs the screen until the player leaves it</summary>
    /// <returns>What to show next</returns>
    NextScreen Show();
}
