using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;

namespace LighthouseKeeper;

public static class Program
{
    public static void Main()
    {
        var gameSettings = GameWindowSettings.Default;

        var nativeSettings = new NativeWindowSettings
        {
            ClientSize = new OpenTK.Mathematics.Vector2i(1280, 720),
            Title = "Lighthouse Keeper - Last Signal",
            // OpenGL 3.3 core profile: shaders + VAO/VBO only, no legacy fixed pipeline.
            APIVersion = new Version(3, 3),
            Profile = ContextProfile.Core,
            Flags = ContextFlags.ForwardCompatible,
            NumberOfSamples = 4, // MSAA for smooth edges
        };

        using var window = new LighthouseWindow(gameSettings, nativeSettings);
        window.Run();
    }
}
