using OpenTK.Mathematics;

namespace LighthouseKeeper;

public enum ShipState { Sailing, Docked, Wrecked, TimedOut }
public enum ShipType { Skiff, Freighter, Tanker }

/// <summary>
/// A ship. Unlit ships DRIFT toward a dangerous rock; while the beam illuminates them they accumulate
/// "guidance" and blend their heading toward a SAFE route to the harbour (potential-field steering that
/// avoids rocks). Guidance decays when the light leaves, so the player must keep re-lighting ships.
///
/// TRANSFORMS: position += velocity * dt (translation), heading rotates toward the desired angle at a
/// limited turn rate (rotation), the model is mirrored with a REFLECTION when it sails to the left,
/// and a lit ship pulses (scaling).
/// </summary>
public sealed class Ship
{
    public readonly ShipType Type;
    public Vector2 Position;
    public float Heading;

    public readonly float BaseSpeed;
    public readonly float Length;
    public readonly float Width;
    public readonly float CollisionRadius;
    public readonly int Points;
    public readonly float TimeLimit;

    public float TimeLeft;
    public float Guidance;          // 0..1
    public bool IsLit;              // set by GameManager every frame from LightBeam.Contains()
    public ShipState State = ShipState.Sailing;
    public float StateTimer;
    public Vector2 DriftTarget;

    private float _speedScale;
    private float _age;
    private readonly float _phase;
    private float _flipY = 1f;
    private float _litGlow;
    private readonly Vector2[] _hull;
    private readonly Vector2[] _deck;
    private readonly Color4 _hullCenter, _hullEdge, _deckCenter, _deckEdge;

    public const float GuidanceGain = 1.1f;     // per second while lit
    public const float BaseDecay = 0.10f;       // per second when not lit
    public const float FadeTime = 1.7f;

    public bool IsFinished => State != ShipState.Sailing && StateTimer >= FadeTime;
    public float GuidanceStrength => MathUtil.SmoothStep(Guidance);

    public Ship(ShipType type, Vector2 position, Vector2 driftTarget, float speedScale, float timeScale, Random rng)
    {
        Type = type;
        Position = position;
        DriftTarget = driftTarget;
        _speedScale = speedScale;
        _phase = rng.NextFloat(0f, MathF.Tau);

        switch (type)
        {
            case ShipType.Skiff:
                Length = 36f; Width = 17f; BaseSpeed = 82f; Points = 100; TimeLimit = 42f; CollisionRadius = 12f;
                _hullCenter = Col.Rgb(232, 240, 250); _hullEdge = Col.Rgb(120, 150, 190);
                _deckCenter = Col.Rgb(190, 150, 100); _deckEdge = Col.Rgb(130, 96, 62);
                break;
            case ShipType.Freighter:
                Length = 54f; Width = 23f; BaseSpeed = 56f; Points = 180; TimeLimit = 58f; CollisionRadius = 17f;
                _hullCenter = Col.Rgb(205, 74, 62); _hullEdge = Col.Rgb(100, 28, 28);
                _deckCenter = Col.Rgb(120, 126, 134); _deckEdge = Col.Rgb(70, 74, 84);
                break;
            default:
                Length = 72f; Width = 29f; BaseSpeed = 40f; Points = 260; TimeLimit = 78f; CollisionRadius = 23f;
                _hullCenter = Col.Rgb(78, 108, 118); _hullEdge = Col.Rgb(28, 48, 58);
                _deckCenter = Col.Rgb(96, 110, 116); _deckEdge = Col.Rgb(50, 62, 70);
                break;
        }

        TimeLimit *= timeScale;
        TimeLeft = TimeLimit;

        Vector2 to = driftTarget - position;
        Heading = MathF.Atan2(to.Y, to.X);
        _flipY = MathF.Cos(Heading) < 0f ? -1f : 1f;

        float L = Length, W = Width;
        // custom convex polygon: pointed bow along +X, chamfered stern
        _hull = new[]
        {
            new Vector2(-0.50f * L, -0.34f * W), new Vector2(-0.42f * L, -0.50f * W), new Vector2(0.18f * L, -0.50f * W),
            new Vector2(0.50f * L, 0f),
            new Vector2(0.18f * L, 0.50f * W), new Vector2(-0.42f * L, 0.50f * W), new Vector2(-0.50f * L, 0.34f * W)
        };
        _deck = new Vector2[_hull.Length];
        for (int i = 0; i < _hull.Length; i++) _deck[i] = _hull[i] * 0.74f;
    }

