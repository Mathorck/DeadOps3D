namespace DeadOpsArcade3D.Renderables.World;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Helpers;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Services.Gameplay;
using static Raylib_cs.Raylib;

/// <summary>
///     Draws the map. It is split into chunks, and only the chunks the player can see are drawn
/// </summary>
public unsafe class MapRenderable : IRenderable
{
    private readonly IMapService _map;
    private readonly Psx _psx;
    private readonly Lighting _lighting;
    private readonly Visibility _visibility;
    private readonly List<(Mesh Mesh, int X, int Y)> _chunks = new();
    private Material _material;

    /// <summary>Creates the map. The walls are built by Load</summary>
    public MapRenderable(IMapService map, Psx psx, Lighting lighting, Visibility visibility)
    {
        _map = map;
        _psx = psx;
        _lighting = lighting;
        _visibility = visibility;
    }

    /// <inheritdoc />
    public void Load()
    {
        Image image = MapFile.CreateImage(_map);
        Mesh source = GenMeshCubicmap(image, Vector3.One);
        UnloadImage(image);
        int l = (_map.Width + Visibility.CHUNK_SIZE - 1) / Visibility.CHUNK_SIZE, h = (_map.Depth + Visibility.CHUNK_SIZE - 1) / Visibility.CHUNK_SIZE;

        // Computing the light is slow: spread the triangles over the CPU cores
        Vertex[]?[] triangles = new Vertex[source.TriangleCount][];
        ParallelHelper.For(source.TriangleCount, t => triangles[t] = Subdivide(source, t));

        MeshBuilder[,] builders = new MeshBuilder[l, h];
        foreach (Vertex[]? vertices in triangles)
        {
            if (vertices == null) continue;
            (int x, int y) = CellInFront(vertices[0].Position, vertices[1].Position, vertices[2].Position, vertices[0].Normal);
            MeshBuilder builder = builders[x / Visibility.CHUNK_SIZE, y / Visibility.CHUNK_SIZE] ??= new MeshBuilder();
            foreach (Vertex vertex in vertices) builder.AddVertex(vertex);
        }
        UnloadMesh(source);

        for (int x = 0; x < l; x++)
        for (int y = 0; y < h; y++)
            if (builders[x, y] != null)
                _chunks.Add((builders[x, y].Build(), x, y));

        _material = MeshBuilder.CreateMaterial(_psx.MapShader);
        MeshBuilder.SetTexture(ref _material, MaterialMapIndex.Albedo, LoadTexture("./ressources/textures/Under.png"));
    }

    /// <inheritdoc />
    public void Draw(in Frame frame)
    {
        foreach ((Mesh mesh, int x, int y) in _chunks)
            if (_visibility.IsChunkVisible(x, y))
                DrawMesh(mesh, _material, Matrix4x4.Identity);
    }

    /// <inheritdoc />
    public void Unload()
    {
        foreach ((Mesh mesh, _, _) in _chunks) UnloadMesh(mesh);
        _chunks.Clear();
        UnloadTexture(_material.Maps[(int)MaterialMapIndex.Albedo].Texture);
    }

    /// <summary>Empty cell in front of a triangle</summary>
    private (int, int) CellInFront(Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
    {
        Vector3 p = (a + b + c) / 3f + normal * 0.1f;
        return _map.CellAt(p.X, p.Z);
    }

    /// <summary>
    ///     Splits a triangle in 4 (less warping, finer light) and computes its light.
    ///     Returns null if the triangle is hidden inside a wall
    /// </summary>
    private Vertex[]? Subdivide(Mesh source, int triangle)
    {
        Span<Vertex> s = stackalloc Vertex[3];
        for (int i = 0; i < 3; i++)
        {
            int v = triangle * 3 + i;
            s[i] = new Vertex(((Vector3*)source.Vertices)[v] + MapService.Origin, ((Vector3*)source.Normals)[v], ((Vector2*)source.TexCoords)[v], Color.White);
        }

        (int x, int y) = CellInFront(s[0].Position, s[1].Position, s[2].Position, s[0].Normal);
        if (_map.IsWall(x, y)) return null;
        Vector3 center = MapService.Origin + new Vector3(x, 0, y);

        Vertex Midpoint(Vertex a, Vertex b) => a with { Position = (a.Position + b.Position) / 2f, Uv = (a.Uv + b.Uv) / 2f };
        Vertex Lit(Vertex a)
        {
            // Test point slightly towards the middle of the cell, so it is not inside a neighbouring wall
            Vector3 testPoint = Vector3.Lerp(a.Position, new Vector3(center.X, a.Position.Y, center.Z), 0.12f);
            return a with { Color = Lighting.ToColor(_lighting.Illuminate(a.Position, a.Normal, testPoint)) };
        }

        Vertex s0 = Lit(s[0]), s1 = Lit(s[1]), s2 = Lit(s[2]);
        Vertex ab = Lit(Midpoint(s[0], s[1])), bc = Lit(Midpoint(s[1], s[2])), ca = Lit(Midpoint(s[2], s[0]));
        return new[] { s0, ab, ca, ab, s1, bc, ca, bc, s2, ab, bc, ca };
    }
}
