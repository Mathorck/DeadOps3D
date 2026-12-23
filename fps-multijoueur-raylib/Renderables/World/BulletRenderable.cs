namespace DeadOpsArcade3D.Renderables.World;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using static Raylib_cs.Raylib;

/// <summary>Draws the bullets in flight</summary>
public class BulletRenderable : IRenderable
{
    private const float LENGTH = 0.1f;

    private readonly IBulletService _bullets;
    private readonly Psx _psx;
    private readonly Lighting _lighting;
    private readonly Visibility _visibility;
    private Model _model;

    /// <summary>Creates the bullets</summary>
    public BulletRenderable(IBulletService bullets, Psx psx, Lighting lighting, Visibility visibility)
    {
        _bullets = bullets;
        _psx = psx;
        _lighting = lighting;
        _visibility = visibility;
    }

    /// <inheritdoc />
    public unsafe void Load()
    {
        _model = LoadModel("ressources/model3d/ammo/bullet.glb");
        MeshBuilder.UnloadUnusedTextures(_model);
        _model.Transform = Matrix4x4.Transpose(LayDown(GetModelBoundingBox(_model))); // Raylib stores its matrices the other way round
        for (int i = 0; i < _model.MaterialCount; i++)
        {
            _model.Materials[i].Shader = _psx.ObjectShader;
            MeshBuilder.SetTexture(ref _model.Materials[i], MaterialMapIndex.Metalness, _lighting.Texture);
        }
    }

    /// <inheritdoc />
    public void Draw(in Frame frame)
    {
        foreach (Bullet bullet in _bullets.Bullets)
        {
            Vector3 position = Vector3.Lerp(bullet.PreviousPosition, bullet.Position, frame.Alpha);
            if (!_visibility.IsVisible(position, 0.1f)) continue;
            DrawModelEx(_model, position, Vector3.UnitY, MathF.Atan2(bullet.Direction.X, bullet.Direction.Z) * 180f / MathF.PI,
                Vector3.One, Color.White);
        }
    }

    /// <inheritdoc />
    public unsafe void Unload()
    {
        for (int i = 0; i < _model.MaterialCount; i++)
            MeshBuilder.UnloadOwnTexture(_model.Materials[i].Maps[(int)MaterialMapIndex.Albedo].Texture);
        UnloadModel(_model);
    }

    /// <summary>
    ///     The bullet stands up in its file, at any size: puts it in the direction of the shot, centred, with the right length
    /// </summary>
    private static Matrix4x4 LayDown(BoundingBox box)
    {
        return Matrix4x4.CreateTranslation(-(box.Min + box.Max) / 2) * Matrix4x4.CreateRotationX(MathF.PI / 2) *
               Matrix4x4.CreateScale(LENGTH / (box.Max.Y - box.Min.Y));
    }
}
