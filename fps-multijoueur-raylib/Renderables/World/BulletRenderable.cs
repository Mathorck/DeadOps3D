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
                new Vector3(0.01f), Color.White);
        }
    }

    /// <inheritdoc />
    public unsafe void Unload()
    {
        for (int i = 0; i < _model.MaterialCount; i++)
            MeshBuilder.UnloadOwnTexture(_model.Materials[i].Maps[(int)MaterialMapIndex.Albedo].Texture);
        UnloadModel(_model);
    }
}
