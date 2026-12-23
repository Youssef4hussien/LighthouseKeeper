using OpenTK.Mathematics;

namespace LighthouseKeeper;

/// <summary>
/// A dangerous rock: a unique irregular polygon (custom shape) drawn with a triangle fan and
/// per-facet vertex colours, surrounded by animated foam rings.
/// </summary>
public sealed class Rock
{
    public readonly Vector2 Position;
    public readonly float Radius;
    private readonly Vector2[] _outline;
    private readonly float _seed;

    /// <summary>Collision circle (slightly smaller than the drawn shape so hits feel fair).</summary>
    public float CollisionRadius => Radius * 0.92f;

    public Rock(Vector2 position, float radius, int seed)
    {
        Position = position;
        Radius = radius;
        var rng = new Random(seed);
        _seed = seed * 0.37f;

        int n = rng.Next(7, 12);
        _outline = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            float a = MathF.Tau * i / n + rng.NextFloat(-0.12f, 0.12f);
            float rr = radius * rng.NextFloat(0.72f, 1.08f);
            _outline[i] = new Vector2(MathF.Cos(a) * rr, MathF.Sin(a) * rr);
        }
    }

    public void Draw(Renderer2D r, float time)
    {
        float x = Position.X, y = Position.Y;

        // wave foam: two rings whose size is animated with a sine (SCALING)
        float s1 = 1f + 0.07f * MathF.Sin(time * 1.6f + _seed);
        float s2 = 1f + 0.10f * MathF.Sin(time * 1.1f + _seed + 1.7f);
        r.Ellipse(x, y, Radius * 1.55f * s2, Radius * 1.45f * s2, new Color4(0.6f, 0.8f, 1f, 0.0f), new Color4(0.6f, 0.8f, 1f, 0.14f), 30);
        r.EllipseOutline(x, y, Radius * 1.22f * s1, Radius * 1.18f * s1, new Color4(0.85f, 0.93f, 1f, 0.35f), 32);

        // shadow
        r.Ellipse(x + 5, y - 5, Radius * 1.05f, Radius * 0.95f, new Color4(0, 0, 0, 0.4f), new Color4(0, 0, 0, 0f), 20);

        r.Push(Transform2D.Translate(x, y));
        int n = _outline.Length;
        // facets: one triangle per edge, each lit differently (light from upper left)
        for (int i = 0; i < n; i++)
        {
            Vector2 a = _outline[i], b = _outline[(i + 1) % n];
            Vector2 mid = (a + b) * 0.5f;
            float facing = Vector2.Dot(Vector2.Normalize(mid), Vector2.Normalize(new Vector2(-0.6f, 0.8f)));
            float lit = 0.55f + 0.45f * Math.Max(0f, facing) + 0.07f * MathF.Sin(i * 2.1f + _seed);
            Color4 rim = Col.Mul(Col.Stone, 0.55f * lit + 0.25f);
            Color4 top = Col.Mul(Col.StoneLight, lit + 0.1f);
            r.Triangle(0.12f * Radius, 0.18f * Radius, top, a.X, a.Y, rim, b.X, b.Y, rim);
        }
        // wet dark base line
        for (int i = 0; i < n; i++)
        {
            Vector2 a = _outline[i], b = _outline[(i + 1) % n];
            r.Line(a.X, a.Y, b.X, b.Y, Col.StoneDark);
        }
        // highlight specks
        r.Point(-0.25f * Radius, 0.3f * Radius, 3f, new Color4(0.8f, 0.85f, 0.95f, 0.5f));
        r.Pop();
    }
}
