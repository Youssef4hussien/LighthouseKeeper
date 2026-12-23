using OpenTK.Mathematics;

namespace LighthouseKeeper;

/// <summary>
/// 2D affine transformation (a 3x3 homogeneous matrix whose last row is 0 0 1).
///   x' = M11*x + M12*y + Tx
///   y' = M21*x + M22*y + Ty
/// Translation, Rotation, Scaling and Reflection are all expressed with this one type.
/// Composition: (A * B) applies B first and then A, exactly like matrix multiplication A·B·v.
/// </summary>
public readonly struct Transform2D
{
    public readonly float M11, M12, M21, M22, Tx, Ty;

    public Transform2D(float m11, float m12, float m21, float m22, float tx, float ty)
    {
        M11 = m11; M12 = m12; M21 = m21; M22 = m22; Tx = tx; Ty = ty;
    }

    public static readonly Transform2D Identity = new Transform2D(1, 0, 0, 1, 0, 0);

    /// <summary>TRANSLATION matrix.</summary>
    public static Transform2D Translate(float dx, float dy) => new Transform2D(1, 0, 0, 1, dx, dy);

    /// <summary>ROTATION matrix (counter-clockwise for positive radians in a y-up world).</summary>
    public static Transform2D Rotate(float radians)
    {
        float c = MathF.Cos(radians), s = MathF.Sin(radians);
        return new Transform2D(c, -s, s, c, 0, 0);
    }

    /// <summary>SCALING matrix.</summary>
    public static Transform2D Scale(float sx, float sy) => new Transform2D(sx, 0, 0, sy, 0, 0);

    public static Transform2D Scale(float s) => Scale(s, s);

    /// <summary>REFLECTION about the Y axis (mirror left/right): scale matrix with -1 on x.</summary>
    public static Transform2D ReflectX() => Scale(-1f, 1f);

    /// <summary>REFLECTION about the X axis (mirror up/down): scale matrix with -1 on y.</summary>
    public static Transform2D ReflectY() => Scale(1f, -1f);

    /// <summary>REFLECTION about the horizontal line y = lineY (used for the water reflection).</summary>
    public static Transform2D ReflectAboutHorizontalLine(float lineY) =>
        Translate(0, lineY) * ReflectY() * Translate(0, -lineY);

    /// <summary>Translate * Rotate * Scale in the usual order (scale first, then rotate, then move).</summary>
    public static Transform2D TRS(float x, float y, float radians, float sx, float sy) =>
        Translate(x, y) * Rotate(radians) * Scale(sx, sy);

    /// <summary>Matrix product: the result applies b first, then a.</summary>
    public static Transform2D operator *(Transform2D a, Transform2D b)
    {
        return new Transform2D(
            a.M11 * b.M11 + a.M12 * b.M21,
            a.M11 * b.M12 + a.M12 * b.M22,
            a.M21 * b.M11 + a.M22 * b.M21,
            a.M21 * b.M12 + a.M22 * b.M22,
            a.M11 * b.Tx + a.M12 * b.Ty + a.Tx,
            a.M21 * b.Tx + a.M22 * b.Ty + a.Ty);
    }

    public void Apply(float x, float y, out float ox, out float oy)
    {
        ox = M11 * x + M12 * y + Tx;
        oy = M21 * x + M22 * y + Ty;
    }

    public Vector2 Apply(Vector2 p)
    {
        Apply(p.X, p.Y, out float ox, out float oy);
        return new Vector2(ox, oy);
    }
}
