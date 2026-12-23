namespace DeadOpsArcade3D.Services.Gameplay;

using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;

/// <inheritdoc />
public class KillFeedService : IKillFeedService
{
    /// <summary>Time a line stays on the screen, in seconds</summary>
    public const float DURATION = 6f;

    private const int MAX_MESSAGES = 5;

    private readonly List<KillMessage> _messages = new();

    /// <inheritdoc />
    public IReadOnlyList<KillMessage> Messages => _messages;

    /// <inheritdoc />
    public void Add(KillMessage message)
    {
        _messages.Insert(0, message);
        if (_messages.Count > MAX_MESSAGES) _messages.RemoveAt(MAX_MESSAGES);
    }

    /// <inheritdoc />
    public void Update()
    {
        foreach (KillMessage message in _messages) message.Age += GameplayService.STEP;
        _messages.RemoveAll(message => message.Age >= DURATION);
    }
}
