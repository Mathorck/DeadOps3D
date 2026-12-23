namespace DeadOpsArcade3D.Graphics;

using static Raylib_cs.Raylib;

/// <summary>Writes the text of the menus, with the pixel font of Raylib</summary>
public static class UiText
{
    private const int MIN_SIZE = 10; // the real size of the font: smaller letters lose pixels

    /// <summary>Writes a text from its top left corner</summary>
    public static void Draw(string text, float x, float y, float size, Color color)
    {
        DrawText(text, (int)MathF.Round(x), (int)MathF.Round(y), ToPixels(size), color);
    }

    /// <summary>Writes a text in the middle of an area</summary>
    public static void DrawCentered(string text, Rectangle area, float size, Color color)
    {
        Draw(text, area.X + (area.Width - Measure(text, size)) / 2, area.Y + (area.Height - size) / 2, size, color);
    }

    /// <summary>Width of a text, in pixels</summary>
    public static float Measure(string text, float size)
    {
        return MeasureText(text, ToPixels(size));
    }

    /// <summary>Largest size, up to this one, at which the text is not wider than the space it has</summary>
    public static float Fit(string text, float size, float width)
    {
        float measured = Measure(text, size);
        return measured <= width ? size : MathF.Floor(size * width / measured);
    }

    private static int ToPixels(float size)
    {
        return Math.Max(MIN_SIZE, (int)MathF.Round(size));
    }
}
