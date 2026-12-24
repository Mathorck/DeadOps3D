namespace DeadOpsArcade3D.Interfaces.Services;

using System.Numerics;

/// <summary>The walls of the map</summary>
public interface IMapService
{
    /// <summary>Number of cells along X</summary>
    int Width { get; }

    /// <summary>Number of cells along Z</summary>
    int Depth { get; }

    /// <summary>Replaces the walls</summary>
    /// <param name="walls">True where there is a wall</param>
    void Load(bool[,] walls);

    /// <summary>Cell at this position</summary>
    (int X, int Y) CellAt(float x, float z);

    /// <summary>True if the cell is a wall. Everything outside the map is a wall</summary>
    bool IsWall(int x, int y);

    /// <summary>True if this position is inside a wall</summary>
    bool IsWall(float x, float z);

    /// <summary>True if a rectangle touches a wall</summary>
    bool HitsWall(float x, float z, float halfX, float halfZ);

    /// <summary>Moves a round body out of the walls it touches, by the shortest way</summary>
    /// <param name="position">Centre of the body, in a free cell</param>
    /// <param name="radius">Less than half a cell</param>
    /// <returns>The closest position where the body fits, at the same height</returns>
    Vector3 PushOutOfWalls(Vector3 position, float radius);
}
