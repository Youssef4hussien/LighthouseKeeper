using OpenTK.Mathematics;

namespace LighthouseKeeper;

public enum WeatherType { Clear, Cloudy, Rain, Storm }

/// <summary>
/// Dynamic weather state machine. The weather CHANGES on a timer; all derived values (cloud cover,
/// rain, wind, visibility) are blended smoothly toward the new target, so transitions are gradual.
///
/// GAMEPLAY EFFECTS (not only visuals):
///   - BeamRangeMultiplier / BeamAngleMultiplier : fog and rain shorten and narrow the light beam.
///   - GuidanceDecayMultiplier                  : in a storm ships forget their guidance faster.
///   - Wind                                     : pushes ships sideways (stronger in rain / storm).
///   - ShipVisibility                           : ships are dim and hard to see in bad weather;
///                                                lightning briefly reveals them.
/// </summary>
public sealed class WeatherSystem
{
    private struct Profile
    {
        public float Cloud, Rain, Wind, Range, Angle, Decay, Waves;
    }

    private static Profile ProfileOf(WeatherType t)
    {
        switch (t)
        {
            case WeatherType.Cloudy: return new Profile { Cloud = 0.60f, Rain = 0.00f, Wind = 6f, Range = 0.90f, Angle = 1.00f, Decay = 1.2f, Waves = 0.55f };
            case WeatherType.Rain: return new Profile { Cloud = 0.85f, Rain = 0.70f, Wind = 14f, Range = 0.75f, Angle = 0.92f, Decay = 1.7f, Waves = 0.80f };
            case WeatherType.Storm: return new Profile { Cloud = 1.00f, Rain = 1.00f, Wind = 30f, Range = 0.56f, Angle = 0.82f, Decay = 2.6f, Waves = 1.00f };
            default: return new Profile { Cloud = 0.15f, Rain = 0.00f, Wind = 2f, Range = 1.00f, Angle = 1.00f, Decay = 1.0f, Waves = 0.25f };
        }
    }

    private const int MaxDrops = 700;
    private readonly Random _rng = new Random(11);

    public WeatherType Current { get; private set; } = WeatherType.Clear;
    public bool ChangedThisFrame { get; private set; }
    public float TimeUntilChange { get; private set; } = 20f;

    // smoothed values
    public float Cloudiness { get; private set; } = 0.15f;
    public float RainIntensity { get; private set; }
    public float WindStrength { get; private set; } = 2f;
    public float BeamRangeMultiplier { get; private set; } = 1f;
    public float BeamAngleMultiplier { get; private set; } = 1f;
    public float GuidanceDecayMultiplier { get; private set; } = 1f;
    public float WaveFactor { get; private set; } = 0.25f;
    public float LightningFlash { get; private set; }

    /// <summary>0..1, how well ships can be seen without being lit.</summary>
    public float ShipVisibility => Math.Clamp(0.30f + 0.70f * BeamRangeMultiplier + LightningFlash, 0.25f, 1f);

    public Vector2 Wind => new Vector2(WindStrength * (0.75f + 0.25f * MathF.Sin(_time * 0.7f)), WindStrength * 0.35f * MathF.Sin(_time * 0.43f + 1f));

    public string Name => Current.ToString().ToUpperInvariant();

    private float _time;
    private readonly float[] _dropX = new float[MaxDrops];
    private readonly float[] _dropY = new float[MaxDrops];
    private readonly float[] _dropLen = new float[MaxDrops];
    private readonly float[] _dropSpeed = new float[MaxDrops];

    private struct Ripple { public float X, Y, Age; }
    private readonly List<Ripple> _ripples = new List<Ripple>();
    private float _rippleAccumulator;

    private float _lightningTimer = 4f;
    private float _boltTime;
    private readonly List<Vector2> _bolt = new List<Vector2>();

    public WeatherSystem()
    {
        for (int i = 0; i < MaxDrops; i++) RespawnDrop(i, true);
        Reset();
    }

    public void Reset()
    {
        Current = WeatherType.Clear;
        TimeUntilChange = 20f;
        Profile p = ProfileOf(Current);
        Cloudiness = p.Cloud; RainIntensity = p.Rain; WindStrength = p.Wind;
        BeamRangeMultiplier = p.Range; BeamAngleMultiplier = p.Angle;
        GuidanceDecayMultiplier = p.Decay; WaveFactor = p.Waves;
        LightningFlash = 0f;
        _ripples.Clear();
        _boltTime = 0f;
        ChangedThisFrame = false;
    }

    public void Update(float dt, int level)
    {
        _time += dt;
        ChangedThisFrame = false;

        TimeUntilChange -= dt;
        if (TimeUntilChange <= 0f)
        {
            PickNextWeather(level);
            TimeUntilChange = _rng.NextFloat(16f, 26f);
            ChangedThisFrame = true;
        }

        // Exponential smoothing toward the target profile (frame-rate independent).
        Profile target = ProfileOf(Current);
        float k = MathUtil.Smooth(0.55f, dt);
        Cloudiness = MathUtil.Lerp(Cloudiness, target.Cloud, k);
        RainIntensity = MathUtil.Lerp(RainIntensity, target.Rain, k);
        WindStrength = MathUtil.Lerp(WindStrength, target.Wind, k);
        BeamRangeMultiplier = MathUtil.Lerp(BeamRangeMultiplier, target.Range, k);
        BeamAngleMultiplier = MathUtil.Lerp(BeamAngleMultiplier, target.Angle, k);
        GuidanceDecayMultiplier = MathUtil.Lerp(GuidanceDecayMultiplier, target.Decay, k);
        WaveFactor = MathUtil.Lerp(WaveFactor, target.Waves, k);

        UpdateRain(dt);
        UpdateLightning(dt);
    }

