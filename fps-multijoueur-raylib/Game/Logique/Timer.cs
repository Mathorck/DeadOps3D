namespace DeadOpsArcade3D.Game;

public class Timer
{
    private readonly float timeToWait;
    private float time;

    public Timer(float timeToWait)
    {
        this.timeToWait = timeToWait;
    }

    public bool IsRunning { get; private set; }
    public bool IsFinished { get; private set; }

    /// <summary>Remet à zéro et démarre</summary>
    public void Start()
    {
        time = 0;
        IsFinished = false;
        IsRunning = true;
    }

    public void Reset()
    {
        time = 0;
        IsFinished = false;
        IsRunning = false;
    }

    public void Update(float secondes)
    {
        if (!IsRunning) return;
        time += secondes;
        if (time < timeToWait) return;
        IsRunning = false;
        IsFinished = true;
    }
}
