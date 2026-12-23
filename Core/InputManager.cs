using OpenTK.Windowing.GraphicsLibraryFramework;

namespace LighthouseKeeper;

/// <summary>Translates raw keyboard state into game-level actions (separates input from logic).</summary>
public sealed class InputManager
{
    // Held actions
    public bool RotateCCW { get; private set; }
    public bool RotateCW { get; private set; }
    public bool SpeedUpHeld { get; private set; }
    public bool SpeedDownHeld { get; private set; }
    public bool FocusHeld { get; private set; }

    // One-shot actions (true for exactly one frame)
    public bool PausePressed { get; private set; }
    public bool RestartPressed { get; private set; }
    public bool EscapePressed { get; private set; }
    public bool StartPressed { get; private set; }
    public bool ReversePressed { get; private set; }

    public void Update(KeyboardState ks)
    {
        RotateCCW = ks.IsKeyDown(Keys.A) || ks.IsKeyDown(Keys.Left);
        RotateCW = ks.IsKeyDown(Keys.D) || ks.IsKeyDown(Keys.Right);
        SpeedUpHeld = ks.IsKeyDown(Keys.Up) || ks.IsKeyDown(Keys.W);
        SpeedDownHeld = ks.IsKeyDown(Keys.Down) || ks.IsKeyDown(Keys.S);
        FocusHeld = ks.IsKeyDown(Keys.LeftShift) || ks.IsKeyDown(Keys.RightShift);

        PausePressed = ks.IsKeyPressed(Keys.Space);
        RestartPressed = ks.IsKeyPressed(Keys.R);
        EscapePressed = ks.IsKeyPressed(Keys.Escape);
        StartPressed = ks.IsKeyPressed(Keys.Enter) || ks.IsKeyPressed(Keys.KeyPadEnter) || ks.IsKeyPressed(Keys.Space);
        ReversePressed = ks.IsKeyPressed(Keys.Q);
    }
}
