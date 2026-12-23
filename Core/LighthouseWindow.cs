using OpenTK.Graphics.OpenGL4;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;

namespace LighthouseKeeper;

/// <summary>
/// The OpenTK window. It only owns the OpenGL context and the main loop and forwards work to the
/// other classes (input -> GameManager.Update, GameManager.Draw -> Renderer2D).
/// DELTA TIME: OpenTK reports the seconds elapsed since the last frame in FrameEventArgs.Time. We
/// clamp it (so a long stall does not teleport ships) and pass it to every system.
/// </summary>
public sealed class LighthouseWindow : GameWindow
{
    private Renderer2D _renderer;
    private Camera _camera;
    private GameManager _game;
    private readonly InputManager _input = new InputManager();

    private double _fpsTimer;
    private int _fpsFrames;

    public LighthouseWindow(GameWindowSettings gameSettings, NativeWindowSettings nativeSettings)
        : base(gameSettings, nativeSettings)
    {
    }

    protected override void OnLoad()
    {
        base.OnLoad();
        VSync = VSyncMode.On;
        GL.ClearColor(0f, 0f, 0f, 1f);

        _renderer = new Renderer2D();
        _camera = new Camera();
        _camera.Resize(FramebufferSize.X, FramebufferSize.Y);
        _game = new GameManager(_renderer);
    }

    protected override void OnResize(ResizeEventArgs e)
    {
        base.OnResize(e);
        if (_camera != null)
            _camera.Resize(FramebufferSize.X, FramebufferSize.Y);
    }

    protected override void OnUpdateFrame(FrameEventArgs args)
    {
        base.OnUpdateFrame(args);

        float dt = Math.Min((float)args.Time, 0.05f); // clamp: frame-rate independent but stall safe
        _input.Update(KeyboardState);
        _game.Update(dt, _input);
        if (_game.QuitRequested) Close();
    }

    protected override void OnRenderFrame(FrameEventArgs args)
    {
        base.OnRenderFrame(args);

        // Clear the whole window (letterbox bars), then draw into the 16:9 viewport.
        GL.Viewport(0, 0, FramebufferSize.X, FramebufferSize.Y);
        GL.Clear(ClearBufferMask.ColorBufferBit);
        _camera.ApplyViewport();

        _renderer.PointScale = _camera.Scale;
        _renderer.Begin(_camera.Projection);
        _game.Draw();
        _renderer.End();

        SwapBuffers();

        _fpsFrames++;
        _fpsTimer += args.Time;
        if (_fpsTimer >= 1.0)
        {
            Title = $"Lighthouse Keeper - Last Signal   |   {_fpsFrames / _fpsTimer:0} FPS";
            _fpsFrames = 0;
            _fpsTimer = 0;
        }
    }

    protected override void OnUnload()
    {
        _renderer?.Dispose();
        base.OnUnload();
    }
}
