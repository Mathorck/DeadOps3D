using System.Numerics;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Game;

public readonly record struct Sommet(Vector3 Position, Vector3 Normale, Vector2 Uv, Color Couleur, Vector4 Poids = default, Vector2 Os = default);

/// <summary>Assemble des sommets et les envoie à la carte graphique</summary>
public unsafe class Geometrie
{
    private const int MAX_SOMMETS = 65535; // limite des indices 16 bits de Raylib

    private readonly List<Sommet> sommets = new();
    private readonly List<ushort> indices = new();
    private readonly Dictionary<Sommet, ushort> connus = new();

    public bool EstVide => indices.Count == 0;

    public bool PeutAjouter(int nombre) => sommets.Count + nombre <= MAX_SOMMETS;

    /// <summary>Ajoute un sommet. Les sommets identiques sont partagés entre les triangles</summary>
    public void Ajouter(in Sommet sommet)
    {
        if (!connus.TryGetValue(sommet, out ushort indice))
        {
            connus[sommet] = indice = (ushort)sommets.Count;
            sommets.Add(sommet);
        }
        indices.Add(indice);
    }

    public Mesh CreerMesh(bool avecOs = false)
    {
        Mesh mesh = new(sommets.Count, indices.Count / 3);
        mesh.AllocVertices();
        mesh.AllocNormals();
        mesh.AllocTexCoords();
        mesh.AllocColors();
        mesh.AllocIndices();
        if (avecOs)
        {
            mesh.AllocTangents();
            mesh.AllocTexCoords2();
        }

        for (int i = 0; i < sommets.Count; i++)
        {
            Sommet s = sommets[i];
            ((Vector3*)mesh.Vertices)[i] = s.Position;
            ((Vector3*)mesh.Normals)[i] = s.Normale;
            ((Vector2*)mesh.TexCoords)[i] = s.Uv;
            ((Color*)mesh.Colors)[i] = s.Couleur;
            if (!avecOs) continue;
            ((Vector4*)mesh.Tangents)[i] = s.Poids;
            ((Vector2*)mesh.TexCoords2)[i] = s.Os;
        }
        for (int i = 0; i < indices.Count; i++) mesh.Indices[i] = indices[i];

        UploadMesh(ref mesh, false);
        return mesh;
    }

    public static Material CreerMateriau(Shader shader)
    {
        Material materiau = LoadMaterialDefault();
        materiau.Shader = shader;
        return materiau;
    }

    public static void ChangerTexture(ref Material materiau, MaterialMapIndex emplacement, Texture2D texture)
    {
        materiau.Maps[(int)emplacement].Texture = texture;
    }
}
