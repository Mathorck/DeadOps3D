namespace DeadOpsArcade3D.Renderables.World;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;

/// <summary>Draws the other players</summary>
public class PlayerRenderable : IRenderable
{
    private const float SCALE = 0.12f;
    private const float EYE_HEIGHT = 0.39f;

    private readonly IRemotePlayerService _players;
    private readonly Psx _psx;
    private readonly Lighting _lighting;
    private readonly Visibility _visibility;
    private AnimatedModel? _character;

    /// <summary>Creates the characters</summary>
    public PlayerRenderable(IRemotePlayerService players, Psx psx, Lighting lighting, Visibility visibility)
    {
        _players = players;
        _psx = psx;
        _lighting = lighting;
        _visibility = visibility;
    }

    /// <inheritdoc />
    public void Load()
    {
        _character = new AnimatedModel("ressources/model3d/character/robot.glb", _psx.CharacterShader, _lighting.Texture);
    }

    /// <inheritdoc />
    public void Draw(in Frame frame)
    {
        foreach (Player player in _players.Players.Values)
        {
            Vector3 position = Vector3.Lerp(player.PreviousPosition, player.Position, frame.Alpha);
            if (!_visibility.IsVisible(position, 0.45f)) continue;

            _character!.Draw((int)player.Animation, player.AnimationFrame,
                Matrix4x4.CreateScale(SCALE) * Matrix4x4.CreateRotationY(player.Angle) *
                Matrix4x4.CreateTranslation(position - new Vector3(0, EYE_HEIGHT, 0)), Color.White);
        }
    }

    /// <inheritdoc />
    public void Unload()
    {
        _character!.Unload();
    }
}
