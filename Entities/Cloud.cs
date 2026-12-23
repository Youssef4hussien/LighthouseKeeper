using OpenTK.Mathematics;

namespace LighthouseKeeper;

/// <summary>A drifting cloud: a cluster of ellipse fans whose colour fades to transparent at the rim.</summary>
public sealed class Cloud
{
    private struct Puff { public float X, Y, Rx, Ry; }

    public Vector2 Position;
    private readonly float _speed;
    private readonly float _scale;
    private readonly Puff[] _puffs;
    private float _phase;

    public Cloud(Random rng, float x, float y, float scale, float speed)
    {
        Position = new Vector2(x, y);
        _scale = scale;
        _speed = speed;
        _phase = rng.NextFloat(0f, MathF.Tau);
        int n = rng.Next(5, 9);
        _puffs = new Puff[n];
        for (int i = 0; i < n; i++)
        {
            float t = n > 1 ? i / (float)(n - 1) : 0.5f;
            _puffs[i] = new Puff
            {
                X = (t - 0.5f) * 230f + rng.NextFloat(-18f, 18f),
                Y = rng.NextFloat(-22f, 22f),
                Rx = rng.NextFloat(55f, 100f),
                Ry = rng.NextFloat(32f, 58f)
            };
        }
    }

    public float Extent => 220f * _scale;

    public void Update(float dt, Vector2 wind)
    {
        _phase += dt * 0.4f;
        // TRANSLATION: clouds drift with the wind.
        Position.X += (_speed + wind.X * 0.8f) * dt;
        Position.Y += wind.Y * 0.2f * dt;
        if (Position.X > Camera.VirtualWidth + Extent)
        {
            Position.X = -Extent;
        }
    }

    public void Draw(Renderer2D r, float density)
    {
        if (density <= 0.01f) return;
        float breathe = 1f + 0.03f * MathF.Sin(_phase);
        // SCALING: slow breathing of the whole cloud.
        r.Push(Transform2D.Translate(Position.X, Position.Y) * Transform2D.Scale(_scale * breathe));
        foreach (Puff p in _puffs)
        {
            r.Ellipse(p.X, p.Y, p.Rx, p.Ry, new Color4(0.04f, 0.06f, 0.12f, 0.50f * density), new Color4(0.04f, 0.06f, 0.12f, 0f), 24);
            // faint moonlit rim on the upper side
            r.Ellipse(p.X, p.Y + p.Ry * 0.25f, p.Rx * 0.7f, p.Ry * 0.45f, new Color4(0.35f, 0.42f, 0.60f, 0.10f * density), new Color4(0.35f, 0.42f, 0.60f, 0f), 20);
        }
        r.Pop();
    }
}
