namespace DeadOpsArcade3D.Graphics;

using System.Numerics;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Services.Gameplay;

/// <summary>Finds what the player can see, so the rest is not drawn</summary>
public class Visibility
{
    /// <summary>Number of cells along each side of a chunk of the map</summary>
    public const int CHUNK_SIZE = 5;

    private const int RAY_COUNT = 1024; // finer than one pixel of the image

    private readonly IMapService _map;
    private bool[,] _visibleChunks = new bool[0, 0];
    private int[,] _seenAt = new int[0, 0]; // number of the last frame in which each cell was seen
    private int _currentFrame;

    /// <summary>Creates the search. Nothing is visible before the first Update</summary>
    public Visibility(IMapService map)
    {
        _map = map;
    }

    /// <summary>Call once the map is loaded</summary>
    public void Load()
    {
        _visibleChunks = new bool[(_map.Width + CHUNK_SIZE - 1) / CHUNK_SIZE, (_map.Depth + CHUNK_SIZE - 1) / CHUNK_SIZE];
        _seenAt = new int[_map.Width, _map.Depth];
        _currentFrame = 0;
    }

    /// <summary>
    ///     Casts rays across the map plan to find the visible cells
    /// </summary>
    public void Update(Camera3D camera, float aspectRatio)
    {
        _currentFrame++;
        Array.Clear(_visibleChunks);

        Vector3 look = Vector3.Normalize(camera.Target - camera.Position);
        float fieldOfView = MathF.PI; // all around when looking far up or down
        if (MathF.Abs(look.Y) < 0.5f)
        {
            // The more the head is tilted, the further the image corners see to the sides
            float vertical = MathF.Tan(camera.FovY * MathF.PI / 360f);
            float front = MathF.Sqrt(1 - look.Y * look.Y) - vertical * MathF.Abs(look.Y);
            fieldOfView = front > 0.05f ? Math.Min(MathF.Atan2(vertical * aspectRatio, front) + 0.12f, MathF.PI) : MathF.PI;
        }

        float middle = MathF.Atan2(look.X, look.Z);
        for (int i = 0; i <= RAY_COUNT; i++)
        {
            float angle = middle + fieldOfView * (2f * i / RAY_COUNT - 1);
            CastRay(camera.Position.X, camera.Position.Z, MathF.Sin(angle), MathF.Cos(angle));
        }

        // Always keep the cells around the player
        (int cx, int cy) = _map.CellAt(camera.Position.X, camera.Position.Z);
        for (int x = cx - 1; x <= cx + 1; x++)
        for (int y = cy - 1; y <= cy + 1; y++)
            MarkVisible(x, y);
    }

    /// <summary>True if one of the cells of this chunk is visible</summary>
    public bool IsChunkVisible(int x, int y)
    {
        return _visibleChunks[x, y];
    }

    /// <summary>True if one of the cells under this object is visible</summary>
    public bool IsVisible(Vector3 position, float radius)
    {
        (int x1, int y1) = _map.CellAt(position.X - radius, position.Z - radius);
        (int x2, int y2) = _map.CellAt(position.X + radius, position.Z + radius);
        for (int x = Math.Max(x1, 0); x <= Math.Min(x2, _map.Width - 1); x++)
        for (int y = Math.Max(y1, 0); y <= Math.Min(y2, _map.Depth - 1); y++)
            if (_seenAt[x, y] == _currentFrame)
                return true;
        return false;
    }

    /// <summary>Moves from cell to cell until the first wall</summary>
    private void CastRay(float x, float z, float dx, float dz)
    {
        float px = x - MapService.Origin.X + 0.5f, pz = z - MapService.Origin.Z + 0.5f;
        int cx = (int)MathF.Floor(px), cy = (int)MathF.Floor(pz);
        int sx = dx < 0 ? -1 : 1, sy = dz < 0 ? -1 : 1;
        float stepX = MathF.Abs(1f / dx), stepZ = MathF.Abs(1f / dz);
        float nextX = (dx < 0 ? px - cx : cx + 1 - px) * stepX, nextZ = (dz < 0 ? pz - cy : cy + 1 - pz) * stepZ;

        while (!_map.IsWall(cx, cy))
        {
            MarkVisible(cx, cy);
            if (nextX < nextZ)
            {
                nextX += stepX;
                cx += sx;
            }
            else
            {
                nextZ += stepZ;
                cy += sy;
            }
        }
    }

    private void MarkVisible(int x, int y)
    {
        if ((uint)x >= (uint)_map.Width || (uint)y >= (uint)_map.Depth) return;
        if (_seenAt[x, y] == _currentFrame) return; // already seen by another ray
        _seenAt[x, y] = _currentFrame;

        // One cell of margin: two rays can pass on each side of a corner without seeing it
        int x1 = Math.Max(x - 1, 0) / CHUNK_SIZE, x2 = Math.Min(x + 1, _map.Width - 1) / CHUNK_SIZE;
        int y1 = Math.Max(y - 1, 0) / CHUNK_SIZE, y2 = Math.Min(y + 1, _map.Depth - 1) / CHUNK_SIZE;
        _visibleChunks[x1, y1] = _visibleChunks[x1, y2] = _visibleChunks[x2, y1] = _visibleChunks[x2, y2] = true;
    }
}