    // ------------------------------------------------------------------ simulation

    public void Update(float dt, IReadOnlyList<CircleObstacle> obstacles, Harbor harbor, Vector2 wind, float decayMultiplier, float difficultySpeed)
    {
        if (State != ShipState.Sailing)
        {
            StateTimer += dt;
            return;
        }

        _age += dt;
        _speedScale = difficultySpeed;
        TimeLeft -= dt;

        // Guidance accumulates while lit and fades otherwise (faster in bad weather).
        if (IsLit) Guidance = MathF.Min(1f, Guidance + GuidanceGain * dt);
        else Guidance = MathF.Max(0f, Guidance - BaseDecay * decayMultiplier * dt);
        _litGlow = MathUtil.Lerp(_litGlow, IsLit ? 1f : 0f, MathUtil.Smooth(7f, dt));

        float g = GuidanceStrength;

        // Unguided heading: wander toward the dangerous rock; guided heading: safe route.
        Vector2 toTarget = DriftTarget - Position;
        float drift = MathF.Atan2(toTarget.Y, toTarget.X) + 0.20f * MathF.Sin(_age * 0.9f + _phase);
        float safe = ComputeSafeHeading(obstacles, harbor);
        float desired = MathUtil.LerpAngle(drift, safe, g);

        // ROTATION: turn toward the desired heading with a limited turn rate (rad/s * dt).
        float maxTurn = (1.6f + 1.2f * g) * dt;
        float diff = MathUtil.WrapAngle(desired - Heading);
        Heading = MathUtil.WrapAngle(Heading + Math.Clamp(diff, -maxTurn, maxTurn));

        // Guided ships move at full speed, drifting ships crawl.
        float speed = BaseSpeed * _speedScale * MathUtil.Lerp(0.62f, 1f, g);
        Vector2 velocity = new Vector2(MathF.Cos(Heading), MathF.Sin(Heading)) * speed + wind * (1f - 0.5f * g);
        Position += velocity * dt; // TRANSLATION with delta time

        KeepOnScreen();

        // REFLECTION: facing flag animates toward -1 when the ship points to the left half-plane.
        float targetFlip = MathF.Cos(Heading) < 0f ? -1f : 1f;
        _flipY = MathUtil.Lerp(_flipY, targetFlip, MathUtil.Smooth(9f, dt));
    }

    private void KeepOnScreen()
    {
        const float margin = 14f;
        if (Position.X < margin) { Position.X = margin; Heading = MathUtil.WrapAngle(MathF.PI - Heading); }
        if (Position.Y < margin) { Position.Y = margin; Heading = MathUtil.WrapAngle(-Heading); }
        if (Position.Y > Camera.VirtualHeight - 66f) { Position.Y = Camera.VirtualHeight - 66f; Heading = MathUtil.WrapAngle(-Heading); }
        if (Position.X > Camera.VirtualWidth - margin) { Position.X = Camera.VirtualWidth - margin; Heading = MathUtil.WrapAngle(MathF.PI - Heading); }
    }

    /// <summary>
    /// Potential-field steering: attraction toward the harbour, repulsion (plus a sideways swirl so the
    /// ship slides around obstacles instead of getting stuck) from every rock and the island.
    /// </summary>
    private float ComputeSafeHeading(IReadOnlyList<CircleObstacle> obstacles, Harbor harbor)
    {
        bool inChannel = Position.X > harbor.Entrance.X - 30f && MathF.Abs(Position.Y - harbor.Entrance.Y) < 70f;
        Vector2 goal = inChannel ? harbor.DockPoint : harbor.Entrance;
        Vector2 toGoal = goal - Position;
        Vector2 goalDir = toGoal.LengthSquared > 1e-4f ? Vector2.Normalize(toGoal) : Vector2.UnitX;

        const float margin = 90f;
        Vector2 push = Vector2.Zero;
        foreach (CircleObstacle o in obstacles)
        {
            Vector2 v = Position - o.Center;
            float d = v.Length;
            if (d < 1e-3f) continue;
            float gap = d - o.Radius - CollisionRadius;
            if (gap >= margin) continue;

            float strength = 1f - MathF.Max(gap, 0f) / margin;
            Vector2 away = v / d;
            Vector2 tangent = new Vector2(-away.Y, away.X);
            if (Vector2.Dot(tangent, goalDir) < 0f) tangent = -tangent;
            push += away * (strength * 2.2f) + tangent * (strength * 1.7f);
        }

        Vector2 total = goalDir + push;
        return MathF.Atan2(total.Y, total.X);
    }

