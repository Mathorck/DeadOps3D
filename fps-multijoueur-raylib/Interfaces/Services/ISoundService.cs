namespace DeadOpsArcade3D.Interfaces.Services;

/// <summary>Plays the sounds of the game</summary>
public interface ISoundService : IUpdatable
{
    /// <summary>Loads the sounds</summary>
    void Load();

    /// <summary>Frees the sounds</summary>
    void Unload();
}
