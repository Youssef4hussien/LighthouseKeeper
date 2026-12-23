using OpenTK.Mathematics;

namespace LighthouseKeeper;

/// <summary>
/// The rotating light cone.
///  - RENDERING: drawn as TRIANGLE FANs (apex at the lamp, rim vertices along an arc). Vertex colours
///    fade the alpha from the apex to the rim, so the cone looks like volumetric light. Additive blending
///    makes light brighten what it passes over.
///  - ROTATION: the fan is built in local space pointing along +X and rotated with a Transform2D.
///  - SCALING: range and width are scaled by weather, by the Focus key and by a gentle pulse; a hit
///    makes the beam flare (scale + colour).
///  - DETECTION: Contains() is a distance + angle test (dot product) that decides whether a ship is lit.
/// </summary>
public sealed class LightBeam
{
    public Vector2 Origin;
    public float Angle = MathF.PI * 0.5f;

    public const float BaseRange = 430f;
    public const float BaseHalfAngle = 0.24f; // radians (~13.7 degrees)

    public float RangeMultiplier = 1f;   // weather
    public float AngleMultiplier = 1f;   // weather
    public float Focus;                  // 0..1 smoothed "focus" key
    public float Illumination;           // 0..1 smoothed "a ship is being lit" flare
    private float _pulsePhase;

    public LightBeam(Vector2 origin) { Origin = origin; }

    public float Range => BaseRange * RangeMultiplier * (1f + 0.35f * Focus) * (1f + 0.04f * MathF.Sin(_pulsePhase));
    public float HalfAngle => BaseHalfAngle * AngleMultiplier * (1f - 0.5f * Focus) * (1f + 0.10f * Illumination);

    public void UpdateEffects(float dt, bool focusHeld, bool illuminatingShip)
    {
        _pulsePhase += dt * 5f;
        Focus = MathUtil.Lerp(Focus, focusHeld ? 1f : 0f, MathUtil.Smooth(8f, dt));
        Illumination = MathUtil.Lerp(Illumination, illuminatingShip ? 1f : 0f, MathUtil.Smooth(illuminatingShip ? 10f : 4f, dt));
    }

    /// <summary>
    /// Ship-in-beam detection. A ship (circle of radius r) is lit when
    ///   1) its distance to the lamp is within the beam range, and
    ///   2) the angle between the beam direction and the lamp->ship vector (from the dot product)
    ///      is smaller than the half-angle of the cone (plus the angular size of the ship).
    /// </summary>
    public bool Contains(Vector2 p, float radius)
    {
        Vector2 v = p - Origin;
        float d = v.Length;
        if (d > Range + radius) return false;
        if (d < 1e-3f) return true;

        Vector2 dir = MathUtil.FromAngle(Angle);
        float cos = Vector2.Dot(dir, v / d);          // cos(theta) = a.b / (|a||b|), |a|=|b/d|=1
        float theta = MathF.Acos(Math.Clamp(cos, -1f, 1f));
        float shipAngularRadius = MathF.Atan2(radius, d);
        return theta <= HalfAngle + shipAngularRadius;
    }

    public void Draw(Renderer2D r)
    {
        float range = Range;
        float half = HalfAngle;
        float k = Illumination;
        Color4 tint = Col.Lerp(Col.BeamWarm, Col.BeamHot, k);

        r.SetAdditive(true);
        // ROTATION: translate to the lamp, then rotate by the beam angle. Geometry below points along +X.
        r.Push(Transform2D.Translate(Origin.X, Origin.Y) * Transform2D.Rotate(Angle));

        // SCALING: Illumination flares the beam length slightly when a ship is lit.
        float flare = 1f + 0.08f * k;
        Cone(r, range * flare, half * 1.00f, tint, 0.16f + 0.10f * k);
        Cone(r, range * 0.96f * flare, half * 0.65f, tint, 0.20f + 0.10f * k);
        Cone(r, range * 0.88f * flare, half * 0.32f, tint, 0.30f + 0.14f * k);

        r.Pop();

        // Lamp glow (scaled by the pulse)
        float glow = 46f * (1f + 0.10f * MathF.Sin(_pulsePhase * 1.7f)) * (1f + 0.35f * k);
        r.Circle(Origin.X, Origin.Y, glow, Col.A(tint, 0.55f), Col.A(tint, 0f), 28);
        r.SetAdditive(false);
    }

    private static void Cone(Renderer2D r, float range, float half, Color4 color, float alpha)
    {
        const int segments = 28;
        // TRIANGLE FAN: first vertex is the apex (bright), rim vertices fade to alpha 0.
        r.BeginFan(0f, 0f, Col.A(color, alpha * 1.6f));
        for (int i = 0; i <= segments; i++)
        {
            float a = -half + 2f * half * i / segments;
            r.FanVertex(MathF.Cos(a) * range, MathF.Sin(a) * range, Col.A(color, 0f));
        }
        r.EndFan();
    }
}
