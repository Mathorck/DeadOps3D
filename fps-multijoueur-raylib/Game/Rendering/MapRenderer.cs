using System.Numerics;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Game;

/// <summary>
///     Draws the map. It is split into chunks, and only the chunks the player can see are drawn
/// </summary>
public static unsafe class MapRenderer
{
    private const int CHUNK_SIZE = 5;
    private const int RAY_COUNT = 1024; // finer than one pixel of the image

    private static readonly List<(Mesh Mesh, int X, int Y)> chunks = new();
    private static Material material;
    private static bool[,] visibleChunks = new bool[0, 0];
    private static int[,] seenAt = new int[0, 0]; // number of the last frame in which each cell was seen
    private static int currentFrame;

    public static void Init(Image mapImage)
    {
        Mesh source = GenMeshCubicmap(mapImage, Vector3.One);
        int l = (Map.Width + CHUNK_SIZE - 1) / CHUNK_SIZE, h = (Map.Depth + CHUNK_SIZE - 1) / CHUNK_SIZE;
        visibleChunks = new bool[l, h];
        seenAt = new int[Map.Width, Map.Depth];

        // Computing the light is slow: spread the triangles over the CPU cores
        Vertex[]?[] triangles = new Vertex[source.TriangleCount][];
        Parallel.For(0, source.TriangleCount, t => triangles[t] = Subdivide(source, t));

        MeshBuilder[,] builders = new MeshBuilder[l, h];
        foreach (Vertex[]? vertices in triangles)
        {
            if (vertices == null) continue;
            (int x, int y) = CellInFront(vertices[0].Position, vertices[1].Position, vertices[2].Position, vertices[0].Normal);
            MeshBuilder builder = builders[x / CHUNK_SIZE, y / CHUNK_SIZE] ??= new MeshBuilder();
            foreach (Vertex vertex in vertices) builder.AddVertex(vertex);
        }
        UnloadMesh(source);

        for (int x = 0; x < l; x++)
        for (int y = 0; y < h; y++)
            if (builders[x, y] != null)
                chunks.Add((builders[x, y].Build(), x, y));

        material = MeshBuilder.CreateMaterial(Psx.MapShader);
        MeshBuilder.SetTexture(ref material, MaterialMapIndex.Albedo, LoadTexture("./ressources/textures/Under.png"));
    }

    public static void Unload()
    {
        foreach ((Mesh mesh, _, _) in chunks) UnloadMesh(mesh);
        UnloadTexture(material.Maps[(int)MaterialMapIndex.Albedo].Texture);
    }

    /// <summary>Empty cell in front of a triangle</summary>
    private static (int, int) CellInFront(Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
    {
        Vector3 p = (a + b + c) / 3f + normal * 0.1f;
        return Map.CellAt(p.X, p.Z);
    }

    /// <summary>
    ///     Splits a triangle in 4 (less warping, finer light) and computes its light.
    ///     Returns null if the triangle is hidden inside a wall
    /// </summary>
    private static Vertex[]? Subdivide(Mesh source, int triangle)
    {
        Span<Vertex> s = stackalloc Vertex[3];
        for (int i = 0; i < 3; i++)
        {
            int v = triangle * 3 + i;
            s[i] = new Vertex(((Vector3*)source.Vertices)[v] + Map.MapPosition, ((Vector3*)source.Normals)[v], ((Vector2*)source.TexCoords)[v], Color.White);
        }

        (int x, int y) = CellInFront(s[0].Position, s[1].Position, s[2].Position, s[0].Normal);
        if (Map.IsWall(x, y)) return null;
        Vector3 center = Map.MapPosition + new Vector3(x, 0, y);

        Vertex Midpoint(Vertex a, Vertex b) => a with { Position = (a.Position + b.Position) / 2f, Uv = (a.Uv + b.Uv) / 2f };
        Vertex Lit(Vertex a)
        {
            // Test point slightly towards the middle of the cell, so it is not inside a neighbouring wall
            Vector3 testPoint = Vector3.Lerp(a.Position, new Vector3(center.X, a.Position.Y, center.Z), 0.12f);
            return a with { Color = Lighting.ToColor(Lighting.Illuminate(a.Position, a.Normal, testPoint)) };
        }

        Vertex s0 = Lit(s[0]), s1 = Lit(s[1]), s2 = Lit(s[2]);
        Vertex ab = Lit(Midpoint(s[0], s[1])), bc = Lit(Midpoint(s[1], s[2])), ca = Lit(Midpoint(s[2], s[0]));
        return new[] { s0, ab, ca, ab, s1, bc, ca, bc, s2, ab, bc, ca };
    }

    /// <summary>
    ///     Casts rays across the map plan to find the visible cells
    /// </summary>
    public static void FindVisible(Camera3D camera, float aspectRatio)
    {
        currentFrame++;
        Array.Clear(visibleChunks);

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
        (int cx, int cy) = Map.CellAt(camera.Position.X, camera.Position.Z);
        for (int x = cx - 1; x <= cx + 1; x++)
        for (int y = cy - 1; y <= cy + 1; y++)
            MarkVisible(x, y);
    }

    /// <summary>Moves from cell to cell until the first wall</summary>
    private static void CastRay(float x, float z, float dx, float dz)
    {
        float px = x - Map.MapPosition.X + 0.5f, pz = z - Map.MapPosition.Z + 0.5f;
        int cx = (int)MathF.Floor(px), cy = (int)MathF.Floor(pz);
        int sx = dx < 0 ? -1 : 1, sy = dz < 0 ? -1 : 1;
        float stepX = MathF.Abs(1f / dx), stepZ = MathF.Abs(1f / dz);
        float nextX = (dx < 0 ? px - cx : cx + 1 - px) * stepX, nextZ = (dz < 0 ? pz - cy : cy + 1 - pz) * stepZ;

        while (!Map.IsWall(cx, cy))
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

    private static void MarkVisible(int x, int y)
    {
        if ((uint)x >= (uint)Map.Width || (uint)y >= (uint)Map.Depth) return;
        if (seenAt[x, y] == currentFrame) return; // already seen by another ray
        seenAt[x, y] = currentFrame;

        // One cell of margin: two rays can pass on each side of a corner without seeing it
        int x1 = Math.Max(x - 1, 0) / CHUNK_SIZE, x2 = Math.Min(x + 1, Map.Width - 1) / CHUNK_SIZE;
        int y1 = Math.Max(y - 1, 0) / CHUNK_SIZE, y2 = Math.Min(y + 1, Map.Depth - 1) / CHUNK_SIZE;
        visibleChunks[x1, y1] = visibleChunks[x1, y2] = visibleChunks[x2, y1] = visibleChunks[x2, y2] = true;
    }

    /// <summary>True if one of the cells under this object is visible</summary>
    public static bool IsVisible(Vector3 position, float radius)
    {
        (int x1, int y1) = Map.CellAt(position.X - radius, position.Z - radius);
        (int x2, int y2) = Map.CellAt(position.X + radius, position.Z + radius);
        for (int x = Math.Max(x1, 0); x <= Math.Min(x2, Map.Width - 1); x++)
        for (int y = Math.Max(y1, 0); y <= Math.Min(y2, Map.Depth - 1); y++)
            if (seenAt[x, y] == currentFrame)
                return true;
        return false;
    }

    public static void Draw()
    {
        foreach ((Mesh mesh, int x, int y) in chunks)
            if (visibleChunks[x, y])
                DrawMesh(mesh, material, Matrix4x4.Identity);
    }
}
