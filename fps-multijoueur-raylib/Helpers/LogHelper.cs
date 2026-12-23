namespace DeadOpsArcade3D.Helpers;

/// <summary>Writes messages to the console. Never give it personal data, such as an IP address</summary>
public static class LogHelper
{
    private const string FILE = "Errorlog.txt";

    /// <summary>Something worked</summary>
    public static void Success(string message)
    {
        Write(message, ConsoleColor.Green);
    }

    /// <summary>Something to know about</summary>
    public static void Warning(string message)
    {
        Write(message, ConsoleColor.Yellow);
    }

    /// <summary>Something failed. Also written to Errorlog.txt</summary>
    public static void Error(string message)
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
        if (OperatingSystem.IsBrowser()) // no colours there
        {
            Console.WriteLine("INFO: GAME: " + message);
            return;
        }

        ConsoleColor old = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.WriteLine("INFO: GAME: " + message);
        Console.ForegroundColor = old;
    }
}
