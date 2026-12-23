namespace DeadOpsArcade3D.Graphics;

using System.Numerics;
using DeadOpsArcade3D.Models.Entities;
using static Raylib_cs.Raylib;

/// <summary>
///     .glb model animated by the graphics card.
///     Raylib recomputes every vertex on the CPU and sends the whole model again each frame. Here we only send
///     the bone positions, prepared at load time, and everything without a texture is drawn in one go
/// </summary>
public unsafe class AnimatedModel
{
    private const int MAX_BONES = 48; // bones[144] in the shader

    private readonly List<(Mesh Mesh, Material Material)> _parts = new();
    private readonly Shader _shader;
    private readonly Texture2D _light;
    private readonly int _bonesLocation;
    private readonly int _boneCount;
    private readonly int[] _starts;
    private readonly Vector4[] _bones; // all animations one after the other, 3 rows per bone

    /// <summary>Number of frames of each animation</summary>
    public int[] Frames { get; }

    /// <summary>Loads a model and prepares all its animations</summary>
    /// <param name="file">Path of the .glb file</param>
    /// <param name="shader">Shader compiled with BONES</param>
    /// <param name="light">Light of the map, seen from above</param>
    public AnimatedModel(string file, Shader shader, Texture2D light)
    {
        _light = light;
        _shader = shader;
        _bonesLocation = GetShaderLocation(shader, "bones");

        Model model = LoadModel(file);
        MeshBuilder.UnloadUnusedTextures(model);
        int animCount = 0;
        ModelAnimation* anims = LoadModelAnimations(file, ref animCount);
        _boneCount = model.Skeleton.BoneCount;
        if (animCount == 0 || _boneCount is 0 or > MAX_BONES)
            throw new InvalidDataException($"{file}: needs animations and between 1 and {MAX_BONES} bones");

        Frames = new int[animCount];
        _starts = new int[animCount];
        int total = 0;
        for (int a = 0; a < animCount; a++)
        {
            Frames[a] = anims[a].KeyFrameCount;
            _starts[a] = total;
            total += Frames[a] * _boneCount * 3;
        }
        _bones = new Vector4[total];
        for (int a = 0; a < animCount; a++)
        for (int f = 0; f < Frames[a]; f++)
        for (int b = 0; b < _boneCount; b++)
            ComputeBone(model.Skeleton.BindPose[b], anims[a].KeyframePoses[f][b], _starts[a] + (f * _boneCount + b) * 3);

        BuildParts(model);
        UnloadModelAnimations(anims, animCount);
        UnloadModel(model); // keeps the textures, which are still in use
    }

    /// <summary>Same maths as UpdateModelAnimation in Raylib 6.0</summary>
    private void ComputeBone(Transform rest, Transform pose, int i)
    {
        Matrix4x4.Invert(ToMatrix(rest), out Matrix4x4 inverse);
        Matrix4x4 m = inverse * ToMatrix(pose);
        _bones[i] = new Vector4(m.M11, m.M21, m.M31, m.M41);
        _bones[i + 1] = new Vector4(m.M12, m.M22, m.M32, m.M42);
        _bones[i + 2] = new Vector4(m.M13, m.M23, m.M33, m.M43);
    }

    private static Matrix4x4 ToMatrix(Transform t)
    {
        return Matrix4x4.CreateScale(t.Scale) * Matrix4x4.CreateFromQuaternion(t.Rotation) * Matrix4x4.CreateTranslation(t.Translation);
    }

    private void BuildParts(Model model)
    {
        uint noTexture = Rlgl.GetTextureIdDefault();
        MeshBuilder shared = new();
        for (int m = 0; m < model.MeshCount; m++)
        {
            Mesh mesh = model.Meshes[m];
            MaterialMap albedo = model.Materials[model.MeshMaterial[m]].Maps[(int)MaterialMapIndex.Albedo];
            bool texture = albedo.Texture.Id != noTexture && albedo.Texture.Id != 0;

            int count = mesh.TriangleCount * 3;
            if (!texture && !shared.CanAdd(mesh.VertexCount))
            {
                AddPart(shared, null);
                shared = new MeshBuilder();
            }
            MeshBuilder builder = texture ? new MeshBuilder() : shared;

            for (int i = 0; i < count; i++)
            {
                int v = mesh.Indices != null ? mesh.Indices[i] : i;
                Color c = mesh.Colors != null ? ((Color*)mesh.Colors)[v] : Color.White;
                Color k = albedo.Color;
                builder.AddVertex(new Vertex(
                    ((Vector3*)mesh.Vertices)[v],
                    mesh.Normals != null ? ((Vector3*)mesh.Normals)[v] : Vector3.UnitY,
                    mesh.TexCoords != null ? ((Vector2*)mesh.TexCoords)[v] : Vector2.Zero,
                    new Color((byte)(c.R * k.R / 255), (byte)(c.G * k.G / 255), (byte)(c.B * k.B / 255), (byte)(c.A * k.A / 255)),
                    ((Vector4*)mesh.BoneWeights)[v],
                    new Vector2(mesh.BoneIndices[v * 4] + mesh.BoneIndices[v * 4 + 1] * 256, mesh.BoneIndices[v * 4 + 2] + mesh.BoneIndices[v * 4 + 3] * 256)));
            }
            if (texture) AddPart(builder, albedo.Texture);
        }
        AddPart(shared, null);
    }

    private void AddPart(MeshBuilder builder, Texture2D? texture)
    {
        if (builder.IsEmpty) return;
        Material material = MeshBuilder.CreateMaterial(_shader);
        if (texture is { } t) MeshBuilder.SetTexture(ref material, MaterialMapIndex.Albedo, t);
        MeshBuilder.SetTexture(ref material, MaterialMapIndex.Metalness, _light); // = texture1 in the shader
        _parts.Add((builder.Build(true), material));
    }

    /// <summary>Draws one frame of an animation</summary>
    /// <param name="anim">Number of the animation</param>
    /// <param name="frame">Number of the frame, starts again after the last one</param>
    /// <param name="transform">Position, rotation and size</param>
    /// <param name="tint">Colour multiplied with the model</param>
    public void Draw(int anim, int frame, Matrix4x4 transform, Color tint)
    {
        anim = Math.Clamp(anim, 0, Frames.Length - 1); // comes from the network
        frame = (frame % Frames[anim] + Frames[anim]) % Frames[anim];

        Rlgl.EnableShader(_shader.Id);
        fixed (Vector4* p = &_bones[_starts[anim] + frame * _boneCount * 3])
            Rlgl.SetUniform(_bonesLocation, p, (int)ShaderUniformDataType.Vec4, _boneCount * 3);

        Matrix4x4 matrix = Matrix4x4.Transpose(transform); // Raylib stores its matrices the other way round
        foreach ((Mesh mesh, Material material) in _parts)
        {
            material.Maps[(int)MaterialMapIndex.Albedo].Color = tint;
            DrawMesh(mesh, material, matrix);
        }
    }

    /// <summary>Frees the meshes and their textures</summary>
    public void Unload()
    {
        foreach ((Mesh mesh, Material material) in _parts)
        {
            UnloadMesh(mesh);
            MeshBuilder.UnloadOwnTexture(material.Maps[(int)MaterialMapIndex.Albedo].Texture);
        }
    }
}
