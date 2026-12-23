namespace DeadOpsArcade3D.Interfaces.Services;

using System.Numerics;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;

/// <summary>The emote of the local player, and the wheel to choose it</summary>
public interface IEmoteService : IUpdatable
{
    /// <summary>All the emotes, clockwise on the wheel. The first one is at the top</summary>
    IReadOnlyList<Emote> Emotes { get; }

    /// <summary>True while the wheel is on the screen</summary>
    bool IsOpen { get; }

    /// <summary>Where the wheel is pointed at: zero is the centre, a length of 1 is the outer edge (never more). Y goes down</summary>
    Vector2 Pointer { get; }

    /// <summary>Emote pointed at on the wheel, null if the wheel is closed or if its centre is pointed at</summary>
    AnimationState? Selected { get; }

    /// <summary>Emote being played, null if none</summary>
    AnimationState? Current { get; }

    /// <summary>Opens the wheel, with nothing selected</summary>
    void Open();

    /// <summary>Moves the pointer of the wheel with the mouse. Does nothing if the wheel is closed</summary>
    /// <param name="delta">Movement, in degrees of the camera: the sensitivity of the player then applies to the wheel too</param>
    void Point(Vector2 delta);

    /// <summary>Puts the pointer of the wheel under a finger. Does nothing if the wheel is closed</summary>
    /// <param name="direction">Position from the centre of the wheel, divided by its outer radius</param>
    void PointAt(Vector2 direction);

    /// <summary>Closes the wheel and plays the selected emote, if there is one</summary>
    void Close();

    /// <summary>Closes the wheel without playing anything</summary>
    void Cancel();

    /// <summary>Plays an emote. Does nothing if it is already being played, or if this animation is not an emote</summary>
    void Play(AnimationState emote);

    /// <summary>Stops the current emote</summary>
    void Stop();
}
