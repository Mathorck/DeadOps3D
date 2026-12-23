namespace DeadOpsArcade3D.Services.Settings;

using DeadOpsArcade3D.Interfaces.Services;

/// <inheritdoc />
public class NicknameService : INicknameService
{
    /// <summary>Maximum length of a nickname</summary>
    public const int MAX_LENGTH = 25;

    private const string FILE = "nickname.txt";

    /// <inheritdoc />
    public string Nickname { get; private set; } = "";

    /// <inheritdoc />
    public void Load()
    {
        try
        {
            string nickname = File.Exists(FILE) ? File.ReadAllText(FILE).Trim() : "";
            Nickname = nickname.Length > MAX_LENGTH ? nickname[..MAX_LENGTH] : nickname;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Nickname = "";
        }
    }

    /// <inheritdoc />
    public void Save(string nickname)
    {
        Nickname = nickname;
        try
        {
            File.WriteAllText(FILE, nickname);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Too bad, it will have to be typed again next time
        }
    }
}
