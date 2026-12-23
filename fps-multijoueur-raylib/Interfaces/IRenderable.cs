namespace DeadOpsArcade3D.Interfaces;

using DeadOpsArcade3D.Models.Entities;

/// <summary>Something drawn on every frame of the game</summary>
public interface IRenderable
{
    /// <summary>Loads the models and textures. The window must be open</summary>
    void Load();

    /// <summary>Draws one frame. Reads the game state but never changes it</summary>
    void Draw(in Frame frame);

    /// <summary>Frees what Load has loaded</summary>
    void Unload();
}
