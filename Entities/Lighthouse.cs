using OpenTK.Mathematics;

namespace LighthouseKeeper;

/// <summary>
/// The player's lighthouse (viewed from above). It owns the LightBeam and turns player input into
/// beam rotation:  angle += angularVelocity * dt   (DELTA TIME integration, frame-rate independent).
/// </summary>
public sealed class Lighthouse
{
    public const float MinSpeed = 0.15f;
    public const float MaxSpeed = 2.6f;
    private const float ManualSpeed = 2.1f; // rad/s while A/D is held

    public readonly Vector2 Position;
    public readonly LightBeam Beam;

    /// <summary>Automatic sweep speed in radians per second (always positive).</summary>
    public float AutoSpeed = 0.9f;

    /// <summary>-1 = clockwise, +1 = counter-clockwise.</summary>
    public int Direction = -1;

    public float AngularVelocity { get; private set; }

    public Lighthouse(Vector2 position)
    {
        Position = position;
        Beam = new LightBeam(position);
    }

    public void Reset()
    {
        AutoSpeed = 0.9f;
        Direction = -1;
        Beam.Angle = MathF.PI * 0.5f;
        Beam.Focus = 0f;
        Beam.Illumination = 0f;
    }

    public void Update(float dt, InputManager input, WeatherSystem weather)
    {
        if (input.SpeedUpHeld) AutoSpeed += 1.0f * dt;
        if (input.SpeedDownHeld) AutoSpeed -= 1.0f * dt;
        AutoSpeed = Math.Clamp(AutoSpeed, MinSpeed, MaxSpeed);
        if (input.ReversePressed) Direction = -Direction;

        float manual = 0f;
        if (input.RotateCCW) manual += ManualSpeed;
        if (input.RotateCW) manual -= ManualSpeed;

        // Manual control overrides the automatic sweep while a key is held.
        AngularVelocity = manual != 0f ? manual : Direction * AutoSpeed;
        Beam.Angle = MathUtil.WrapAngle(Beam.Angle + AngularVelocity * dt);

        Beam.RangeMultiplier = weather.BeamRangeMultiplier;
        Beam.AngleMultiplier = weather.BeamAngleMultiplier;
    }

    /// <summary>Top-down tower: striped drum (triangle fans), gallery ring, lantern and rotating lens.</summary>
    public void Draw(Renderer2D r, float time)
    {
        float x = Position.X, y = Position.Y;

        // soft shadow
        r.Ellipse(x + 8, y - 8, 36, 30, new Color4(0f, 0f, 0f, 0.45f), new Color4(0f, 0f, 0f, 0f), 28);

        // striped tower body: 12 wedges, each a triangle with a lit centre and darker rim (vertex colours)
        const int wedges = 12;
        const float radius = 31f;
        for (int i = 0; i < wedges; i++)
        {
            float a0 = MathF.Tau * i / wedges, a1 = MathF.Tau * (i + 1) / wedges;
            Color4 baseCol = (i % 2 == 0) ? Col.Red : Col.White;
            // light comes from the upper-left: wedges facing it are brighter
            float am = (a0 + a1) * 0.5f;
            float lit = 0.62f + 0.38f * MathF.Max(0f, MathF.Cos(am - 2.3f));
            r.Triangle(x, y, Col.Mul(baseCol, lit + 0.1f),
                       x + MathF.Cos(a0) * radius, y + MathF.Sin(a0) * radius, Col.Mul(baseCol, lit * 0.8f),
                       x + MathF.Cos(a1) * radius, y + MathF.Sin(a1) * radius, Col.Mul(baseCol, lit * 0.8f));
        }

        // gallery ring and railing posts (thick lines + points)
        r.Ring(x, y, 24f, 3.5f, Col.Rgb(30, 34, 46), 36);
        for (int i = 0; i < 16; i++)
        {
            float a = MathF.Tau * i / 16f;
            r.Point(x + MathF.Cos(a) * 26f, y + MathF.Sin(a) * 26f, 3f, Col.Rgb(200, 205, 215));
        }

        // lantern room: warm glowing disc
        float pulse = 1f + 0.06f * MathF.Sin(time * 3f);
        r.Circle(x, y, 15f * pulse, Col.BeamHot, Col.Gold, 24);

        // rotating lens: a small mirror-bar rotated with the beam angle (ROTATION)
        r.Push(Transform2D.Translate(x, y) * Transform2D.Rotate(Beam.Angle));
        r.Triangle(0, -6, Col.A(Col.White, 1f), 18, 0, Col.A(Col.BeamHot, 1f), 0, 6, Col.A(Col.White, 1f));
        r.Quad(-14, -3, 14, 6, Col.Rgb(60, 50, 40), Col.Rgb(90, 70, 50), Col.Rgb(90, 70, 50), Col.Rgb(60, 50, 40));
        r.Pop();

        // roof cap hint
        r.Circle(x, y, 4f, Col.Rgb(40, 40, 50), 12);
    }
}
