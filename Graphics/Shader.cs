using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace LighthouseKeeper;

/// <summary>
/// Compiles and links the GLSL program. The shader is intentionally tiny: the vertex shader
/// multiplies the position by an orthographic projection matrix and forwards the per-vertex
/// colour; the rasteriser interpolates that colour across the primitive (vertex colours / gradients).
/// </summary>
public sealed class Shader : IDisposable
{
    private const string VertexSource = @"#version 330 core
layout(location = 0) in vec2 aPos;
layout(location = 1) in vec4 aColor;
layout(location = 2) in float aSize;
uniform mat4 uProjection;
out vec4 vColor;
void main()
{
    gl_Position = uProjection * vec4(aPos, 0.0, 1.0);
    vColor = aColor;
    gl_PointSize = aSize;
}";

    private const string FragmentSource = @"#version 330 core
in vec4 vColor;
out vec4 FragColor;
uniform int uPoints;
void main()
{
    vec4 c = vColor;
    if (uPoints == 1)
    {
        // GL_POINTS are squares by default: turn them into soft round dots.
        float d = length(gl_PointCoord - vec2(0.5));
        if (d > 0.5) discard;
        c.a *= 1.0 - smoothstep(0.15, 0.5, d);
    }
    FragColor = c;
}";

    public int Handle { get; }
    private readonly Dictionary<string, int> _uniforms = new Dictionary<string, int>();

    public Shader()
    {
        int vs = Compile(ShaderType.VertexShader, VertexSource);
        int fs = Compile(ShaderType.FragmentShader, FragmentSource);

        Handle = GL.CreateProgram();
        GL.AttachShader(Handle, vs);
        GL.AttachShader(Handle, fs);
        GL.LinkProgram(Handle);
        GL.GetProgram(Handle, GetProgramParameterName.LinkStatus, out int ok);
        if (ok == 0)
            throw new InvalidOperationException("Shader link error: " + GL.GetProgramInfoLog(Handle));

        GL.DetachShader(Handle, vs);
        GL.DetachShader(Handle, fs);
        GL.DeleteShader(vs);
        GL.DeleteShader(fs);
    }

    private static int Compile(ShaderType type, string source)
    {
        int id = GL.CreateShader(type);
        GL.ShaderSource(id, source);
        GL.CompileShader(id);
        GL.GetShader(id, ShaderParameter.CompileStatus, out int ok);
        if (ok == 0)
            throw new InvalidOperationException($"{type} compile error: {GL.GetShaderInfoLog(id)}");
        return id;
    }

    public void Use() => GL.UseProgram(Handle);

    private int Loc(string name)
    {
        if (!_uniforms.TryGetValue(name, out int loc))
        {
            loc = GL.GetUniformLocation(Handle, name);
            _uniforms[name] = loc;
        }
        return loc;
    }

    public void SetMatrix4(string name, ref Matrix4 m) => GL.UniformMatrix4(Loc(name), false, ref m);

    public void SetInt(string name, int v) => GL.Uniform1(Loc(name), v);

    public void Dispose() => GL.DeleteProgram(Handle);
}
