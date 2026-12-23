namespace DeadOpsArcade3D.Interfaces.Services;

using DeadOpsArcade3D.Models.Entities;

/// <summary>All the game rules, without any drawing</summary>
public interface IGameplayService
{
    /// <summary>Advances the game by one step</summary>
    /// <param name="input">What the player asks for</param>
    /// <param name="paused">True while a menu is open: the player stops, but not the game</param>
    void Update(in PlayerInput input, bool paused);
}
