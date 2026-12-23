namespace DeadOpsArcade3D.Renderables.World;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;

/// <summary>Draws the other players</summary>
public class PlayerRenderable : IRenderable
{
    private const float SOLE_HEIGHT = 0.01f; // so the soles do not flicker with the ground

    private readonly IRemotePlayerService _players;
    private readonly Lighting _lighting;
    private readonly Visibility _visibility;
    private readonly CharacterModels _models;

    /// <summary>Creates the characters</summary>
    public PlayerRenderable(IRemotePlayerService players, CharacterModels models, Lighting lighting, Visibility visibility)
    {
        _players = players;
        _models = models;
        _lighting = lighting;
        _visibility = visibility;
    }

    /// <inheritdoc />
    public void Load()
    {
        _models.Load(_lighting.Texture);
    }

    /// <inheritdoc />
    public void Draw(in Frame frame)
    {
        foreach (Player player in _players.Players.Values)
        {
            Vector3 position = Vector3.Lerp(player.PreviousPosition, player.Position, frame.Alpha);
            if (!_visibility.IsVisible(position, 0.45f)) continue;

            Vector3 feet = position with { Y = float.Lerp(player.PreviousFeet, player.Feet, frame.Alpha) + SOLE_HEIGHT };
            _models.Draw(player.Skin, player.Animation, player.AnimationFrame, feet, player.Angle);
        }
    }

    /// <inheritdoc />
    public void Unload()
    {
        _models.Unload();
    }
}
