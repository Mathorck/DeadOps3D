using System.Numerics;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Game;

/// <summary>
///     Modèle .glb animé par la carte graphique.
///     Raylib recalcule chaque sommet sur le processeur et renvoie tout le modèle à chaque image. Ici on envoie
///     seulement la position des os, préparée au chargement, et tout ce qui n'a pas de texture est dessiné en une fois
/// </summary>
public unsafe class ModeleAnime
{
    private const int MAX_OS = 48; // os[144] dans le shader

    private readonly List<(Mesh Mesh, Material Materiau)> parties = new();
    private readonly Shader shader;
    private readonly int locOs;
    private readonly int nbOs;
    private readonly int[] debuts;
    private readonly Vector4[] os; // toutes les animations à la suite, 3 lignes par os

    /// <summary>Nombre d'images de chaque animation</summary>
    public readonly int[] Frames;

    public ModeleAnime(string fichier, Shader shader)
    {
        this.shader = shader;
        locOs = GetShaderLocation(shader, "os");

        Model modele = LoadModel(fichier);
        int nbAnims = 0;
        ModelAnimation* anims = LoadModelAnimations(fichier, ref nbAnims);
        nbOs = modele.BoneCount;
        if (nbAnims == 0 || nbOs is 0 or > MAX_OS)
            throw new InvalidDataException($"{fichier} : il faut des animations et entre 1 et {MAX_OS} os");

        Frames = new int[nbAnims];
        debuts = new int[nbAnims];
        int total = 0;
        for (int a = 0; a < nbAnims; a++)
        {
            Frames[a] = anims[a].FrameCount;
            debuts[a] = total;
            total += Frames[a] * nbOs * 3;
        }
        os = new Vector4[total];
        for (int a = 0; a < nbAnims; a++)
        for (int f = 0; f < Frames[a]; f++)
        for (int b = 0; b < nbOs; b++)
            CalculerOs(modele.BindPose[b], anims[a].FramePoses[f][b], debuts[a] + (f * nbOs + b) * 3);

        ConstruireParties(modele);
        UnloadModelAnimations(anims, nbAnims);
        UnloadModel(modele); // garde les textures, qui servent encore
    }

    // Même calcul que UpdateModelAnimation de Raylib 5.0
    private void CalculerOs(Transform repos, Transform pose, int i)
    {
        Matrix4x4 r = Matrix4x4.Transpose(Matrix4x4.CreateFromQuaternion(pose.Rotation * Quaternion.Inverse(repos.Rotation)));
        Vector3 t = pose.Translation - Vector3.Transform(repos.Translation, pose.Rotation * Quaternion.Inverse(repos.Rotation));
        Vector3 s = pose.Scale;
        os[i] = new Vector4(r.M11 * s.X, r.M12 * s.Y, r.M13 * s.Z, t.X);
        os[i + 1] = new Vector4(r.M21 * s.X, r.M22 * s.Y, r.M23 * s.Z, t.Y);
        os[i + 2] = new Vector4(r.M31 * s.X, r.M32 * s.Y, r.M33 * s.Z, t.Z);
    }

    private void ConstruireParties(Model modele)
    {
        uint sansTexture = Rlgl.GetTextureIdDefault();
        Geometrie commune = new();
        for (int m = 0; m < modele.MeshCount; m++)
        {
            Mesh mesh = modele.Meshes[m];
            MaterialMap albedo = modele.Materials[modele.MeshMaterial[m]].Maps[(int)MaterialMapIndex.Albedo];
            bool texture = albedo.Texture.Id != sansTexture && albedo.Texture.Id != 0;

            int nombre = mesh.TriangleCount * 3;
            if (!texture && !commune.PeutAjouter(mesh.VertexCount))
            {
                AjouterPartie(commune, null);
                commune = new Geometrie();
            }
            Geometrie geometrie = texture ? new Geometrie() : commune;

            for (int i = 0; i < nombre; i++)
            {
                int v = mesh.Indices != null ? mesh.Indices[i] : i;
                Color c = mesh.Colors != null ? ((Color*)mesh.Colors)[v] : Color.White;
                Color k = albedo.Color;
                geometrie.Ajouter(new Sommet(
                    ((Vector3*)mesh.Vertices)[v],
                    mesh.Normals != null ? ((Vector3*)mesh.Normals)[v] : Vector3.UnitY,
                    mesh.TexCoords != null ? ((Vector2*)mesh.TexCoords)[v] : Vector2.Zero,
                    new Color((byte)(c.R * k.R / 255), (byte)(c.G * k.G / 255), (byte)(c.B * k.B / 255), (byte)(c.A * k.A / 255)),
                    ((Vector4*)mesh.BoneWeights)[v],
                    new Vector2(mesh.BoneIds[v * 4] + mesh.BoneIds[v * 4 + 1] * 256, mesh.BoneIds[v * 4 + 2] + mesh.BoneIds[v * 4 + 3] * 256)));
            }
            if (texture) AjouterPartie(geometrie, albedo.Texture);
        }
        AjouterPartie(commune, null);
    }

    private void AjouterPartie(Geometrie geometrie, Texture2D? texture)
    {
        if (geometrie.EstVide) return;
        Material materiau = Geometrie.CreerMateriau(shader);
        if (texture is { } t) Geometrie.ChangerTexture(ref materiau, MaterialMapIndex.Albedo, t);
        Geometrie.ChangerTexture(ref materiau, MaterialMapIndex.Metalness, Lumiere.Texture); // = texture1 dans le shader
        parties.Add((geometrie.CreerMesh(true), materiau));
    }

    public void Dessiner(int anim, int frame, Matrix4x4 transformation, Color teinte)
    {
        anim = Math.Clamp(anim, 0, Frames.Length - 1); // vient du réseau
        frame = (frame % Frames[anim] + Frames[anim]) % Frames[anim];

        Rlgl.EnableShader(shader.Id);
        fixed (Vector4* p = &os[debuts[anim] + frame * nbOs * 3])
            Rlgl.SetUniform(locOs, p, (int)ShaderUniformDataType.Vec4, nbOs * 3);

        Matrix4x4 matrice = Matrix4x4.Transpose(transformation); // Raylib range ses matrices dans l'autre sens
        foreach ((Mesh mesh, Material materiau) in parties)
        {
            materiau.Maps[(int)MaterialMapIndex.Albedo].Color = teinte;
            DrawMesh(mesh, materiau, matrice);
        }
    }

    public void Unload()
    {
        foreach ((Mesh mesh, Material _) in parties) UnloadMesh(mesh);
    }
}
