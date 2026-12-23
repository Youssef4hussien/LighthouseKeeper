using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace LighthouseKeeper;

/// <summary>
/// Orthographic 2D camera. The game is authored in a fixed 1280x720 "virtual" world (y axis up).
/// The projection matrix maps that world to clip space; the viewport is letterboxed so the
/// aspect ratio (and therefore every circle) stays correct when the window is resized.
/// </summary>
public sealed class Camera
{
    public const int VirtualWidth = 1280;
    public const int VirtualHeight = 720;

    public Matrix4 Projection { get; } =
        Matrix4.CreateOrthographicOffCenter(0f, VirtualWidth, 0f, VirtualHeight, -1f, 1f);

    public int ViewX { get; private set; }
    public int ViewY { get; private set; }
    public int ViewWidth { get; private set; } = VirtualWidth;
    public int ViewHeight { get; private set; } = VirtualHeight;

    /// <summary>Pixels per virtual unit.</summary>
    public float Scale => ViewWidth / (float)VirtualWidth;

    public void Resize(int windowWidth, int windowHeight)
    {
        if (windowWidth <= 0 || windowHeight <= 0) return;
        float target = VirtualWidth / (float)VirtualHeight;
        float actual = windowWidth / (float)windowHeight;
        if (actual > target)
        {
            ViewHeight = windowHeight;
            ViewWidth = (int)(windowHeight * target);
        }
        else
        {
            ViewWidth = windowWidth;
            ViewHeight = (int)(windowWidth / target);
        }
        ViewX = (windowWidth - ViewWidth) / 2;
        ViewY = (windowHeight - ViewHeight) / 2;
    }

    public void ApplyViewport() => GL.Viewport(ViewX, ViewY, ViewWidth, ViewHeight);
}
