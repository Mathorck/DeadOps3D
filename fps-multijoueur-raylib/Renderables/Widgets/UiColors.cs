namespace DeadOpsArcade3D.Renderables.Widgets;

/// <summary>Colours of the menus. The four bright ones are the colours of the LEDs on the map</summary>
public static class UiColors
{
    /// <summary>Background of the panels</summary>
    public static readonly Color Panel = new(18, 19, 28, 225);

    /// <summary>Background of the rows and of the text fields</summary>
    public static readonly Color Row = new(255, 255, 255, 16);

    /// <summary>A row under the mouse</summary>
    public static readonly Color RowHover = new(255, 255, 255, 38);

    /// <summary>Background of the ordinary buttons</summary>
    public static readonly Color Widget = new(66, 70, 88, 255);

    /// <summary>An ordinary button under the mouse</summary>
    public static readonly Color WidgetHover = new(98, 104, 128, 255);

    /// <summary>Main text</summary>
    public static readonly Color Text = new(240, 242, 248, 255);

    /// <summary>Less important text</summary>
    public static readonly Color Dim = new(164, 170, 190, 255);

    /// <summary>Text on a bright button</summary>
    public static readonly Color Dark = new(14, 15, 22, 255);

    /// <summary>Something went wrong</summary>
    public static readonly Color Error = new(255, 104, 92, 255);

    /// <summary>Blue LEDs</summary>
    public static readonly Color Cyan = new(64, 208, 255, 255);

    /// <summary>Pink LEDs</summary>
    public static readonly Color Pink = new(255, 92, 184, 255);

    /// <summary>Orange LEDs</summary>
    public static readonly Color Orange = new(255, 156, 60, 255);

    /// <summary>Green LEDs</summary>
    public static readonly Color Green = new(116, 240, 116, 255);
}
