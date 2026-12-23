using System.Numerics;

namespace DeadOpsArcade3D.Game;

/// <summary>
///     The walls of the map (logic). They are drawn by MapRenderer
/// </summary>
public static class Map
{
    public static readonly Vector3 MapPosition = new(-16.0f, 0.0f, -8.0f);

    private static bool[,] walls = new bool[0, 0];

    public static int Width => walls.GetLength(0);
    public static int Depth => walls.GetLength(1);

    public static void Init(bool[,] newWalls)
    {
        walls = newWalls;
    }

    /// <summary>Cell at this position</summary>
    public static (int X, int Y) CellAt(float x, float z)
    {
        return ((int)MathF.Floor(x - MapPosition.X + 0.5f), (int)MathF.Floor(z - MapPosition.Z + 0.5f));
    }

    /// <summary>True if the cell is a wall. Everything outside the map is a wall</summary>
    public static bool IsWall(int x, int y)
    {
        return (uint)x >= (uint)Width || (uint)y >= (uint)Depth || walls[x, y];
    }

    public static bool IsWall(float x, float z)
    {
        (int cx, int cy) = CellAt(x, z);
        return IsWall(cx, cy);
    }

    /// <summary>
    ///     True if a rectangle touches a wall. Only checks the cells under the rectangle, not the whole map
    /// </summary>
    public static bool HitsWall(float x, float z, float halfX, float halfZ)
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
