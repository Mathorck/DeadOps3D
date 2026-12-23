namespace DeadOpsArcade3D.Graphics;

using System.Numerics;
using DeadOpsArcade3D.Models.Enums;

/// <summary>The models of all the characters, used by the game and by the launcher</summary>
public class CharacterModels
{
    private const float SCALE = 0.12f;

    private readonly Psx _psx;
    private readonly Dictionary<PlayerSkin, AnimatedModel> _models = new();

    /// <summary>Creates an empty list. The files are read by Load</summary>
    public CharacterModels(Psx psx)
    {
        _psx = psx;
    }

    /// <summary>Loads every character. They are all needed: anyone can join with any of them</summary>
    /// <param name="light">Light of the map, seen from above</param>
    public void Load(Texture2D light)
    {
        foreach (PlayerSkin skin in Enum.GetValues<PlayerSkin>())
            _models[skin] = new AnimatedModel($"ressources/model3d/character/{skin.ToString().ToLowerInvariant()}.glb", _psx.CharacterShader, light);
    }

    /// <summary>Draws a character</summary>
    /// <param name="skin">Which one</param>
    /// <param name="animation">Animation in progress</param>
    /// <param name="frame">Frame of the animation</param>
    /// <param name="feet">Position of the feet</param>
    /// <param name="angle">Angle it is facing, in radians</param>
    public void Draw(PlayerSkin skin, AnimationState animation, int frame, Vector3 feet, float angle)
    {
        _models[skin].Draw((int)animation, frame,
            Matrix4x4.CreateScale(SCALE) * Matrix4x4.CreateRotationY(angle) * Matrix4x4.CreateTranslation(feet), Color.White);
    }

    /// <summary>Number of frames of an animation</summary>
    public int GetFrameCount(PlayerSkin skin, AnimationState animation)
    {
        return _models[skin].Frames[(int)animation];
    }

    /// <summary>Frees the models</summary>
    public void Unload()
    {
        foreach (AnimatedModel model in _models.Values) model.Unload();
        _models.Clear();
    }
}