    // ------------------------------------------------------------------ events

    public void MarkDocked() { State = ShipState.Docked; StateTimer = 0f; }
    public void MarkWrecked() { State = ShipState.Wrecked; StateTimer = 0f; }
    public void MarkTimedOut() { State = ShipState.TimedOut; StateTimer = 0f; }

    // ------------------------------------------------------------------ drawing

    public void Draw(Renderer2D r, float time, float visibility)
    {
        float oldAlpha = r.Alpha;
        float fade = State == ShipState.Sailing ? 1f : MathF.Max(0f, 1f - StateTimer / FadeTime);
        float dim = MathUtil.Lerp(visibility, 1f, _litGlow);
        r.Alpha = oldAlpha * dim * fade;

        float scale = 1f + 0.06f * _litGlow * MathF.Sin(time * 10f);   // SCALING pulse when lit
        float heading = Heading;
        if (State == ShipState.Wrecked) { scale *= 1f - 0.3f * StateTimer / FadeTime; heading += StateTimer * 0.9f; }
        if (State == ShipState.TimedOut) scale *= 1f - 0.15f * StateTimer / FadeTime;

        // wake (in the ship's rotated frame, not mirrored)
        if (State == ShipState.Sailing)
        {
            float wl = Length * (0.7f + 0.5f * GuidanceStrength);
            r.Push(Transform2D.Translate(Position.X, Position.Y) * Transform2D.Rotate(heading));
            r.Triangle(-Length * 0.45f, 0f, new Color4(0.8f, 0.9f, 1f, 0.30f),
                       -Length * 0.45f - wl, -Width * 0.85f, new Color4(0.8f, 0.9f, 1f, 0f),
                       -Length * 0.45f - wl, Width * 0.85f, new Color4(0.8f, 0.9f, 1f, 0f));
            r.Pop();
        }

        // model transform: T * R * S. The Y scale is the (animated) REFLECTION across the ship's own axis,
        // so a ship sailing left is mirrored and its deck stays upright on screen.
        r.Push(Transform2D.Translate(Position.X, Position.Y) * Transform2D.Rotate(heading) * Transform2D.Scale(scale, scale * _flipY));
        DrawModel(r);
        r.Pop();

        r.Alpha = oldAlpha;

        if (State != ShipState.Sailing) return;

        // illumination effect: glow + pulsing ring
        if (_litGlow > 0.03f)
        {
            r.SetAdditive(true);
            r.Circle(Position.X, Position.Y, Length * 1.1f, new Color4(1f, 0.9f, 0.5f, 0.45f * _litGlow), new Color4(1f, 0.8f, 0.3f, 0f), 24);
            r.Ring(Position.X, Position.Y, CollisionRadius + 9f + 3f * MathF.Sin(time * 9f), 2f, new Color4(1f, 0.92f, 0.55f, 0.85f * _litGlow), 30);
            r.SetAdditive(false);
        }

        // guidance meter (arc) and time bar
        if (Guidance > 0.02f)
            r.Arc(Position.X, Position.Y, CollisionRadius + 15f, MathF.PI * 0.5f, MathF.PI * 0.5f - MathF.Tau * Guidance, 2.6f,
                  Col.Lerp(Col.UiWarn, Col.UiGood, Guidance), 36);

        float frac = Math.Clamp(TimeLeft / TimeLimit, 0f, 1f);
        float bx = Position.X - 18f, by = Position.Y + CollisionRadius + 24f;
        float barAlpha = MathF.Max(0.6f, dim);
        r.Quad(bx - 1, by - 1, 38, 6, new Color4(0, 0, 0, 0.6f * barAlpha));
        r.Quad(bx, by, 36 * frac, 4, Col.A(Col.Lerp(Col.UiBad, Col.UiGood, frac), barAlpha));
    }

