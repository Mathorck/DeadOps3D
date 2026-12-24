namespace DeadOpsArcade3D.Services.Gameplay;

using System.Numerics;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;

/// <inheritdoc />
public class TouchInputService : ITouchInputService
{
    private const float DEAD_ZONE = 0.25f, SPRINT_ZONE = 0.9f; // parts of the radius of the joystick
    private const float DIAGONAL = 0.383f; // sine of 22.5°: the 8 directions have the same angle
    private const float EMOTE_REACH = 14; // in units

    private readonly Dictionary<int, Finger> _fingers = new();
    private bool _isActive, _isMenuRequested;

    // Since the last call to Read
    private bool _jump, _fire, _reload;
    private Vector2 _look;

    /// <inheritdoc />
    public bool IsActive
    {
        get => _isActive;
        set
        {
            _isActive = value;
            if (value) return;
            _fingers.Clear();
            _jump = _fire = _reload = _isMenuRequested = IsCrouching = false;
            _look = Vector2.Zero;
        }
    }

    /// <inheritdoc />
    public TouchLayout Layout { get; private set; } = new(1280, 720);

    /// <inheritdoc />
    public Finger? Stick => _fingers.Values.FirstOrDefault(finger => finger.IsStick);

    /// <inheritdoc />
    public bool IsCrouching { get; private set; }

    /// <inheritdoc />
    public bool IsPlayerListRequested => IsDown(TouchButton.Scores);

    /// <inheritdoc />
    public Vector2? EmoteDrag => _fingers.Values.FirstOrDefault(finger => finger.Button == TouchButton.Emote) is { } finger
        ? (finger.Position - finger.Origin) / (EMOTE_REACH * Layout.Unit)
        : null;

    /// <inheritdoc />
    public bool IsDown(TouchButton button)
    {
        return _fingers.Values.Any(finger => finger.Button == button);
    }

    /// <inheritdoc />
    public void Resize(float width, float height)
    {
        if (width == Layout.Width && height == Layout.Height) return;
        Layout = new TouchLayout(width, height);
        _fingers.Clear(); // the screen was turned: what is under them has changed
    }

    /// <inheritdoc />
    public void Press(int id, Vector2 position)
    {
        if (!IsActive) return;
        TouchButton? button = Layout.FindButton(position);
        bool isStick = button == null && Layout.IsStickSide(position);
        if (isStick && Stick != null) return; // only one joystick
        _fingers[id] = new Finger(position, button, isStick);

        switch (button)
        {
            case TouchButton.Fire:
                _fire = true;
                break;
            case TouchButton.Jump:
                _jump = true;
                break;
            case TouchButton.Reload:
                _reload = true;
                break;
            case TouchButton.Crouch:
                IsCrouching = !IsCrouching;
                break;
        }
    }

    /// <inheritdoc />
    public void Move(int id, Vector2 position)
    {
        if (!_fingers.TryGetValue(id, out Finger? finger)) return;
        if (finger.IsLook) _look += (position - finger.Position) / Layout.Unit;
        finger.Position = position;
        if (!finger.IsStick) return;

        // The centre follows the finger, so going back is always immediate
        Vector2 offset = position - finger.Origin;
        float length = offset.Length();
        if (length > Layout.StickRadius) finger.Origin = position - offset / length * Layout.StickRadius;
    }

    /// <inheritdoc />
    public void Release(int id)
    {
        // The menu only opens now: this finger must not press what appears under it
        if (_fingers.Remove(id, out Finger? finger) && finger.Button == TouchButton.Menu && Layout.FindButton(finger.Position) == TouchButton.Menu)
            _isMenuRequested = true;
    }

    /// <inheritdoc />
    public Vector2 Read(ref PlayerInput input)
    {
        Vector2 push = Stick is { } stick ? (stick.Position - stick.Origin) / Layout.StickRadius : Vector2.Zero;
        float strength = push.Length();
        Vector2 direction = strength < DEAD_ZONE ? Vector2.Zero : push / strength;
        input.Forward = direction.Y < -DIAGONAL;
        input.Backward = direction.Y > DIAGONAL;
        input.Left = direction.X < -DIAGONAL;
        input.Right = direction.X > DIAGONAL;
        input.Sprint = input.Forward && strength >= SPRINT_ZONE;

        input.Crouch = IsCrouching;
        input.Jump |= _jump;
        input.JumpHeld = IsDown(TouchButton.Jump);
        input.Fire |= _fire;
        input.Reload |= _reload;
        _jump = _fire = _reload = false;

        Vector2 look = _look;
        _look = Vector2.Zero;
        return look;
    }

    /// <inheritdoc />
    public bool TakeMenuRequest()
    {
        bool isRequested = _isMenuRequested;
        _isMenuRequested = false;
        return isRequested;
    }
}
