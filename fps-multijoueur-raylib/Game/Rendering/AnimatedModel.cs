using System.Numerics;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Game;

/// <summary>
///     .glb model animated by the graphics card.
///     Raylib recomputes every vertex on the CPU and sends the whole model again each frame. Here we only send
///     the bone positions, prepared at load time, and everything without a texture is drawn in one go
/// </summary>
public unsafe class AnimatedModel
{
    private const int MAX_BONES = 48; // bones[144] in the shader

    private readonly List<(Mesh Mesh, Material Material)> parts = new();
    private readonly Shader shader;
    private readonly int bonesLocation;
    private readonly int boneCount;
    private readonly int[] starts;
    private readonly Vector4[] bones; // all animations one after the other, 3 rows per bone

    /// <summary>Number of frames of each animation</summary>
    public readonly int[] Frames;

    public AnimatedModel(string file, Shader shader)
    {
        this.shader = shader;
        bonesLocation = GetShaderLocation(shader, "bones");

        Model model = LoadModel(file);
        int animCount = 0;
        ModelAnimation* anims = LoadModelAnimations(file, ref animCount);
        boneCount = model.BoneCount;
        if (animCount == 0 || boneCount is 0 or > MAX_BONES)
            throw new InvalidDataException($"{file}: needs animations and between 1 and {MAX_BONES} bones");

        Frames = new int[animCount];
        starts = new int[animCount];
        int total = 0;
        for (int a = 0; a < animCount; a++)
        {
            Frames[a] = anims[a].FrameCount;
            starts[a] = total;
            total += Frames[a] * boneCount * 3;
        }
        bones = new Vector4[total];
        for (int a = 0; a < animCount; a++)
        for (int f = 0; f < Frames[a]; f++)
        for (int b = 0; b < boneCount; b++)
            ComputeBone(model.BindPose[b], anims[a].FramePoses[f][b], starts[a] + (f * boneCount + b) * 3);

        BuildParts(model);
        UnloadModelAnimations(anims, animCount);
        UnloadModel(model); // keeps the textures, which are still in use
    }

    // Same maths as UpdateModelAnimation in Raylib 5.0
    private void ComputeBone(Transform rest, Transform pose, int i)
    {
        Matrix4x4 r = Matrix4x4.Transpose(Matrix4x4.CreateFromQuaternion(pose.Rotation * Quaternion.Inverse(rest.Rotation)));
        Vector3 t = pose.Translation - Vector3.Transform(rest.Translation, pose.Rotation * Quaternion.Inverse(rest.Rotation));
        Vector3 s = pose.Scale;
        bones[i] = new Vector4(r.M11 * s.X, r.M12 * s.Y, r.M13 * s.Z, t.X);
        bones[i + 1] = new Vector4(r.M21 * s.X, r.M22 * s.Y, r.M23 * s.Z, t.Y);
        bones[i + 2] = new Vector4(r.M31 * s.X, r.M32 * s.Y, r.M33 * s.Z, t.Z);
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
                    new Vector2(mesh.BoneIds[v * 4] + mesh.BoneIds[v * 4 + 1] * 256, mesh.BoneIds[v * 4 + 2] + mesh.BoneIds[v * 4 + 3] * 256)));
            }
            if (texture) AddPart(builder, albedo.Texture);
        }
        AddPart(shared, null);
    }

    private void AddPart(MeshBuilder builder, Texture2D? texture)
    {
        if (builder.IsEmpty) return;
        Material material = MeshBuilder.CreateMaterial(shader);
        if (texture is { } t) MeshBuilder.SetTexture(ref material, MaterialMapIndex.Albedo, t);
        MeshBuilder.SetTexture(ref material, MaterialMapIndex.Metalness, Lighting.Texture); // = texture1 in the shader
        parts.Add((builder.Build(true), material));
    }

    public void Draw(int anim, int frame, Matrix4x4 transform, Color tint)
    {
        anim = Math.Clamp(anim, 0, Frames.Length - 1); // comes from the network
        frame = (frame % Frames[anim] + Frames[anim]) % Frames[anim];

        Rlgl.EnableShader(shader.Id);
        fixed (Vector4* p = &bones[starts[anim] + frame * boneCount * 3])
            Rlgl.SetUniform(bonesLocation, p, (int)ShaderUniformDataType.Vec4, boneCount * 3);

        Matrix4x4 matrix = Matrix4x4.Transpose(transform); // Raylib stores its matrices the other way round
        foreach ((Mesh mesh, Material material) in parts)
        {
            material.Maps[(int)MaterialMapIndex.Albedo].Color = tint;
            DrawMesh(mesh, material, matrix);
        }
    }

    public void Unload()
    {
        foreach ((Mesh mesh, Material _) in parts) UnloadMesh(mesh);
    }
}