    private void PickNextWeather(int level)
    {
        float[] w =
        {
            3.0f,                                   // Clear
            3.0f,                                   // Cloudy
            2.0f + 0.3f * level,                    // Rain
            0.6f + 0.5f * level                     // Storm (more likely as the game gets harder)
        };
        w[(int)Current] = 0f; // never repeat the same weather
        float sum = 0f;
        foreach (float f in w) sum += f;
        float roll = _rng.NextFloat(0f, sum);
        for (int i = 0; i < w.Length; i++)
        {
            roll -= w[i];
            if (roll <= 0f) { Current = (WeatherType)i; return; }
        }
        Current = WeatherType.Cloudy;
    }

    // ------------------------------------------------------------------ rain

    private void RespawnDrop(int i, bool anywhere)
    {
        _dropX[i] = _rng.NextFloat(-150f, Camera.VirtualWidth + 100f);
        _dropY[i] = anywhere ? _rng.NextFloat(0f, Camera.VirtualHeight) : Camera.VirtualHeight + _rng.NextFloat(0f, 80f);
        _dropLen[i] = _rng.NextFloat(10f, 22f);
        _dropSpeed[i] = _rng.NextFloat(650f, 950f);
    }

    private void UpdateRain(float dt)
    {
        int active = (int)(MaxDrops * RainIntensity);
        float slant = 0.18f + WindStrength * 0.004f;
        for (int i = 0; i < active; i++)
        {
            _dropY[i] -= _dropSpeed[i] * dt;               // fall: translation * dt
            _dropX[i] -= _dropSpeed[i] * slant * dt;
            if (_dropY[i] < -30f) RespawnDrop(i, false);
        }

        _rippleAccumulator += RainIntensity * 70f * dt;
        while (_rippleAccumulator >= 1f)
        {
            _rippleAccumulator -= 1f;
            _ripples.Add(new Ripple { X = _rng.NextFloat(0f, Camera.VirtualWidth), Y = _rng.NextFloat(0f, Camera.VirtualHeight - 60f) });
        }
        for (int i = _ripples.Count - 1; i >= 0; i--)
        {
            Ripple rp = _ripples[i];
            rp.Age += dt;
            if (rp.Age > 0.7f) { _ripples.RemoveAt(i); continue; }
            _ripples[i] = rp;
        }
    }

    // ------------------------------------------------------------------ lightning

    private void UpdateLightning(float dt)
    {
        LightningFlash = MathF.Max(0f, LightningFlash - dt * 3.2f);
        _boltTime = MathF.Max(0f, _boltTime - dt);

        if (Current == WeatherType.Storm && RainIntensity > 0.6f)
        {
            _lightningTimer -= dt;
            if (_lightningTimer <= 0f)
            {
                _lightningTimer = _rng.NextFloat(3f, 7.5f);
                LightningFlash = 1f;
                _boltTime = 0.22f;
                BuildBolt();
            }
        }
    }

    private void BuildBolt()
    {
        _bolt.Clear();
        float x = _rng.NextFloat(150f, Camera.VirtualWidth - 150f);
        float y = Camera.VirtualHeight;
        _bolt.Add(new Vector2(x, y));
        while (y > 260f)
        {
            y -= _rng.NextFloat(30f, 60f);
            x += _rng.NextFloat(-40f, 40f);
            _bolt.Add(new Vector2(x, y));
        }
    }

    public void DrawRain(Renderer2D r)
    {
        // ripples on the water: expanding circle outlines
        foreach (Ripple rp in _ripples)
        {
            float t = rp.Age / 0.7f;
            r.EllipseOutline(rp.X, rp.Y, 3f + t * 16f, 3f + t * 16f, new Color4(0.7f, 0.82f, 1f, 0.28f * (1f - t)), 14);
        }

        // rain streaks: GL_LINES with a colour gradient (bright head, transparent tail)
        int active = (int)(MaxDrops * RainIntensity);
        float slant = 0.18f + WindStrength * 0.004f;
        for (int i = 0; i < active; i++)
        {
            float x = _dropX[i], y = _dropY[i], len = _dropLen[i];
            r.Line(x, y, x + slant * len, y + len,
                   new Color4(0.75f, 0.85f, 1f, 0.34f * RainIntensity), new Color4(0.75f, 0.85f, 1f, 0f));
        }
    }

    public void DrawLightning(Renderer2D r)
    {
        if (_boltTime > 0f && _bolt.Count > 1)
        {
            r.SetAdditive(true);
            float a = Math.Clamp(_boltTime / 0.22f, 0f, 1f);
            r.PolyLine(_bolt, 7f, new Color4(0.5f, 0.6f, 1f, 0.35f * a));
            r.PolyLine(_bolt, 2.5f, new Color4(1f, 1f, 1f, 0.95f * a));
            r.SetAdditive(false);
        }
        if (LightningFlash > 0.01f)
            r.Quad(0, 0, Camera.VirtualWidth, Camera.VirtualHeight, new Color4(0.75f, 0.82f, 1f, 0.32f * LightningFlash * LightningFlash));
    }

    /// <summary>Dark navy tint that grows with bad weather (reduced visibility).</summary>
    public void DrawFog(Renderer2D r)
    {
        float a = (1f - BeamRangeMultiplier) * 0.45f + Cloudiness * 0.05f;
        if (a > 0.005f)
            r.Quad(0, 0, Camera.VirtualWidth, Camera.VirtualHeight, new Color4(0.02f, 0.04f, 0.10f, a));
    }
}
