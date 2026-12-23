using OpenTK.Mathematics;

namespace LighthouseKeeper;

/// <summary>
/// Small particle system: sparks / debris (GL_POINTS with per-vertex size), expanding rings (lines)
/// and floating score pop-ups. All motion uses delta time.
/// </summary>
public sealed class ParticleSystem
{
    private struct Particle
    {
        public Vector2 Pos, Vel;
        public float Life, MaxLife, Size, Drag;
        public Color4 Color;
        public bool Additive;
    }

    private struct Ring
    {
        public Vector2 Pos;
        public float Age, Life, MaxRadius, Width;
        public Color4 Color;
    }

    private struct Popup
    {
        public Vector2 Pos;
        public float Age, Life;
        public string Text;
        public Color4 Color;
    }

    private readonly List<Particle> _particles = new List<Particle>();
    private readonly List<Ring> _rings = new List<Ring>();
    private readonly List<Popup> _popups = new List<Popup>();
    private readonly Random _rng = new Random(7);

    public void Clear()
    {
        _particles.Clear();
        _rings.Clear();
        _popups.Clear();
    }

    public void Burst(Vector2 pos, int count, Color4 color, float speedMin, float speedMax, float life, float size, bool additive = true, float drag = 1.5f)
    {
        for (int i = 0; i < count; i++)
        {
            float a = _rng.NextFloat(0f, MathF.Tau);
            float s = _rng.NextFloat(speedMin, speedMax);
            _particles.Add(new Particle
            {
                Pos = pos,
                Vel = new Vector2(MathF.Cos(a), MathF.Sin(a)) * s,
                Life = life * _rng.NextFloat(0.6f, 1f),
                MaxLife = life,
                Size = size * _rng.NextFloat(0.6f, 1.2f),
                Drag = drag,
                Color = color,
                Additive = additive
            });
        }
    }

    public void Sparkle(Vector2 pos, float radius, Color4 color)
    {
        float a = _rng.NextFloat(0f, MathF.Tau);
        float d = _rng.NextFloat(0f, radius);
        _particles.Add(new Particle
        {
            Pos = pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * d,
            Vel = new Vector2(_rng.NextFloat(-12f, 12f), _rng.NextFloat(8f, 30f)),
            Life = 0.7f, MaxLife = 0.7f, Size = _rng.NextFloat(3f, 6f), Drag = 1f, Color = color, Additive = true
        });
    }

    public void AddRing(Vector2 pos, Color4 color, float maxRadius, float life, float width = 3f)
    {
        _rings.Add(new Ring { Pos = pos, Color = color, MaxRadius = maxRadius, Life = life, Width = width });
    }

    public void AddPopup(Vector2 pos, string text, Color4 color)
    {
        _popups.Add(new Popup { Pos = pos, Text = text, Color = color, Life = 1.6f });
    }

    public void Update(float dt)
    {
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];
            p.Life -= dt;
            if (p.Life <= 0f) { _particles.RemoveAt(i); continue; }
            p.Pos += p.Vel * dt;                       // TRANSLATION by velocity * dt
            p.Vel *= MathF.Exp(-p.Drag * dt);          // frame-rate independent drag
            _particles[i] = p;
        }
        for (int i = _rings.Count - 1; i >= 0; i--)
        {
            Ring g = _rings[i];
            g.Age += dt;
            if (g.Age >= g.Life) { _rings.RemoveAt(i); continue; }
            _rings[i] = g;
        }
        for (int i = _popups.Count - 1; i >= 0; i--)
        {
            Popup p = _popups[i];
            p.Age += dt;
            if (p.Age >= p.Life) { _popups.RemoveAt(i); continue; }
            p.Pos.Y += 34f * dt;
            _popups[i] = p;
        }
    }

    public void Draw(Renderer2D r, VectorFont font)
    {
        r.SetAdditive(true);
        foreach (Ring g in _rings)
        {
            float t = g.Age / g.Life;
            float radius = g.MaxRadius * (1f - (1f - t) * (1f - t)); // SCALING: ease-out growth
            r.Ring(g.Pos.X, g.Pos.Y, radius, g.Width * (1f - t) + 0.8f, Col.A(g.Color, 0.8f * (1f - t)), 36);
        }
        foreach (Particle p in _particles)
        {
            if (!p.Additive) continue;
            float t = p.Life / p.MaxLife;
            r.Point(p.Pos.X, p.Pos.Y, p.Size * (0.4f + 0.6f * t), Col.A(p.Color, Math.Clamp(t * 1.4f, 0f, 1f)));
        }
        r.SetAdditive(false);
        foreach (Particle p in _particles)
        {
            if (p.Additive) continue;
            float t = p.Life / p.MaxLife;
            r.Point(p.Pos.X, p.Pos.Y, p.Size * (0.5f + 0.5f * t), Col.A(p.Color, Math.Clamp(t * 1.6f, 0f, 1f)));
        }
        foreach (Popup p in _popups)
        {
            float t = p.Age / p.Life;
            float a = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
            font.Draw(r, p.Text, p.Pos.X, p.Pos.Y, 20f, Col.A(p.Color, a), TextAlign.Center, shadow: true);
        }
    }
}
