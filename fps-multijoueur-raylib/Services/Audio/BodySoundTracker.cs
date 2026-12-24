namespace DeadOpsArcade3D.Services.Audio;

using System.Numerics;
using DeadOpsArcade3D.Models.Enums;

/// <summary>Finds what a player should be heard doing, from the way he moves</summary>
public class BodySoundTracker
{
    private const float STRIDE = 0.65f; // distance between two steps
    private const float MAX_MOVE = 1f; // more in a single step is a new start somewhere else
    private const float GROUND = 0.01f;

    private Vector2? _position;
    private bool _wasOnGround = true;
    private float _distance;

    /// <summary>Call it once per logic step</summary>
    /// <param name="position">Position of the player, whatever its height</param>
    /// <param name="feet">Height of the feet above the ground</param>
    /// <param name="isCrouching">A crouched player walks without a sound</param>
    public BodySound Update(Vector3 position, float feet, bool isCrouching)
    {
        Vector2 now = new(position.X, position.Z);
        float move = _position is { } previous ? Vector2.Distance(previous, now) : 0;
        bool isOnGround = feet <= GROUND, wasOnGround = _wasOnGround;
        _position = now;
        _wasOnGround = isOnGround;

        if (move > MAX_MOVE)
        {
            _distance = 0;
            return BodySound.None;
        }
        if (isOnGround != wasOnGround)
        {
            _distance = 0;
            return isOnGround ? BodySound.Land : BodySound.Jump;
        }
        if (!isOnGround || isCrouching) return BodySound.None;

        _distance += move;
        if (_distance < STRIDE) return BodySound.None;
        _distance -= STRIDE;
        return BodySound.Step;
    }
}
