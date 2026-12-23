using OpenTK.Mathematics;

namespace LighthouseKeeper;

/// <summary>
/// Side-view night scene shown behind the main menu: sky gradient, stars (points), moon (fan),
/// drifting clouds, a detailed lighthouse and its REFLECTION in the water. The beam swings around the
/// lamp; its horizontal scale is cos(phase), so when cos becomes negative the beam is automatically
/// MIRRORED (reflection) to the other side - a cheap 3D-looking rotation.
/// </summary>
public sealed class MenuScene
{
    private const float W = Camera.VirtualWidth;
    private const float H = Camera.VirtualHeight;
    private const float Horizon = 250f;
    private const float TowerX = 300f;

    private readonly List<Cloud> _clouds = new List<Cloud>();
    private readonly Vector2[] _stars = new Vector2[110];
    private readonly float[] _starPhase = new float[110];
    private readonly Vector2[] _islandOutline =
    {
        new Vector2(-190, 0), new Vector2(-150, 30), new Vector2(-80, 50), new Vector2(0, 56),
        new Vector2(90, 44), new Vector2(150, 26), new Vector2(195, 0)
    };
    private float _time;

    public MenuScene()
    {
        var rng = new Random(5);
        for (int i = 0; i < _stars.Length; i++)
        {
            _stars[i] = new Vector2(rng.NextFloat(0f, W), rng.NextFloat(Horizon + 20f, H));
            _starPhase[i] = rng.NextFloat(0f, MathF.Tau);
        }
        for (int i = 0; i < 6; i++)
            _clouds.Add(new Cloud(rng, rng.NextFloat(-100f, W), rng.NextFloat(380f, 640f), rng.NextFloat(0.9f, 1.5f), rng.NextFloat(8f, 20f)));
    }

    public void Update(float dt)
    {
        _time += dt;
        foreach (Cloud c in _clouds) c.Update(dt, new Vector2(4f, 0f));
    }

    public void Draw(Renderer2D r, VectorFont font)
    {
        // sky: vertical gradient (vertex colours)
        r.VerticalGradient(0, Horizon, W, H - Horizon, Col.SkyHorizon, Col.SkyTop);

        // stars: GL_POINTS with twinkle
        for (int i = 0; i < _stars.Length; i++)
        {
            float tw = 0.45f + 0.55f * MathF.Sin(_time * 1.5f + _starPhase[i]);
            r.Point(_stars[i].X, _stars[i].Y, 1.5f + (i % 3), new Color4(0.85f, 0.9f, 1f, 0.25f + 0.65f * tw));
        }

        // moon + glow
        Vector2 moon = new Vector2(1090f, 440f);
        r.SetAdditive(true);
        r.Circle(moon.X, moon.Y, 150f, new Color4(0.5f, 0.6f, 0.9f, 0.30f), new Color4(0.5f, 0.6f, 0.9f, 0f), 40);
        r.SetAdditive(false);
        r.Circle(moon.X, moon.Y, 44f, new Color4(1f, 0.99f, 0.92f, 1f), new Color4(0.86f, 0.88f, 0.80f, 1f), 40);
        r.Circle(moon.X - 12, moon.Y + 10, 9f, new Color4(0.8f, 0.82f, 0.76f, 0.7f), 16);
        r.Circle(moon.X + 14, moon.Y - 12, 6f, new Color4(0.8f, 0.82f, 0.76f, 0.7f), 14);

        foreach (Cloud c in _clouds) c.Draw(r, 0.95f);

        // sea gradient
        r.VerticalGradient(0, 0, W, Horizon, Col.SeaDeep, Col.Rgb(14, 40, 86));

        // moon glitter on the water
        for (int i = 0; i < 12; i++)
        {
            float y = Horizon - 14f - i * 18f;
            float len = 70f - i * 4f + 12f * MathF.Sin(_time * 2f + i);
            r.ThickLine(moon.X - len * 0.5f, y, moon.X + len * 0.5f, y, 2f, new Color4(0.8f, 0.88f, 1f, 0.35f - i * 0.02f));
        }

        // REFLECTION: the island + lighthouse mirrored about the horizon line, drawn faint.
        float old = r.Alpha;
        r.Alpha = old * 0.22f;
        r.Push(Transform2D.ReflectAboutHorizontalLine(Horizon));
        DrawIslandAndTower(r);
        r.Pop();
        r.Alpha = old;

        // animated wave strips over the reflection
        for (int b = 0; b < 12; b++)
        {
            float y0 = 8f + b * 21f;
            float amp = 2.5f + b * 0.35f;
            float prevX = -20f;
            float prevY = y0 + amp * MathF.Sin(prevX * 0.03f + _time * 1.1f + b);
            for (int s = 0; s < 34; s++)
            {
                float x = prevX + (W + 40f) / 34f;
                float y = y0 + amp * MathF.Sin(x * 0.03f + _time * 1.1f + b);
                Color4 top = new Color4(0.45f, 0.62f, 0.9f, 0.10f);
                Color4 bot = new Color4(0.45f, 0.62f, 0.9f, 0f);
                r.QuadPoints(new Vector2(prevX, prevY - 7), bot, new Vector2(x, y - 7), bot, new Vector2(x, y), top, new Vector2(prevX, prevY), top);
                prevX = x; prevY = y;
            }
        }

        DrawIslandAndTower(r);
        DrawBeam(r);
        DrawVignetteBars(r);
    }

