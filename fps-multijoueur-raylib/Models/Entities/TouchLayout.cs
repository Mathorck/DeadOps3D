namespace DeadOpsArcade3D.Models.Entities;

using System.Numerics;
using DeadOpsArcade3D.Models.Enums;

/// <summary>
///     Where the touch controls are, in pixels. They leave the corners to the health, the ammo and the map,
///     and the top left corner to the number of images per second
/// </summary>
public class TouchLayout
{
    // In units. A button of 14 is about 50 CSS pixels (8 mm) on a small phone
    private const float SIZE = 14, GAP = 2.5f, FIRE_WIDTH = 24;
    private const float RIGHT = 6, BOTTOM = 18; // space around the buttons on the right
    private const float TOP = 3, TOP_LEFT = 18;
    private const float STICK_RADIUS = 13, STICK_LEFT = 28, STICK_BOTTOM = 36;
    private const float MARGIN = GAP / 2; // a finger just next to a button still presses it

    private readonly Dictionary<TouchButton, Rectangle> _buttons;

    /// <summary>Places everything</summary>
    /// <param name="width">Width of the screen</param>
    /// <param name="height">Height of the screen</param>
    public TouchLayout(float width, float height)
    {
        Width = width;
        Height = height;
        // Less than the unit of the menus on a tablet: the fingers do not grow with the screen
        Unit = Math.Min(height / 100f, width / 185f);

        const float STEP = SIZE + GAP;
        float right = width / Unit - RIGHT, bottom = height / Unit - BOTTOM;
        float near = right - FIRE_WIDTH - STEP, far = near - STEP;
        _buttons = new Dictionary<TouchButton, Rectangle>
        {
            [TouchButton.Fire] = Place(right - FIRE_WIDTH, bottom - STEP - SIZE, FIRE_WIDTH, STEP + SIZE),
            [TouchButton.Jump] = Place(near, bottom - SIZE, SIZE, SIZE),
            [TouchButton.Reload] = Place(near, bottom - STEP - SIZE, SIZE, SIZE),
            [TouchButton.Crouch] = Place(far, bottom - SIZE, SIZE, SIZE),
            [TouchButton.Emote] = Place(far, bottom - STEP - SIZE, SIZE, SIZE),
            [TouchButton.Menu] = Place(TOP_LEFT, TOP, SIZE, SIZE),
            [TouchButton.Scores] = Place(TOP_LEFT + STEP, TOP, SIZE, SIZE)
        };
    }

    /// <summary>Width of the screen</summary>
    public float Width { get; }

    /// <summary>Height of the screen</summary>
    public float Height { get; }

    /// <summary>Size of one unit</summary>
    public float Unit { get; }

    /// <summary>Position and size of each button</summary>
    public IReadOnlyDictionary<TouchButton, Rectangle> Buttons => _buttons;

    /// <summary>How far the joystick can be pushed</summary>
    public float StickRadius => STICK_RADIUS * Unit;

    /// <summary>Where the joystick is drawn while no finger is on it</summary>
    public Vector2 StickRest => new(STICK_LEFT * Unit, Height - STICK_BOTTOM * Unit);

    /// <summary>True on the side of the joystick, false on the side of the camera</summary>
    public bool IsStickSide(Vector2 position)
    {
        return position.X < Width / 2;
    }

    /// <summary>Button under a finger, null if there is none</summary>
    public TouchButton? FindButton(Vector2 position)
    {
        float margin = MARGIN * Unit;
        foreach ((TouchButton button, Rectangle area) in _buttons)
            if (position.X >= area.X - margin && position.X < area.X + area.Width + margin &&
                position.Y >= area.Y - margin && position.Y < area.Y + area.Height + margin)
                return button;
        return null;
    }

    private Rectangle Place(float x, float y, float width, float height)
    {
        return new Rectangle(x * Unit, y * Unit, width * Unit, height * Unit);
    }
}
