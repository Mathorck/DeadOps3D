namespace DeadOpsArcade3D.Services.Settings;

using System.Text.Json;
using System.Text.Json.Serialization;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Settings;

/// <summary>Keeps the player's settings in settings.json</summary>
public class SettingsService : ISettingsService
{
    private const string FILE = "settings.json";

    private static readonly JsonSerializerOptions _json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <inheritdoc />
    public GameSettings Current { get; private set; } = new();

    /// <inheritdoc />
    public void Load()
    {
        try
        {
            if (!File.Exists(FILE)) return;
            Current = JsonSerializer.Deserialize<GameSettings>(File.ReadAllText(FILE), _json) ?? new GameSettings();
            Current.Repair();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            Current = new GameSettings(); // damaged file: start again from the default settings
        }
    }

    /// <inheritdoc />
    public void Save()
    {
        try
        {
            File.WriteAllText(FILE, JsonSerializer.Serialize(Current, _json));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The settings still work until the game is closed
        }
    }

    /// <inheritdoc />
    public void Reset()
    {
        Current = new GameSettings { Skin = Current.Skin };
    }
}
