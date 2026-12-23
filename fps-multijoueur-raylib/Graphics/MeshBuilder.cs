namespace DeadOpsArcade3D.Graphics;

using System.Numerics;
using DeadOpsArcade3D.Models.Entities;
using static Raylib_cs.Raylib;

/// <summary>Collects vertices and sends them to the graphics card</summary>
public unsafe class MeshBuilder
{
    private const int MAX_VERTICES = 65535; // limit of Raylib's 16-bit indices

    private readonly List<Vertex> _vertices = new();
    private readonly List<ushort> _indices = new();
    private readonly Dictionary<Vertex, ushort> _known = new();

    /// <summary>True if there is nothing to build</summary>
    public bool IsEmpty => _indices.Count == 0;

    /// <summary>True if this number of vertices still fits</summary>
    public bool CanAdd(int count) => _vertices.Count + count <= MAX_VERTICES;

    /// <summary>Adds a vertex. Identical vertices are shared between triangles</summary>
    public void AddVertex(in Vertex vertex)
    {
        if (!_known.TryGetValue(vertex, out ushort index))
        {
            _known[vertex] = index = (ushort)_vertices.Count;
            _vertices.Add(vertex);
        }
        _indices.Add(index);
    }

    /// <summary>Sends the vertices to the graphics card</summary>
    public Mesh Build(bool withBones = false)
    {
        Mesh mesh = new(_vertices.Count, _indices.Count / 3);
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

        for (int i = 0; i < _vertices.Count; i++)
        {
            Vertex s = _vertices[i];
            ((Vector3*)mesh.Vertices)[i] = s.Position;
            ((Vector3*)mesh.Normals)[i] = s.Normal;
            ((Vector2*)mesh.TexCoords)[i] = s.Uv;
            ((Color*)mesh.Colors)[i] = s.Color;
            if (!withBones) continue;
            ((Vector4*)mesh.Tangents)[i] = s.Weights;
            ((Vector2*)mesh.TexCoords2)[i] = s.Bones;
        }
        for (int i = 0; i < _indices.Count; i++) mesh.Indices[i] = _indices[i];

        UploadMesh(ref mesh, false);
        return mesh;
    }

    /// <summary>Creates a white material that uses this shader</summary>
    public static Material CreateMaterial(Shader shader)
    {
        Material material = LoadMaterialDefault();
        material.Shader = shader;
        return material;
    }

    /// <summary>
    ///     Frees the textures our shaders never use, such as normal maps. Call right after loading a model
    /// </summary>
    public static void UnloadUnusedTextures(Model model)
    {
        for (int m = 0; m < model.MaterialCount; m++)
        for (MaterialMapIndex slot = MaterialMapIndex.Metalness; slot <= MaterialMapIndex.Brdf; slot++)
        {
            UnloadOwnTexture(model.Materials[m].Maps[(int)slot].Texture);
            model.Materials[m].Maps[(int)slot].Texture = default;
        }
    }

    /// <summary>Frees a texture, unless it is empty or the white one Raylib shares between all materials</summary>
    public static void UnloadOwnTexture(Texture2D texture)
    {
        if (texture.Id != 0 && texture.Id != Rlgl.GetTextureIdDefault()) UnloadTexture(texture);
    }

    /// <summary>Puts a texture in one of the slots of a material</summary>
    public static void SetTexture(ref Material material, MaterialMapIndex slot, Texture2D texture)
    {
        material.Maps[(int)slot].Texture = texture;
    }
}
