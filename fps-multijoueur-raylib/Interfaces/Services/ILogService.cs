namespace DeadOpsArcade3D.Interfaces.Services;

/// <summary>Writes messages to the console. Never give it personal data, such as an IP address</summary>
public interface ILogService
{
    /// <summary>Something worked</summary>
    void Success(string message);

    /// <summary>Something to know about</summary>
    void Warning(string message);

    /// <summary>Something failed. Also written to Errorlog.txt</summary>
    void Error(string message);
}