    private void DrawIslandAndTower(Renderer2D r)
    {
        r.Push(Transform2D.Translate(TowerX, Horizon));

        // island rock (custom polygon fan)
        r.PolygonFan(new Vector2(0, 18), Col.Rgb(86, 92, 106), _islandOutline, Col.Rgb(30, 34, 46));
        r.Ellipse(-60, 30, 40, 12, Col.Rgb(62, 98, 70), Col.Rgb(36, 60, 46), 20);
        r.Ellipse(70, 26, 34, 10, Col.Rgb(56, 90, 64), Col.Rgb(34, 56, 44), 20);

        r.Push(Transform2D.Translate(0, 48));
        // tower: tapered, five red/white bands; each band = two quads shaded dark->light toward the middle
        const float height = 300f;
        for (int i = 0; i < 5; i++)
        {
            float y0 = i * height / 5f, y1 = (i + 1) * height / 5f;
            float hw0 = 45f - 16f * y0 / height, hw1 = 45f - 16f * y1 / height;
            Color4 c = (i % 2 == 0) ? Col.White : Col.Red;
            Color4 dark = Col.Mul(c, 0.55f), light = Col.Mul(c, 1.0f);
            r.QuadPoints(new Vector2(-hw0, y0), dark, new Vector2(0, y0), light, new Vector2(0, y1), light, new Vector2(-hw1, y1), dark);
            r.QuadPoints(new Vector2(0, y0), light, new Vector2(hw0, y0), Col.Mul(c, 0.45f), new Vector2(hw1, y1), Col.Mul(c, 0.45f), new Vector2(0, y1), light);
        }
        // door and windows
        r.Quad(-8, 0, 16, 26, Col.Rgb(70, 44, 28), Col.Rgb(90, 58, 36), Col.Rgb(90, 58, 36), Col.Rgb(70, 44, 28));
        for (int i = 1; i < 4; i++)
            r.Quad(-5, i * 60f + 22f, 10, 16, Col.Rgb(255, 214, 120), Col.Rgb(255, 230, 160), Col.Rgb(255, 230, 160), Col.Rgb(255, 214, 120));

        // gallery with railing (thick lines)
        r.Quad(-38, 300, 76, 6, Col.Rgb(34, 38, 50));
        r.ThickLine(-36, 322, 36, 322, 2f, Col.Rgb(34, 38, 50));
        for (int x = -36; x <= 36; x += 8)
            r.Line(x, 306, x, 322, Col.Rgb(34, 38, 50));

        // lantern room (glass) + roof
        r.Quad(-20, 306, 40, 38, Col.Rgb(255, 220, 120), Col.Rgb(255, 220, 120), Col.Rgb(255, 250, 200), Col.Rgb(255, 250, 200));
        r.Line(0, 306, 0, 344, Col.Rgb(60, 50, 40));
        r.Triangle(-28, 344, Col.Red, 28, 344, Col.Mul(Col.Red, 0.6f), 0, 380, Col.Mul(Col.Red, 1.3f));
        r.Point(0, 384, 5f, Col.Rgb(240, 240, 240));
        r.Pop();
        r.Pop();
    }

    private void DrawBeam(Renderer2D r)
    {
        float phase = _time * 0.8f;
        float lampY = Horizon + 48f + 326f;
        Vector2 lamp = new Vector2(TowerX, lampY);
        float c = MathF.Cos(phase);

        r.SetAdditive(true);
        // lamp glow, brighter when the beam points at the viewer (|cos| small)
        float towardViewer = 1f - MathF.Abs(c);
        r.Circle(lamp.X, lamp.Y, 70f + 90f * towardViewer, new Color4(1f, 0.9f, 0.5f, 0.35f + 0.3f * towardViewer), new Color4(1f, 0.85f, 0.4f, 0f), 32);

        // SCALING with a signed factor: negative x scale == REFLECTION of the beam to the other side.
        r.Push(Transform2D.Translate(lamp.X, lamp.Y) * Transform2D.Scale(c, 1f));
        r.BeginFan(0, 0, new Color4(1f, 0.9f, 0.55f, 0.75f));
        r.FanVertex(1000, -120, new Color4(1f, 0.85f, 0.4f, 0f));
        r.FanVertex(1000, 0, new Color4(1f, 0.85f, 0.4f, 0.12f));
        r.FanVertex(1000, 120, new Color4(1f, 0.85f, 0.4f, 0f));
        r.EndFan();
        r.Pop();
        r.SetAdditive(false);
    }

    private static void DrawVignetteBars(Renderer2D r)
    {
        Color4 dark = new Color4(0.01f, 0.02f, 0.06f, 0.6f);
        Color4 none = new Color4(0.01f, 0.02f, 0.06f, 0f);
        r.HorizontalGradient(0, 0, 160, H, dark, none);
        r.HorizontalGradient(W - 160, 0, 160, H, none, dark);
    }
}
