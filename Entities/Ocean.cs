using OpenTK.Mathematics;

namespace LighthouseKeeper;

/// <summary>
/// Animated sea: a vertex-colour gradient background plus rows of sine-wave strips (triangles with
/// colour gradients) and foam points. Amplitude is scaled by the weather (wave scaling).
/// Also owns the decorative bobbing buoys (translation animation).
/// </summary>
public sealed class Ocean
{
    private struct Buoy { public Vector2 Pos; public float Phase; public bool Red; }

    private readonly List<Buoy> _buoys = new List<Buoy>
    {
        new Buoy { Pos = new Vector2(985, 470), Phase = 0.0f, Red = true },
        new Buoy { Pos = new Vector2(985, 250), Phase = 1.7f, Red = false },
        new Buoy { Pos = new Vector2(420, 360), Phase = 3.1f, Red = true },
        new Buoy { Pos = new Vector2(800, 600), Phase = 0.8f, Red = false },
        new Buoy { Pos = new Vector2(190, 400), Phase = 2.2f, Red = true },
    };

    private float _time;

    public void Update(float dt) => _time += dt;

    public void Draw(Renderer2D r, float waveFactor)
    {
        const float W = Camera.VirtualWidth;
        const float H = Camera.VirtualHeight;

        // Deep water gradient (four vertex colours, interpolated by the GPU).
        r.Quad(0, 0, W, H, Col.SeaDeep, Col.Rgb(5, 18, 42), Col.Rgb(9, 32, 70), Col.Rgb(8, 28, 62));

        // Moonlight sheen
        r.Ellipse(330, 520, 520, 300, new Color4(0.30f, 0.45f, 0.75f, 0.13f), new Color4(0.30f, 0.45f, 0.75f, 0f), 36);

        const int bands = 26;
        const int segments = 40;
        float dx = (W + 60f) / segments;

        for (int b = 0; b < bands; b++)
        {
            float baseY = b * (H / bands) + 6f;
            float phase = b * 1.37f;
            float amp = (3f + 9f * waveFactor) * (1f + 0.2f * MathF.Sin(_time * 0.5f + b)); // wave SCALING
            float thickness = 9f + 11f * waveFactor;
            float speed = 0.9f + 0.12f * (b % 3);
            Color4 crest = Col.A(Col.Lerp(Col.SeaLight, Col.SeaCrest, (b % 5) / 5f), 0.10f + 0.14f * (0.4f + waveFactor));
            Color4 trough = Col.A(crest, 0f);

            float x0 = -30f;
            float y0 = baseY + WaveHeight(x0, amp, speed, phase);
            for (int s = 0; s < segments; s++)
            {
                float x1 = x0 + dx;
                float y1 = baseY + WaveHeight(x1, amp, speed, phase);
                // triangle strip segment with gradient: crest colour on the top edge, transparent below
                r.QuadPoints(new Vector2(x0, y0 - thickness), trough, new Vector2(x1, y1 - thickness), trough,
                             new Vector2(x1, y1), crest, new Vector2(x0, y0), crest);

                if (waveFactor > 0.35f && (s + b) % 3 == 0)
                {
                    float crestness = MathF.Sin(x1 * 0.018f + _time * speed + phase);
                    if (crestness > 0.9f)
                        r.Point(x1, y1 + 1f, 2.5f, new Color4(0.85f, 0.93f, 1f, 0.45f * waveFactor)); // foam: GL_POINTS
                }
                x0 = x1; y0 = y1;
            }
        }
    }

    private float WaveHeight(float x, float amp, float speed, float phase) =>
        amp * MathF.Sin(x * 0.018f + _time * speed + phase) + amp * 0.5f * MathF.Sin(x * 0.041f - _time * 0.7f + phase * 2f);

    public void DrawBuoys(Renderer2D r)
    {
        foreach (Buoy b in _buoys)
        {
            // TRANSLATION: buoys bob around their anchor.
            float bx = b.Pos.X + MathF.Sin(_time * 1.3f + b.Phase) * 2.5f;
            float by = b.Pos.Y + MathF.Cos(_time * 1.7f + b.Phase) * 3f;
            Color4 body = b.Red ? Col.Red : Col.Rgb(40, 170, 90);
            r.Ellipse(bx + 2, by - 2, 8, 7, new Color4(0, 0, 0, 0.4f), new Color4(0, 0, 0, 0f), 12);
            r.Circle(bx, by, 6f, Col.Mul(body, 1.3f), Col.Mul(body, 0.6f), 14);
            r.Circle(bx, by, 2.2f, Col.White, 8);
            float blink = 0.5f + 0.5f * MathF.Sin(_time * 3f + b.Phase * 2f);
            r.SetAdditive(true);
            r.Circle(bx, by, 16f, Col.A(body, 0.5f * blink), Col.A(body, 0f), 16);
            r.SetAdditive(false);
        }
    }
}
