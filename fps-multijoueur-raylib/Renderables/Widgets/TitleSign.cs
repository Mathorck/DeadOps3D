namespace DeadOpsArcade3D.Renderables.Widgets;

using System.Numerics;
using static Raylib_cs.Raylib;

/// <summary>The name of the game, made of the same LED tubes as the walls. The letters light up one after the other</summary>
public class TitleSign
{
    private const float LETTER_WIDTH = 4, LETTER_HEIGHT = 6, LETTER_STEP = 5.7f, SPACE = 3.2f; // in cells of the letters
    private const float DELAY = 0.07f; // seconds between two letters
    private const float FLICKER = 0.16f;
    private const float GLOW_STEP = 0.7f, GLOW_RADIUS = 3f; // in cells

    private static readonly Color _mount = new(12, 12, 18, 255);
    private static readonly Color _off = new(52, 55, 70, 255);

    // Each letter is a list of tubes, and each tube a list of points
    private static readonly Dictionary<char, Vector2[][]> _letters = new()
    {
        ['D'] = new[] { Tube(0, 0, 3, 0, 4, 1, 4, 5, 3, 6, 0, 6, 0, 0) },
        ['E'] = new[] { Tube(4, 0, 0, 0, 0, 6, 4, 6), Tube(0, 3, 3, 3) },
        ['A'] = new[] { Tube(0, 6, 0, 1, 1, 0, 3, 0, 4, 1, 4, 6), Tube(0, 3.6f, 4, 3.6f) },
        ['O'] = new[] { Tube(1, 0, 3, 0, 4, 1, 4, 5, 3, 6, 1, 6, 0, 5, 0, 1, 1, 0) },
        ['P'] = new[] { Tube(0, 6, 0, 0, 3, 0, 4, 1, 4, 2.6f, 3, 3.6f, 0, 3.6f) },
        ['S'] = new[] { Tube(4, 0, 1, 0, 0, 1, 0, 2, 1, 3, 3, 3, 4, 4, 4, 5, 3, 6, 0, 6) },
        ['3'] = new[] { Tube(0, 0, 3, 0, 4, 1, 4, 5, 3, 6, 0, 6), Tube(1, 3, 4, 3) }
    };

    private static readonly (string Text, Color Color)[] _words = { ("DEAD", UiColors.Cyan), ("OPS", UiColors.Pink), ("3D", UiColors.Orange) };

    private readonly double _startedAt = GetTime();

    /// <summary>Draws the sign</summary>
    /// <param name="x">Left of the first letter</param>
    /// <param name="y">Top of the letters</param>
    /// <param name="height">Height of the letters</param>
    public void Draw(float x, float y, float height)
    {
        float cell = height / LETTER_HEIGHT, time = (float)(GetTime() - _startedAt);
        int index = 0;
        foreach ((string word, Color color) in _words)
        {
            foreach (char letter in word)
            {
                float lit = time - index++ * DELAY;
                bool isLit = lit > FLICKER || (lit > 0 && (int)(lit / FLICKER * 5) % 2 == 0);
                DrawLetter(_letters[letter], new Vector2(x, y), cell, isLit ? color : null);
                x += LETTER_STEP * cell;
            }
            x += (SPACE - (LETTER_STEP - LETTER_WIDTH)) * cell;
        }
    }

    private static void DrawLetter(Vector2[][] tubes, Vector2 origin, float cell, Color? color)
    {
        if (color is not { } light)
        {
            DrawTubes(tubes, origin, cell, 1.5f, _mount);
            DrawTubes(tubes, origin, cell, 0.75f, _off);
            return;
        }
        DrawGlow(tubes, origin, cell, light);
        DrawTubes(tubes, origin, cell, 1.5f, _mount);
        DrawTubes(tubes, origin, cell, 0.85f, light);
        DrawTubes(tubes, origin, cell, 0.3f, ColorBrightness(light, 0.75f));
    }

    /// <summary>Soft light around the tubes: many faint discs that add up</summary>
    private static void DrawGlow(Vector2[][] tubes, Vector2 origin, float cell, Color color)
    {
        BeginBlendMode(BlendMode.Additive);
        foreach (Vector2[] tube in tubes)
            for (int i = 1; i < tube.Length; i++)
            {
                int count = Math.Max(1, (int)MathF.Round(Vector2.Distance(tube[i - 1], tube[i]) / GLOW_STEP));
                for (int j = 0; j < count; j++)
                {
                    Vector2 point = origin + Vector2.Lerp(tube[i - 1], tube[i], (j + 0.5f) / count) * cell;
                    DrawCircleGradient(point, GLOW_RADIUS * cell, ColorAlpha(color, 0.09f), ColorAlpha(color, 0));
                }
            }
        EndBlendMode();
    }

    private static void DrawTubes(Vector2[][] tubes, Vector2 origin, float cell, float thickness, Color color)
    {
        foreach (Vector2[] tube in tubes)
            for (int i = 0; i < tube.Length; i++)
            {
                Vector2 point = origin + tube[i] * cell;
                DrawCircleV(point, thickness * cell / 2, color);
                if (i > 0) DrawLineEx(origin + tube[i - 1] * cell, point, thickness * cell, color);
            }
    }

    private static Vector2[] Tube(params float[] coordinates)
    {
        return coordinates.Chunk(2).Select(point => new Vector2(point[0], point[1])).ToArray();
    }
}
