namespace DeadOpsArcade3D.Interfaces.Services;

using System.Numerics;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;

/// <summary>Turns the fingers on the screen into what the player asks for, during a game on a phone or a tablet</summary>
public interface ITouchInputService
{
    /// <summary>True while the fingers control the player. Setting it to false forgets them, and stands the player up</summary>
    bool IsActive { get; set; }

    /// <summary>Where the controls are</summary>
    TouchLayout Layout { get; }

    /// <summary>Finger on the joystick, null if there is none</summary>
    Finger? Stick { get; }

    /// <summary>True if the player asked to stay crouched</summary>
    bool IsCrouching { get; }

    /// <summary>True while the player wants to see the list of players</summary>
    bool IsPlayerListRequested { get; }

    /// <summary>
    ///     Where the finger on the emote button was dragged to: zero is where it landed, a length of 1 is the edge of the wheel
    ///     (it can be more). Y goes down. Null while the button is not held
    /// </summary>
    Vector2? EmoteDrag { get; }

    /// <summary>True while a finger is on this button</summary>
    bool IsDown(TouchButton button);

    /// <summary>Tells the size of the screen. Call once per frame</summary>
    void Resize(float width, float height);

    /// <summary>A finger lands on the screen</summary>
    /// <param name="id">Identifies the finger until it is lifted</param>
    /// <param name="position">Position in pixels</param>
    void Press(int id, Vector2 position);

    /// <summary>A finger moves</summary>
    void Move(int id, Vector2 position);

    /// <summary>A finger is lifted</summary>
    void Release(int id);

    /// <summary>Reads the controls. Call once per frame</summary>
    /// <param name="input">Receives the controls. A press is only added to it, so that it is kept until the next logic step</param>
    /// <returns>Movement of the camera since the last call, to the right and down, in units of the layout</returns>
    Vector2 Read(ref PlayerInput input);

    /// <summary>True once after each press on the menu button</summary>
    bool TakeMenuRequest();
}
