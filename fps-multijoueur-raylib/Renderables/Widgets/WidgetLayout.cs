namespace DeadOpsArcade3D.Renderables.Widgets;

using static Raylib_cs.Raylib;

/// <summary>Sizes used by the launcher. Computed every time, because the size of the window can change</summary>
public static class WidgetLayout
{
    /// <summary>Size of the text</summary>
    public static int FontSize => GetScreenWidth() / 50;

    /// <summary>Height of the buttons at the top</summary>
    public static int TopMenuHeight => FontSize * 2;

    /// <summary>Width of a row of the server list</summary>
    public static int ServerWidth => GetScreenWidth() / 2;

    /// <summary>Height of a row of the server list</summary>
    public static int ServerHeight => (int)(FontSize * 1.5);

    /// <summary>Space between two rows of the server list</summary>
    public static int SpaceBetweenServers => GetScreenHeight() / 75;
}