    private void DrawModel(Renderer2D r)
    {
        float L = Length, W = Width;
        r.PolygonFan(Vector2.Zero, _hullCenter, _hull, _hullEdge);
        r.PolygonFan(new Vector2(-0.04f * L, 0f), _deckCenter, _deck, _deckEdge);

        switch (Type)
        {
            case ShipType.Skiff:
                r.Quad(-0.30f * L, -0.20f * W, 0.28f * L, 0.40f * W, Col.Rgb(250, 250, 250), Col.Rgb(210, 220, 235), Col.Rgb(210, 220, 235), Col.Rgb(250, 250, 250));
                r.Triangle(0.12f * L, 0f, Col.Rgb(255, 255, 245), -0.40f * L, 0.06f * W, Col.Rgb(215, 215, 225), -0.14f * L, -0.42f * W, Col.Rgb(235, 235, 240));
                r.Line(0.12f * L, 0f, 0.46f * L, 0f, Col.Rgb(60, 50, 40));
                r.Line(0.12f * L, 0f, -0.46f * L, 0f, Col.Rgb(60, 50, 40));
                break;

            case ShipType.Freighter:
                {
                    Color4[] palette = { Col.Rgb(60, 130, 190), Col.Rgb(220, 150, 50), Col.Rgb(80, 160, 100), Col.Rgb(190, 70, 70) };
                    for (int i = 0; i < 3; i++)
                    {
                        float cx = -0.14f * L + i * 0.17f * L;
                        Color4 a = palette[i % 4], b = palette[(i + 2) % 4];
                        r.Quad(cx, -0.34f * W, 0.15f * L, 0.30f * W, Col.Mul(a, 1.2f), Col.Mul(a, 0.8f), Col.Mul(a, 0.7f), Col.Mul(a, 1.0f));
                        r.Quad(cx, 0.04f * W, 0.15f * L, 0.30f * W, Col.Mul(b, 1.2f), Col.Mul(b, 0.8f), Col.Mul(b, 0.7f), Col.Mul(b, 1.0f));
                    }
                    r.Quad(-0.42f * L, -0.30f * W, 0.24f * L, 0.60f * W, Col.Rgb(250, 250, 245), Col.Rgb(200, 205, 215), Col.Rgb(200, 205, 215), Col.Rgb(250, 250, 245));
                    r.Circle(-0.30f * L, 0f, 0.12f * W, Col.Rgb(230, 80, 60), Col.Rgb(120, 30, 30), 14);
                    break;
                }

            default:
                {
                    for (int i = 0; i < 3; i++)
                        r.Circle(-0.10f * L + i * 0.20f * L, 0f, 0.23f * W, Col.Rgb(170, 180, 186), Col.Rgb(66, 78, 88), 18);
                    r.ThickLine(-0.12f * L, 0f, 0.44f * L, 0f, 1.6f, Col.Rgb(210, 150, 50));
                    r.Quad(-0.46f * L, -0.30f * W, 0.20f * L, 0.60f * W, Col.Rgb(245, 245, 240), Col.Rgb(190, 196, 206), Col.Rgb(190, 196, 206), Col.Rgb(245, 245, 240));
                    r.Circle(-0.36f * L, 0f, 0.10f * W, Col.Rgb(240, 200, 60), Col.Rgb(150, 110, 30), 12);
                    break;
                }
        }

        // navigation lights (POINTS): white masthead, red port (+y), green starboard (-y)
        r.SetAdditive(true);
        r.Point(0f, 0f, 6f, new Color4(1f, 1f, 0.9f, 0.95f));
        r.Point(0.28f * L, 0.38f * W, 5f, new Color4(1f, 0.2f, 0.15f, 0.95f));
        r.Point(0.28f * L, -0.38f * W, 5f, new Color4(0.2f, 1f, 0.35f, 0.95f));
        r.SetAdditive(false);
    }
}
