namespace DeadOpsArcade3D.Web;

using DeadOpsArcade3D.Interfaces.Services;
using static Raylib_cs.Raylib;

/// <summary>The window is the page of the browser: the page decides its size, and the browser its speed</summary>
public class WebDisplayService : IDisplayService
{
    private readonly ISettingsService _settings;
    private readonly int _width, _height;

    /// <summary>Creates the service</summary>
    /// <param name="settings">Volume of the sound</param>
    /// <param name="width">Width of the page</param>
    /// <param name="height">Height of the page</param>
    public WebDisplayService(ISettingsService settings, int width, int height)
    {
        _settings = settings;
        _width = width;
        _height = height;
    }

    /// <inheritdoc />
    public bool HasWindow => false;

    /// <inheritdoc />
    public bool IsCloseRequested => false;

    /// <inheritdoc />
    public bool IsMouseLost { get; set; }

    /// <inheritdoc />
    public bool IsTouch { get; init; }

    /// <inheritdoc />
    public bool IsNetworkBlocked { get; init; }

    /// <inheritdoc />
    public void Open()
    {
        InitWindow(_width, _height, "Dead Ops 3D");
        InitAudioDevice();
        Apply();
    }

    /// <inheritdoc />
    public void Close()
    {
        _settings.Save();
    }

    /// <inheritdoc />
    public void Apply()
    {
        SetTargetFPS(0); // the page asks for each frame: waiting here would freeze it
        SetMasterVolume(_settings.Current.Volume);
    }

    /// <inheritdoc />
    public void Update()
    {
    }

    /// <summary>Follows the size of the page</summary>
    public void Resize(int width, int height)
    {
        SetWindowSize(width, height);
    }
}
