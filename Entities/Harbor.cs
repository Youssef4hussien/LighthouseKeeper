using OpenTK.Mathematics;

namespace LighthouseKeeper;

/// <summary>
/// The safe harbour on the east side. A calm basin lies between two stone quays (north and south).
/// The south quay is drawn by REFLECTING the north quay about the horizontal line y = 360
/// (Transform2D.ReflectAboutHorizontalLine), so the reflection transform is easy to find in the code.
/// </summary>
public sealed class Harbor
{
    public const float AxisY = 360f;

    public readonly Vector2 Entrance = new Vector2(1010f, AxisY);
    public readonly Vector2 DockPoint = new Vector2(1180f, AxisY);

    /// <summary>Land blocks (north and south) ships can crash into.</summary>
    public readonly Aabb[] Breakwaters =
    {
        new Aabb(1040f, 446f, 1280f, 720f),
        new Aabb(1040f, 0f, 1280f, 274f),
    };

    /// <summary>Docking zone (polygon): a ship whose centre enters it has arrived safely.</summary>
    public readonly Vector2[] DockZone =
    {
        new Vector2(1100f, 300f), new Vector2(1250f, 300f), new Vector2(1250f, 420f), new Vector2(1100f, 420f)
    };

    public void Draw(Renderer2D r, VectorFont font, float time)
    {
        // calm basin water
        r.Quad(1000, 274, 280, 172, Col.Rgb(10, 34, 70), Col.Rgb(14, 46, 88), Col.Rgb(14, 46, 88), Col.Rgb(10, 34, 70));
        r.HorizontalGradient(1000, 274, 280, 172, new Color4(0.3f, 0.6f, 0.9f, 0f), new Color4(0.3f, 0.6f, 0.9f, 0.12f));

        // north land, then the SOUTH land as a REFLECTION of the same geometry
        DrawLand(r, time);
        r.Push(Transform2D.ReflectAboutHorizontalLine(AxisY));
        DrawLand(r, time);
        r.Pop();

        // east quay wall
        r.HorizontalGradient(1250, 274, 30, 172, Col.Rgb(60, 66, 80), Col.Rgb(30, 34, 46));
        for (int y = 280; y < 446; y += 14)
            r.Line(1252, y, 1280, y, Col.A(Col.StoneDark, 0.8f));

        // pulsing dock markers (lines) so the player sees the target zone
        float pulse = 0.35f + 0.25f * MathF.Sin(time * 2.5f);
        Color4 dockCol = new Color4(0.4f, 1f, 0.6f, pulse);
        for (int i = 0; i < DockZone.Length; i++)
        {
            Vector2 a = DockZone[i], b = DockZone[(i + 1) % DockZone.Length];
            r.ThickLine(a.X, a.Y, b.X, b.Y, 1.6f, dockCol);
        }
        font.Draw(r, "DOCK", 1175, 355, 16f, new Color4(0.5f, 1f, 0.7f, 0.28f + pulse * 0.3f), TextAlign.Center);

        // entrance beacons: red (north tip) and green (south tip), blinking additive glows
        float blink = 0.55f + 0.45f * MathF.Sin(time * 3.2f);
        DrawBeacon(r, new Vector2(1046f, 456f), Col.Rgb(255, 70, 60), blink);
        DrawBeacon(r, new Vector2(1046f, 264f), Col.Rgb(70, 255, 120), blink);

        font.Draw(r, "HARBOR", 1160, 600, 26f, Col.A(Col.Gold, 0.85f), TextAlign.Center, shadow: true);
    }

    private static void DrawBeacon(Renderer2D r, Vector2 p, Color4 c, float blink)
    {
        r.Circle(p.X, p.Y, 5f, Col.Mul(c, 1.1f), Col.Mul(c, 0.5f), 12);
        r.SetAdditive(true);
        r.Circle(p.X, p.Y, 26f, Col.A(c, 0.55f * blink), Col.A(c, 0f), 20);
        r.SetAdditive(false);
    }

