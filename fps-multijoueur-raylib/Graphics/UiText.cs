namespace DeadOpsArcade3D.Graphics;

using System.Numerics;
using static Raylib_cs.Raylib;

/// <summary>
///     Writes the text of the menus. The font is loaded once per size, so the letters are always sharp
/// </summary>
public static class UiText
{
    private const string PATH = "ressources/fonts/ChakraPetch-SemiBold.ttf";
    private const string EXTRA_CHARACTERS = "ŒœŸ’…«»";
    private const int MIN_SIZE = 9;
    private const int MAX_FONTS = 24; // resizing the window creates new sizes: do not keep them all

    private static readonly Dictionary<int, Font> _fonts = new();

    // ASCII and all the accents of French
    private static readonly int[] _characters = Enumerable.Range(32, 95).Concat(Enumerable.Range(160, 96))
        .Concat(EXTRA_CHARACTERS.Select(character => (int)character)).ToArray();

    /// <summary>Writes a text from its top left corner</summary>
    public static void Draw(string text, float x, float y, float size, Color color)
    {
        Font font = GetFont(size);
        DrawTextEx(font, text, new Vector2(MathF.Round(x), MathF.Round(y)), font.BaseSize, 0, color);
    }

    /// <summary>Writes a text in the middle of an area</summary>
    public static void DrawCentered(string text, Rectangle area, float size, Color color)
    {
        Draw(text, area.X + (area.Width - Measure(text, size)) / 2, area.Y + (area.Height - size) / 2, size, color);
    }

    /// <summary>Width of a text, in pixels</summary>
    public static float Measure(string text, float size)
    {
        Font font = GetFont(size);
        return MeasureTextEx(font, text, font.BaseSize, 0).X;
    }

    /// <summary>Largest size, up to this one, at which the text is not wider than the space it has</summary>
    public static float Fit(string text, float size, float width)
    {
        float measured = Measure(text, size);
        return measured <= width ? size : MathF.Floor(size * width / measured);
    }

    /// <summary>Frees the fonts. Call before the window closes</summary>
    public static void Unload()
    {
        foreach (Font font in _fonts.Values) UnloadFont(font);
        _fonts.Clear();
    }

    private static Font GetFont(float size)
    {
        int pixels = Math.Max(MIN_SIZE, (int)MathF.Round(size));
        if (_fonts.TryGetValue(pixels, out Font font)) return font;
        if (_fonts.Count >= MAX_FONTS) Unload();
        return _fonts[pixels] = LoadFontEx(PATH, pixels, _characters, _characters.Length);
    }
}
