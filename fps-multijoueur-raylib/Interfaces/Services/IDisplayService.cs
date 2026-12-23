namespace DeadOpsArcade3D.Interfaces.Services;

/// <summary>Applies the settings to the window and to the sound</summary>
public interface IDisplayService
{
    /// <summary>Opens the window and the sound</summary>
    void Open();

    /// <summary>Saves the settings, then closes the window and the sound</summary>
    void Close();

    /// <summary>Applies the settings after a change</summary>
    void Apply();

    /// <summary>Call once per frame on every screen</summary>
    void Update();
}
