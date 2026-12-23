using OpenTK.Mathematics;

namespace LighthouseKeeper;

public static class MathUtil
{
    public static float WrapAngle(float a)
    {
        while (a > MathF.PI) a -= MathF.Tau;
        while (a < -MathF.PI) a += MathF.Tau;
        return a;
    }

    /// <summary>Interpolates between two angles along the shortest arc.</summary>
    public static float LerpAngle(float a, float b, float t) => a + WrapAngle(b - a) * t;

    public static float SmoothStep(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    public static float Lerp(float a, float b, float t) => a + (b - a) * t;

    /// <summary>Frame-rate independent exponential smoothing factor: use as Lerp(current, target, Smooth(rate, dt)).</summary>
    public static float Smooth(float rate, float dt) => 1f - MathF.Exp(-rate * dt);

    public static Vector2 FromAngle(float a) => new Vector2(MathF.Cos(a), MathF.Sin(a));

    public static float NextFloat(this Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
}
