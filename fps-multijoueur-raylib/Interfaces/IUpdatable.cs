namespace DeadOpsArcade3D.Interfaces;

/// <summary>Something that advances with the game, 60 times per second</summary>
public interface IUpdatable
{
    /// <summary>Advances by one step</summary>
    void Update();
}
