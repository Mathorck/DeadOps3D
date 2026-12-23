namespace DeadOpsArcade3D.Interfaces.Services;

using DeadOpsArcade3D.Models.Settings;

/// <summary>Keeps the player's settings from one game to the next</summary>
public interface ISettingsService
{
    /// <summary>The settings in use. Changes when they are loaded or reset, so never keep a copy</summary>
    GameSettings Current { get; }

    /// <summary>Reads the file, or starts with the default settings</summary>
    void Load();

    /// <summary>Writes the file</summary>
    void Save();

    /// <summary>Goes back to the default settings. The character is a choice, not a setting: it stays the same</summary>
    void Reset();
}
