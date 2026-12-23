namespace DeadOpsArcade3D.Services.Gameplay;

/// <summary>Counts a duration in game time</summary>
public class Timer
{
    private readonly float _duration;
    private float _time;

    /// <summary>Creates a stopped timer</summary>
    /// <param name="duration">Duration in seconds</param>
    public Timer(float duration)
    {
        _duration = duration;
    }

    /// <summary>True between Start and the end of the duration</summary>
    public bool IsRunning { get; private set; }

    /// <summary>True once the duration is over, until the next Start or Reset</summary>
    public bool IsFinished { get; private set; }

    /// <summary>Resets and starts</summary>
    public void Start()
    {
        _time = 0;
        IsFinished = false;
        IsRunning = true;
    }

    /// <summary>Stops and goes back to zero</summary>
    public void Reset()
    {
        _time = 0;
        IsFinished = false;
        IsRunning = false;
    }

    /// <summary>Moves the time forward</summary>
    /// <param name="seconds">Time since the last call</param>
    public void Update(float seconds)
    {
        if (!IsRunning) return;
        _time += seconds;
        if (_time < _duration) return;
        IsRunning = false;
        IsFinished = true;
    }
}
