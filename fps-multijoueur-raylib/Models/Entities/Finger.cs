namespace DeadOpsArcade3D.Models.Entities;

using System.Numerics;
using DeadOpsArcade3D.Models.Enums;

/// <summary>A finger on the screen. What it does is decided where it lands, and never changes</summary>
public class Finger
{
    /// <summary>Creates a finger that has just landed</summary>
    /// <param name="position">Position on the screen</param>
    /// <param name="button">Button under it, null if there is none</param>
    /// <param name="isStick">True if it moves the joystick</param>
    public Finger(Vector2 position, TouchButton? button, bool isStick)
    {
        Position = Origin = position;
        Button = button;
        IsStick = isStick;
    }

    /// <summary>Where the finger landed. For the joystick, its centre: it follows a finger that goes too far</summary>
    public Vector2 Origin { get; set; }

    /// <summary>Where the finger is now</summary>
    public Vector2 Position { get; set; }

    /// <summary>Button the finger landed on, null if there is none</summary>
    public TouchButton? Button { get; }

    /// <summary>True if the finger moves the joystick</summary>
    public bool IsStick { get; }

    /// <summary>True if the finger turns the camera</summary>
    public bool IsLook => Button == TouchButton.Fire || (Button == null && !IsStick);
}