    /// <summary>Geometry of the north landmass in world coordinates (south copy is mirrored).</summary>
    private void DrawLand(Renderer2D r, float time)
    {
        // ground
        r.Quad(1040, 446, 240, 274, Col.Rgb(26, 32, 44), Col.Rgb(30, 36, 50), Col.Rgb(18, 22, 34), Col.Rgb(16, 20, 30));

        // stone quay edge along the water (custom polygon, ear clipped)
        var quay = new List<Vector2>
        {
            new Vector2(1040, 446), new Vector2(1280, 446), new Vector2(1280, 462), new Vector2(1060, 462), new Vector2(1048, 454)
        };
        r.FillPolygon(quay, Col.Rgb(98, 104, 118));
        r.Line(1040, 446, 1280, 446, Col.Rgb(30, 34, 46));
        for (int x = 1060; x < 1280; x += 18)
            r.Line(x, 446, x, 462, Col.A(Col.StoneDark, 0.7f));

        // warehouses with roofs (gradient quads + ridge lines)
        DrawBuilding(r, 1070, 490, 96, 62, Col.Rgb(120, 70, 60));
        DrawBuilding(r, 1190, 480, 70, 90, Col.Rgb(70, 90, 120));
        DrawBuilding(r, 1075, 580, 70, 50, Col.Rgb(90, 100, 70));

        // containers
        Color4[] cc = { Col.Rgb(200, 90, 50), Col.Rgb(50, 120, 180), Col.Rgb(70, 150, 90), Col.Rgb(210, 170, 60) };
        for (int i = 0; i < 4; i++)
            r.Quad(1165 + i * 25, 590, 22, 12, Col.Mul(cc[i], 1.15f), Col.Mul(cc[i], 0.9f), Col.Mul(cc[i], 0.8f), Col.Mul(cc[i], 1.0f));
        for (int i = 0; i < 4; i++)
            r.Quad(1165 + i * 25, 604, 22, 12, Col.Mul(cc[(i + 2) % 4], 1.15f), Col.Mul(cc[(i + 2) % 4], 0.9f), Col.Mul(cc[(i + 2) % 4], 0.8f), Col.Mul(cc[(i + 2) % 4], 1.0f));

        // crane (lines)
        r.ThickLine(1245, 470, 1245, 540, 3f, Col.Rgb(210, 160, 40));
        r.ThickLine(1245, 540, 1190, 540, 2.5f, Col.Rgb(210, 160, 40));
        r.Line(1245, 540, 1215, 470, Col.Rgb(150, 120, 40));

        // street lamps: warm points with glow
        r.SetAdditive(true);
        for (int i = 0; i < 5; i++)
        {
            float lx = 1075 + i * 48;
            float flick = 0.8f + 0.2f * MathF.Sin(time * 2f + i);
            r.Circle(lx, 472, 22f, new Color4(1f, 0.8f, 0.4f, 0.28f * flick), new Color4(1f, 0.8f, 0.4f, 0f), 16);
            r.Point(lx, 472, 5f, new Color4(1f, 0.92f, 0.65f, 0.95f));
        }
        r.SetAdditive(false);

        // bollards
        for (int x = 1070; x < 1250; x += 36)
            r.Point(x, 454, 4f, Col.Rgb(25, 28, 36));
    }

    private static void DrawBuilding(Renderer2D r, float x, float y, float w, float h, Color4 c)
    {
        r.Quad(x + 5, y - 5, w, h, new Color4(0, 0, 0, 0.35f)); // shadow
        r.Quad(x, y, w, h, Col.Mul(c, 0.75f), Col.Mul(c, 0.6f), Col.Mul(c, 0.9f), Col.Mul(c, 1.15f));
        r.Line(x + w * 0.5f, y, x + w * 0.5f, y + h, Col.A(Col.StoneDark, 0.8f));
        r.Line(x, y, x + w, y, Col.A(Col.White, 0.15f));
        r.Line(x, y + h, x + w, y + h, Col.A(Col.White, 0.25f));
    }
}
