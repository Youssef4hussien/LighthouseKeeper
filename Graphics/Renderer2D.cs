using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace LighthouseKeeper;

/// <summary>
/// Batched 2D renderer built directly on OpenGL primitives.
/// Every vertex is (x, y, r, g, b, a, pointSize) and is written into one dynamic VBO.
/// Consecutive draw calls that use the same primitive type are merged into a single glDrawArrays.
///
/// PRIMITIVES USED:  Points, Lines, Triangles, TriangleFan.
/// TRANSFORMS:       a CPU matrix stack (Transform2D). Every vertex is multiplied by the current
///                   matrix before being uploaded, so Push/Pop gives hierarchical transformations.
/// VERTEX COLOURS:   each vertex carries its own colour; the GPU interpolates it (gradients).
/// </summary>
public sealed class Renderer2D : IDisposable
{
    private const int FloatsPerVertex = 7;
    private const int MaxVertices = 48000;

    private readonly Shader _shader;
    private readonly int _vao;
    private readonly int _vbo;
    private readonly float[] _buffer = new float[MaxVertices * FloatsPerVertex];
    private int _count;
    private PrimitiveType _type = PrimitiveType.Triangles;

    private readonly List<Transform2D> _stack = new List<Transform2D>();
    private Transform2D _m = Transform2D.Identity;
    private Matrix4 _projection = Matrix4.Identity;

    /// <summary>Global alpha multiplier applied to every vertex (used for fades).</summary>
    public float Alpha { get; set; } = 1f;

    /// <summary>Scales gl_PointSize so dots keep their size relative to the virtual screen.</summary>
    public float PointScale { get; set; } = 1f;

    public Renderer2D()
    {
        _shader = new Shader();
        _vao = GL.GenVertexArray();
        GL.BindVertexArray(_vao);
        _vbo = GL.GenBuffer();
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
        GL.BufferData(BufferTarget.ArrayBuffer, _buffer.Length * sizeof(float), IntPtr.Zero, BufferUsageHint.DynamicDraw);

        int stride = FloatsPerVertex * sizeof(float);
        GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, stride, 0);
        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(1, 4, VertexAttribPointerType.Float, false, stride, 2 * sizeof(float));
        GL.EnableVertexAttribArray(1);
        GL.VertexAttribPointer(2, 1, VertexAttribPointerType.Float, false, stride, 6 * sizeof(float));
        GL.EnableVertexAttribArray(2);

