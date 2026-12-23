namespace DeadOpsArcade3D.Interfaces.Services;

/// <summary>Remembers the player's nickname</summary>
public interface INicknameService
{
    /// <summary>The nickname in use</summary>
    string Nickname { get; }

    /// <summary>Reads the nickname of the last time, empty if there is none</summary>
    void Load();

    /// <summary>Changes the nickname and saves it</summary>
    void Save(string nickname);
}
