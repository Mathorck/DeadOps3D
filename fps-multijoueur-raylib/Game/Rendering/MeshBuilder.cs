using System.Numerics;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Game;

public readonly record struct Vertex(Vector3 Position, Vector3 Normal, Vector2 Uv, Color Color, Vector4 Weights = default, Vector2 Bones = default);

/// <summary>Collects vertices and sends them to the graphics card</summary>
public unsafe class MeshBuilder
{
    private const int MAX_VERTICES = 65535; // limit of Raylib's 16-bit indices

    private readonly List<Vertex> vertices = new();
    private readonly List<ushort> indices = new();
    private readonly Dictionary<Vertex, ushort> known = new();

    public bool IsEmpty => indices.Count == 0;

    public bool CanAdd(int count) => vertices.Count + count <= MAX_VERTICES;

    /// <summary>Adds a vertex. Identical vertices are shared between triangles</summary>
    public void AddVertex(in Vertex vertex)
    {
        if (!known.TryGetValue(vertex, out ushort index))
        {
            known[vertex] = index = (ushort)vertices.Count;
            vertices.Add(vertex);
        }
        indices.Add(index);
    }

    public Mesh Build(bool withBones = false)
    {
        Mesh mesh = new(vertices.Count, indices.Count / 3);
        mesh.AllocVertices();
        mesh.AllocNormals();
        mesh.AllocTexCoords();
        mesh.AllocColors();
        mesh.AllocIndices();
        if (withBones)
        {
            mesh.AllocTangents();
            mesh.AllocTexCoords2();
        }

        for (int i = 0; i < vertices.Count; i++)
        {
            Vertex s = vertices[i];
            ((Vector3*)mesh.Vertices)[i] = s.Position;
            ((Vector3*)mesh.Normals)[i] = s.Normal;
            ((Vector2*)mesh.TexCoords)[i] = s.Uv;
            ((Color*)mesh.Colors)[i] = s.Color;
            if (!withBones) continue;
            ((Vector4*)mesh.Tangents)[i] = s.Weights;
            ((Vector2*)mesh.TexCoords2)[i] = s.Bones;
        }
        for (int i = 0; i < indices.Count; i++) mesh.Indices[i] = indices[i];

        UploadMesh(ref mesh, false);
        return mesh;
    }

    public static Material CreateMaterial(Shader shader)
    {
        Material material = LoadMaterialDefault();
        material.Shader = shader;
        return material;
    }

    public static void SetTexture(ref Material material, MaterialMapIndex slot, Texture2D texture)
    {
        material.Maps[(int)slot].Texture = texture;
    }
}
