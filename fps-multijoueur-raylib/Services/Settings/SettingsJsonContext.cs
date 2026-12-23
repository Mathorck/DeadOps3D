namespace DeadOpsArcade3D.Services.Settings;

using System.Text.Json.Serialization;
using DeadOpsArcade3D.Models.Settings;

/// <summary>Code to read and write the settings, generated when the game is built: a browser cannot generate it itself</summary>
[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(GameSettings))]
internal partial class SettingsJsonContext : JsonSerializerContext
{
}
