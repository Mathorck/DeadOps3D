namespace DeadOpsArcade3D.Services.Gameplay;

using System.Numerics;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;

/// <inheritdoc />
public class EmoteService : IEmoteService
{
    /// <summary>Radius of the centre of the wheel, where nothing is selected. The outer radius is 1</summary>
    public const float DEAD_ZONE = 0.4f;

    private const float RANGE = 4f; // degrees of the camera from the centre to the edge of the wheel

    private static readonly Emote[] _emotes =
    {
        new(AnimationState.Dance, "Danse", 3.33f, true),
        new(AnimationState.ThumbsUp, "Pouce levé", 1.58f),
        new(AnimationState.WalkJump, "Saut", 0.83f),
        new(AnimationState.Wave, "Salut", 1.83f),
        new(AnimationState.No, "Non", 1.67f),
        new(AnimationState.Yes, "Oui", 1.67f)
    };

    private Emote? _current;
    private float _time;

    /// <inheritdoc />
    public IReadOnlyList<Emote> Emotes => _emotes;

    /// <inheritdoc />
    public bool IsOpen { get; private set; }

    /// <inheritdoc />
    public Vector2 Pointer { get; private set; }

    /// <inheritdoc />
    public AnimationState? Selected
    {
        get
        {
            if (!IsOpen || Pointer.Length() < DEAD_ZONE) return null;
            float turns = MathF.Atan2(Pointer.X, -Pointer.Y) / MathF.Tau; // 0 at the top, clockwise
            int index = (int)MathF.Round(turns * _emotes.Length);
            return _emotes[(index + _emotes.Length) % _emotes.Length].Animation;
        }
    }

    /// <inheritdoc />
    public AnimationState? Current => _current?.Animation;

    /// <inheritdoc />
    public void Open()
    {
        IsOpen = true;
        Pointer = Vector2.Zero;
    }

    /// <inheritdoc />
    public void Point(Vector2 delta)
    {
        PointAt(Pointer + delta / RANGE);
    }

    /// <inheritdoc />
    public void PointAt(Vector2 direction)
    {
        if (!IsOpen) return;
        float length = direction.Length();
        Pointer = length > 1 ? direction / length : direction;
    }

    /// <inheritdoc />
    public void Close()
    {
        AnimationState? selected = Selected;
        Cancel();
        if (selected is { } emote) Play(emote);
    }

    /// <inheritdoc />
    public void Cancel()
    {
        IsOpen = false;
        Pointer = Vector2.Zero;
    }

    /// <inheritdoc />
    public void Play(AnimationState emote)
    {
        if (emote == Current) return;
        _current = Array.Find(_emotes, e => e.Animation == emote);
        _time = 0;
    }

    /// <inheritdoc />
    public void Stop()
    {
        _current = null;
    }

    /// <inheritdoc />
    public void Update()
    {
        if (_current == null || _current.IsRepeated) return;
        _time += GameplayService.STEP;
        if (_time >= _current.Duration) Stop();
    }
}
