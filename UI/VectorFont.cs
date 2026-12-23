using System.Globalization;
using OpenTK.Mathematics;

namespace LighthouseKeeper;

public enum TextAlign { Left, Center, Right }

/// <summary>
/// Stroke font drawn entirely with OpenGL thick lines. Every glyph is a set of poly-lines on a
/// 4 x 6 grid, so the game needs no font files, textures or extra libraries.
/// </summary>
public sealed class VectorFont
{
    private static readonly Dictionary<char, float[][]> Glyphs = new Dictionary<char, float[][]>();

    static VectorFont()
    {
        Add('A', "0 0 0 4 2 6 4 4 4 0|0 3 4 3");
        Add('B', "0 0 0 6 3 6 4 5 4 4 3 3 0 3|3 3 4 2 4 1 3 0 0 0");
        Add('C', "4 5 3 6 1 6 0 5 0 1 1 0 3 0 4 1");
        Add('D', "0 0 0 6 2 6 4 4 4 2 2 0 0 0");
        Add('E', "4 6 0 6 0 0 4 0|0 3 3 3");
        Add('F', "4 6 0 6 0 0|0 3 3 3");
        Add('G', "4 5 3 6 1 6 0 5 0 1 1 0 3 0 4 1 4 3 2 3");
        Add('H', "0 0 0 6|4 0 4 6|0 3 4 3");
        Add('I', "1 6 3 6|2 6 2 0|1 0 3 0");
        Add('J', "4 6 4 1 3 0 1 0 0 1");
        Add('K', "0 0 0 6|4 6 0 3 4 0");
        Add('L', "0 6 0 0 4 0");
        Add('M', "0 0 0 6 2 3 4 6 4 0");
        Add('N', "0 0 0 6 4 0 4 6");
        Add('O', "1 0 0 1 0 5 1 6 3 6 4 5 4 1 3 0 1 0");
        Add('P', "0 0 0 6 3 6 4 5 4 4 3 3 0 3");
        Add('Q', "1 0 0 1 0 5 1 6 3 6 4 5 4 1 3 0 1 0|2 2 4 0");
        Add('R', "0 0 0 6 3 6 4 5 4 4 3 3 0 3|2 3 4 0");
        Add('S', "4 5 3 6 1 6 0 5 0 4 1 3 3 3 4 2 4 1 3 0 1 0 0 1");
        Add('T', "0 6 4 6|2 6 2 0");
        Add('U', "0 6 0 1 1 0 3 0 4 1 4 6");
        Add('V', "0 6 2 0 4 6");
        Add('W', "0 6 1 0 2 3 3 0 4 6");
        Add('X', "0 0 4 6|0 6 4 0");
        Add('Y', "0 6 2 3 4 6|2 3 2 0");
        Add('Z', "0 6 4 6 0 0 4 0");
        Add('0', "1 0 0 1 0 5 1 6 3 6 4 5 4 1 3 0 1 0|0 1 4 5");
        Add('1', "1 5 2 6 2 0|1 0 3 0");
        Add('2', "0 5 1 6 3 6 4 5 4 4 0 0 4 0");
        Add('3', "0 5 1 6 3 6 4 5 4 4 3 3 1 3|3 3 4 2 4 1 3 0 1 0 0 1");
        Add('4', "3 0 3 6 0 2 4 2");
        Add('5', "4 6 0 6 0 3 3 3 4 2 4 1 3 0 1 0 0 1");
        Add('6', "4 5 3 6 1 6 0 5 0 1 1 0 3 0 4 1 4 2 3 3 0 3");
        Add('7', "0 6 4 6 1 0");
        Add('8', "1 3 0 4 0 5 1 6 3 6 4 5 4 4 3 3 1 3 0 2 0 1 1 0 3 0 4 1 4 2 3 3");
        Add('9', "0 1 1 0 3 0 4 1 4 5 3 6 1 6 0 5 0 4 1 3 4 3");
        Add('.', "2 0 2 0.2");
        Add(':', "2 1 2 1.2|2 4 2 4.2");
        Add(',', "2 1 2 0 1 -1");
        Add('-', "0 3 4 3");
        Add('+', "2 1 2 5|0 3 4 3");
        Add('=', "0 2 4 2|0 4 4 4");
        Add('/', "0 0 4 6");
        Add('%', "0 0 4 6|0.5 5 0.5 5.2|3.5 1 3.5 1.2");
        Add('!', "2 6 2 2|2 0 2 0.2");
        Add('?', "0 5 1 6 3 6 4 5 4 4 2 3 2 2|2 0 2 0.2");
        Add('(', "3 6 1 4 1 2 3 0");
        Add(')', "1 6 3 4 3 2 1 0");
        Add('<', "4 6 0 3 4 0");
        Add('>', "0 6 4 3 0 0");
        Add('\'', "2 6 2 4");
        Add('_', "0 0 4 0");
        Add('*', "0 1 4 5|0 5 4 1|2 0 2 6");
    }

    private static void Add(char ch, string spec)
    {
        string[] strokes = spec.Split('|');
        var result = new float[strokes.Length][];
        for (int i = 0; i < strokes.Length; i++)
        {
            string[] parts = strokes[i].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var values = new float[parts.Length];
            for (int k = 0; k < parts.Length; k++)
                values[k] = float.Parse(parts[k], CultureInfo.InvariantCulture);
            result[i] = values;
        }
        Glyphs[ch] = result;
    }

    private const float GridHeight = 6f;
    private const float Advance = 5.5f;
    private const float Gap = 1.5f;

    public float Measure(string text, float size)
    {
        if (string.IsNullOrEmpty(text)) return 0f;
        float s = size / GridHeight;
        return (text.Length * Advance - Gap) * s;
    }

    public void Draw(Renderer2D r, string text, float x, float y, float size, Color4 color,
                     TextAlign align = TextAlign.Left, bool shadow = false, float weight = 1f)
    {
        if (string.IsNullOrEmpty(text)) return;
        float width = Measure(text, size);
        if (align == TextAlign.Center) x -= width * 0.5f;
        else if (align == TextAlign.Right) x -= width;

        if (shadow)
        {
            float o = Math.Max(1.5f, size * 0.07f);
            DrawGlyphs(r, text, x + o, y - o, size, new Color4(0f, 0f, 0f, color.A * 0.6f), weight);
        }
        DrawGlyphs(r, text, x, y, size, color, weight);
    }

    private static void DrawGlyphs(Renderer2D r, string text, float x, float y, float size, Color4 color, float weight)
    {
        float s = size / GridHeight;
        float thickness = Math.Max(1.4f, size * 0.12f * weight);
        float cx = x;
        foreach (char raw in text)
        {
            char ch = char.ToUpperInvariant(raw);
            if (Glyphs.TryGetValue(ch, out float[][] strokes))
            {
                foreach (float[] stroke in strokes)
                {
                    if (stroke.Length == 4 && stroke[0] == stroke[2] && Math.Abs(stroke[1] - stroke[3]) < 0.3f)
                    {
                        // a "dot": draw as a short thick segment
                        r.ThickLine(cx + stroke[0] * s, y + stroke[1] * s, cx + stroke[2] * s, y + stroke[3] * s + 0.1f, thickness * 1.5f, color);
                        continue;
                    }
                    for (int i = 0; i + 3 < stroke.Length; i += 2)
                    {
                        r.ThickLine(cx + stroke[i] * s, y + stroke[i + 1] * s,
                                    cx + stroke[i + 2] * s, y + stroke[i + 3] * s, thickness, color);
                    }
                }
            }
            cx += Advance * s;
        }
    }
}
