namespace DeadOpsArcade3D.Services.Logging;

using DeadOpsArcade3D.Interfaces.Services;

/// <inheritdoc />
public class LogService : ILogService
{
    private const string FILE = "Errorlog.txt";

    /// <inheritdoc />
    public void Success(string message)
    {
        Write(message, ConsoleColor.Green);
    }

    /// <inheritdoc />
    public void Warning(string message)
    {
        Write(message, ConsoleColor.Yellow);
    }

    /// <inheritdoc />
    public void Error(string message)
    {
        Write(message, ConsoleColor.Red);
        try
        {
            File.AppendAllText(FILE, message + Environment.NewLine);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The game can run without its log file
        }
    }

    private static void Write(string message, ConsoleColor color)
    {
        ConsoleColor old = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.WriteLine("INFO: GAME: " + message);
        Console.ForegroundColor = old;
    }
}
