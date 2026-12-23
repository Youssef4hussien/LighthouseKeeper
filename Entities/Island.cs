using OpenTK.Mathematics;

namespace LighthouseKeeper;

/// <summary>The small rocky island the lighthouse stands on (irregular polygon drawn with fans).</summary>
public sealed class Island
{
    public readonly Vector2 Position;
    public readonly float Radius;
    private readonly Vector2[] _outer;
    private readonly Vector2[] _inner;

    /// <summary>Ships crash into the island; this is its collision circle.</summary>
    public float CollisionRadius => Radius * 0.9f;

    public Island(Vector2 position, float radius)
    {
        Position = position;
        Radius = radius;
        const int n = 30;
        _outer = new Vector2[n];
        _inner = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            float a = MathF.Tau * i / n;
            float rr = radius * (1f + 0.10f * MathF.Sin(3f * a + 0.7f) + 0.06f * MathF.Sin(5f * a + 2.1f) + 0.03f * MathF.Sin(9f * a));
            _outer[i] = new Vector2(MathF.Cos(a) * rr, MathF.Sin(a) * rr);
            _inner[i] = _outer[i] * 0.78f;
        }
    }

    public void Draw(Renderer2D r, float time)
    {
        float x = Position.X, y = Position.Y;

        // surf rings (animated scaling)
        float s = 1f + 0.05f * MathF.Sin(time * 1.2f);
        r.Ellipse(x, y, Radius * 1.5f * s, Radius * 1.5f * s, new Color4(0.6f, 0.8f, 1f, 0f), new Color4(0.6f, 0.8f, 1f, 0.13f), 40);
        r.Ellipse(x, y, Radius * 1.18f, Radius * 1.18f, new Color4(0, 0, 0, 0.35f), new Color4(0, 0, 0, 0f), 36);

        r.Push(Transform2D.Translate(x, y));
        // wet rock / sand rim
        r.PolygonFan(Vector2.Zero, Col.Rgb(70, 76, 90), _outer, Col.Rgb(150, 138, 108));
        // grassy plateau
        r.PolygonFan(new Vector2(-6, 6), Col.Rgb(62, 98, 70), _inner, Col.Rgb(40, 64, 52));
        // rock outcrops
        r.Ellipse(36, -22, 14, 9, Col.StoneLight, Col.Stone, 14, 0.5f);
        r.Ellipse(-40, -18, 11, 8, Col.StoneLight, Col.Stone, 14, -0.4f);
        r.Ellipse(20, 40, 9, 6, Col.StoneLight, Col.Stone, 12, 0.2f);
        // foam line
        for (int i = 0; i < _outer.Length; i++)
        {
            Vector2 a = _outer[i] * 1.03f, b = _outer[(i + 1) % _outer.Length] * 1.03f;
            r.Line(a.X, a.Y, b.X, b.Y, new Color4(0.85f, 0.93f, 1f, 0.35f));
        }
        r.Pop();
    }
}