        GL.Enable(EnableCap.ProgramPointSize);
        GL.Enable(EnableCap.Blend);
        GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
    }

    // ------------------------------------------------------------------ frame control

    public void Begin(Matrix4 projection)
    {
        _projection = projection;
        _stack.Clear();
        _m = Transform2D.Identity;
        Alpha = 1f;
        _count = 0;
        GL.BindVertexArray(_vao);
        GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
    }

    public void End() => Flush();

    public void Flush()
    {
        if (_count == 0) return;
        _shader.Use();
        _shader.SetMatrix4("uProjection", ref _projection);
        _shader.SetInt("uPoints", _type == PrimitiveType.Points ? 1 : 0);
        GL.BindVertexArray(_vao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
        GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero, _count * FloatsPerVertex * sizeof(float), _buffer);
        GL.DrawArrays(_type, 0, _count);
        _count = 0;
    }

    /// <summary>Switch between normal alpha blending and additive blending (glow, light).</summary>
    public void SetAdditive(bool additive)
    {
        Flush();
        GL.BlendFunc(BlendingFactor.SrcAlpha, additive ? BlendingFactor.One : BlendingFactor.OneMinusSrcAlpha);
    }

    // ------------------------------------------------------------------ transform stack

    /// <summary>Multiplies the current matrix by t (t is applied first, in local space).</summary>
    public void Push(Transform2D t)
    {
        _stack.Add(_m);
        _m = _m * t;
    }

    public void Pop()
    {
        _m = _stack[_stack.Count - 1];
        _stack.RemoveAt(_stack.Count - 1);
    }

    public Transform2D Current => _m;

    // ------------------------------------------------------------------ low level

    private void Prepare(PrimitiveType t, int vertexCount)
    {
        if (t != _type || _count + vertexCount > MaxVertices)
        {
            Flush();
            _type = t;
        }
    }

    private void V(float x, float y, Color4 c, float size = 1f)
    {
        _m.Apply(x, y, out float ox, out float oy);
        int i = _count * FloatsPerVertex;
        _buffer[i] = ox;
        _buffer[i + 1] = oy;
        _buffer[i + 2] = c.R;
        _buffer[i + 3] = c.G;
        _buffer[i + 4] = c.B;
        _buffer[i + 5] = c.A * Alpha;
        _buffer[i + 6] = size * PointScale;
        _count++;
    }

    // ------------------------------------------------------------------ GL_POINTS

    public void Point(float x, float y, float size, Color4 c)
    {
        Prepare(PrimitiveType.Points, 1);
        V(x, y, c, size);
    }

    // ------------------------------------------------------------------ GL_LINES

    public void Line(float x1, float y1, float x2, float y2, Color4 c1, Color4 c2)
    {
        Prepare(PrimitiveType.Lines, 2);
        V(x1, y1, c1);
        V(x2, y2, c2);
    }

    public void Line(float x1, float y1, float x2, float y2, Color4 c) => Line(x1, y1, x2, y2, c, c);

    /// <summary>Thick line built from two triangles (core GL only guarantees 1px lines).</summary>
    public void ThickLine(float x1, float y1, float x2, float y2, float width, Color4 c)
    {
        float dx = x2 - x1, dy = y2 - y1;
        float len = MathF.Sqrt(dx * dx + dy * dy);
        if (len < 1e-4f) return;
        float h = width * 0.5f;
        float ux = dx / len, uy = dy / len;
        // extend by half width so joints between segments have no gaps (square caps)
        x1 -= ux * h; y1 -= uy * h; x2 += ux * h; y2 += uy * h;
        float nx = -uy * h, ny = ux * h;
        Prepare(PrimitiveType.Triangles, 6);
        V(x1 + nx, y1 + ny, c); V(x1 - nx, y1 - ny, c); V(x2 - nx, y2 - ny, c);
        V(x1 + nx, y1 + ny, c); V(x2 - nx, y2 - ny, c); V(x2 + nx, y2 + ny, c);
    }

    public void PolyLine(IReadOnlyList<Vector2> pts, float width, Color4 c, bool closed = false)
    {
        int n = pts.Count;
        for (int i = 0; i < n - 1; i++)
            ThickLine(pts[i].X, pts[i].Y, pts[i + 1].X, pts[i + 1].Y, width, c);
        if (closed && n > 2)
            ThickLine(pts[n - 1].X, pts[n - 1].Y, pts[0].X, pts[0].Y, width, c);
    }

    // ------------------------------------------------------------------ GL_TRIANGLES

    public void Triangle(float x1, float y1, Color4 c1, float x2, float y2, Color4 c2, float x3, float y3, Color4 c3)
    {
        Prepare(PrimitiveType.Triangles, 3);
        V(x1, y1, c1); V(x2, y2, c2); V(x3, y3, c3);
    }

    public void Triangle(float x1, float y1, float x2, float y2, float x3, float y3, Color4 c) =>
        Triangle(x1, y1, c, x2, y2, c, x3, y3, c);

    /// <summary>Axis aligned rectangle with a colour per corner (bilinear gradient).</summary>
    public void Quad(float x, float y, float w, float h, Color4 bl, Color4 br, Color4 tr, Color4 tl)
    {
        Prepare(PrimitiveType.Triangles, 6);
        V(x, y, bl); V(x + w, y, br); V(x + w, y + h, tr);
        V(x, y, bl); V(x + w, y + h, tr); V(x, y + h, tl);
    }

    public void Quad(float x, float y, float w, float h, Color4 c) => Quad(x, y, w, h, c, c, c, c);

    public void VerticalGradient(float x, float y, float w, float h, Color4 bottom, Color4 top) =>
        Quad(x, y, w, h, bottom, bottom, top, top);

    public void HorizontalGradient(float x, float y, float w, float h, Color4 left, Color4 right) =>
        Quad(x, y, w, h, left, right, right, left);

    /// <summary>Free-form quad given by four arbitrary corners (counter-clockwise).</summary>
    public void QuadPoints(Vector2 a, Color4 ca, Vector2 b, Color4 cb, Vector2 c, Color4 cc, Vector2 d, Color4 cd)
    {
        Prepare(PrimitiveType.Triangles, 6);
        V(a.X, a.Y, ca); V(b.X, b.Y, cb); V(c.X, c.Y, cc);
        V(a.X, a.Y, ca); V(c.X, c.Y, cc); V(d.X, d.Y, cd);
    }

    // ------------------------------------------------------------------ GL_TRIANGLE_FAN

    public void BeginFan(float cx, float cy, Color4 centerColor)
    {
        Flush();
        _type = PrimitiveType.TriangleFan;
        V(cx, cy, centerColor);
    }

    public void FanVertex(float x, float y, Color4 c) => V(x, y, c);

    public void EndFan() => Flush();

    /// <summary>Ellipse as a triangle fan. centre colour -> edge colour is interpolated by the GPU.</summary>
    public void Ellipse(float cx, float cy, float rx, float ry, Color4 center, Color4 edge, int segments = 32, float rotation = 0f)
    {
        float cr = MathF.Cos(rotation), sr = MathF.Sin(rotation);
        BeginFan(cx, cy, center);
        for (int i = 0; i <= segments; i++)
        {
            float a = MathF.Tau * i / segments;
            float px = MathF.Cos(a) * rx, py = MathF.Sin(a) * ry;
            FanVertex(cx + px * cr - py * sr, cy + px * sr + py * cr, edge);
        }
        EndFan();
    }

    public void Circle(float cx, float cy, float r, Color4 center, Color4 edge, int segments = 32) =>
        Ellipse(cx, cy, r, r, center, edge, segments);

    public void Circle(float cx, float cy, float r, Color4 c, int segments = 32) =>
        Ellipse(cx, cy, r, r, c, c, segments);

    /// <summary>Closed fan around a centre point (works for any star-shaped polygon, e.g. rocks).</summary>
    public void PolygonFan(Vector2 center, Color4 centerColor, IReadOnlyList<Vector2> pts, Color4 edgeColor)
    {
        if (pts.Count < 3) return;
        BeginFan(center.X, center.Y, centerColor);
        for (int i = 0; i < pts.Count; i++) FanVertex(pts[i].X, pts[i].Y, edgeColor);
        FanVertex(pts[0].X, pts[0].Y, edgeColor);
        EndFan();
    }

    // ------------------------------------------------------------------ outlines (GL_LINES / thick)

    public void EllipseOutline(float cx, float cy, float rx, float ry, Color4 c, int segments = 40)
    {
        for (int i = 0; i < segments; i++)
        {
            float a0 = MathF.Tau * i / segments, a1 = MathF.Tau * (i + 1) / segments;
            Line(cx + MathF.Cos(a0) * rx, cy + MathF.Sin(a0) * ry, cx + MathF.Cos(a1) * rx, cy + MathF.Sin(a1) * ry, c);
        }
    }

    public void Ring(float cx, float cy, float r, float width, Color4 c, int segments = 40) =>
        Arc(cx, cy, r, 0f, MathF.Tau, width, c, segments);

    public void Arc(float cx, float cy, float r, float a0, float a1, float width, Color4 c, int segments = 40)
    {
        int n = Math.Max(2, (int)(segments * Math.Abs(a1 - a0) / MathF.Tau) + 1);
        float px = cx + MathF.Cos(a0) * r, py = cy + MathF.Sin(a0) * r;
        for (int i = 1; i <= n; i++)
        {
            float a = a0 + (a1 - a0) * i / n;
            float x = cx + MathF.Cos(a) * r, y = cy + MathF.Sin(a) * r;
            ThickLine(px, py, x, y, width, c);
            px = x; py = y;
        }
    }

    // ------------------------------------------------------------------ custom polygons

    /// <summary>
    /// Fills any simple (convex or concave) polygon with a single colour using EAR CLIPPING
    /// triangulation. This is the "custom polygon" primitive of the project.
    /// </summary>
    public void FillPolygon(IReadOnlyList<Vector2> pts, Color4 color)
    {
        int n = pts.Count;
        if (n < 3) return;

        var idx = new List<int>(n);
        for (int i = 0; i < n; i++) idx.Add(i);

        float area = 0f;
        for (int i = 0; i < n; i++)
        {
            Vector2 a = pts[i], b = pts[(i + 1) % n];
            area += a.X * b.Y - b.X * a.Y;
        }
        if (area < 0f) idx.Reverse(); // make it counter-clockwise

        int guard = 0;
        while (idx.Count > 3 && guard++ < 2000)
        {
            bool clipped = false;
            for (int i = 0; i < idx.Count; i++)
            {
                int i0 = idx[(i + idx.Count - 1) % idx.Count];
                int i1 = idx[i];
                int i2 = idx[(i + 1) % idx.Count];
                Vector2 a = pts[i0], b = pts[i1], c = pts[i2];
                if (Cross(b - a, c - b) <= 0f) continue; // reflex corner, not an ear

                bool inside = false;
                for (int k = 0; k < idx.Count; k++)
                {
                    int j = idx[k];
                    if (j == i0 || j == i1 || j == i2) continue;
                    if (PointInTriangle(pts[j], a, b, c)) { inside = true; break; }
                }
                if (inside) continue;

                Triangle(a.X, a.Y, b.X, b.Y, c.X, c.Y, color);
                idx.RemoveAt(i);
                clipped = true;
                break;
            }
            if (!clipped) break;
        }

        if (idx.Count == 3)
            Triangle(pts[idx[0]].X, pts[idx[0]].Y, pts[idx[1]].X, pts[idx[1]].Y, pts[idx[2]].X, pts[idx[2]].Y, color);
    }

    private static float Cross(Vector2 u, Vector2 v) => u.X * v.Y - u.Y * v.X;

    private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Cross(b - a, p - a);
        float d2 = Cross(c - b, p - b);
        float d3 = Cross(a - c, p - c);
        bool hasNeg = d1 < 0 || d2 < 0 || d3 < 0;
        bool hasPos = d1 > 0 || d2 > 0 || d3 > 0;
        return !(hasNeg && hasPos);
    }

    public void Dispose()
    {
        GL.DeleteBuffer(_vbo);
        GL.DeleteVertexArray(_vao);
        _shader.Dispose();
    }
}
