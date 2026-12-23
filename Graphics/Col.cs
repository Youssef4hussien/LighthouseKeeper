using OpenTK.Mathematics;

namespace LighthouseKeeper;

/// <summary>Colour helpers and the game palette.</summary>
public static class Col
{
    public static Color4 Rgb(int r, int g, int b, float a = 1f) => new Color4(r / 255f, g / 255f, b / 255f, a);

    public static Color4 Lerp(Color4 a, Color4 b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new Color4(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t);
    }

    public static Color4 A(Color4 c, float alpha) => new Color4(c.R, c.G, c.B, alpha);

    public static Color4 Mul(Color4 c, float f) => new Color4(Math.Min(c.R * f, 1f), Math.Min(c.G * f, 1f), Math.Min(c.B * f, 1f), c.A);

    // Sky / sea
    public static readonly Color4 SkyTop = Rgb(5, 9, 28);
    public static readonly Color4 SkyHorizon = Rgb(28, 40, 88);
    public static readonly Color4 SeaDeep = Rgb(4, 14, 36);
    public static readonly Color4 SeaMid = Rgb(8, 30, 66);
    public static readonly Color4 SeaLight = Rgb(22, 62, 112);
    public static readonly Color4 SeaCrest = Rgb(90, 140, 200);
    public static readonly Color4 Foam = Rgb(200, 225, 245);

    // Light
    public static readonly Color4 BeamWarm = Rgb(255, 214, 102);
    public static readonly Color4 BeamHot = Rgb(255, 250, 210);
    public static readonly Color4 Gold = Rgb(255, 205, 80);

    // Structures
    public static readonly Color4 Red = Rgb(196, 48, 48);
    public static readonly Color4 White = Rgb(238, 238, 232);
    public static readonly Color4 Stone = Rgb(92, 98, 112);
    public static readonly Color4 StoneDark = Rgb(34, 38, 52);
    public static readonly Color4 StoneLight = Rgb(138, 146, 160);
    public static readonly Color4 Sand = Rgb(150, 132, 98);
    public static readonly Color4 Grass = Rgb(46, 74, 54);
    public static readonly Color4 Wood = Rgb(110, 76, 48);

    // UI
    public static readonly Color4 UiText = Rgb(235, 238, 246);
    public static readonly Color4 UiMuted = Rgb(130, 146, 178);
    public static readonly Color4 UiPanel = Rgb(6, 12, 30, 0.82f);
    public static readonly Color4 UiGood = Rgb(110, 230, 150);
    public static readonly Color4 UiBad = Rgb(255, 96, 96);
    public static readonly Color4 UiWarn = Rgb(255, 190, 70);
}
