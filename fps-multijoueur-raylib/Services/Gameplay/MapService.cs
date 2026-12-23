namespace DeadOpsArcade3D.Services.Gameplay;

using System.Numerics;
using DeadOpsArcade3D.Interfaces.Services;

/// <inheritdoc />
public class MapService : IMapService
{
    /// <summary>Position of the first cell in the world</summary>
    public static readonly Vector3 Origin = new(-16.0f, 0.0f, -8.0f);

    private bool[,] _walls = new bool[0, 0];

    /// <inheritdoc />
    public int Width { get; private set; }

    /// <inheritdoc />
    public int Depth { get; private set; }

    /// <inheritdoc />
    public void Load(bool[,] walls)
    {
        _walls = walls;
        Width = walls.GetLength(0);
        Depth = walls.GetLength(1);
    }

    /// <inheritdoc />
    public (int X, int Y) CellAt(float x, float z)
    {
        return ((int)MathF.Floor(x - Origin.X + 0.5f), (int)MathF.Floor(z - Origin.Z + 0.5f));
    }

    /// <inheritdoc />
    public bool IsWall(int x, int y)
    {
        return (uint)x >= (uint)Width || (uint)y >= (uint)Depth || _walls[x, y];
    }

    /// <inheritdoc />
    public bool IsWall(float x, float z)
    {
        (int cx, int cy) = CellAt(x, z);
        return IsWall(cx, cy);
    }

    /// <summary>True if a rectangle touches a wall. Only checks the cells under the rectangle, not the whole map</summary>
    public bool HitsWall(float x, float z, float halfX, float halfZ)
    {
        (int x1, int y1) = CellAt(x - halfX, z - halfZ);
        (int x2, int y2) = CellAt(x + halfX, z + halfZ);
        for (int cy = y1; cy <= y2; cy++)
        for (int cx = x1; cx <= x2; cx++)
            if (IsWall(cx, cy))
                return true;
        return false;
    }
}
