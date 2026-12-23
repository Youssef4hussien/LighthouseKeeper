using OpenTK.Mathematics;

namespace LighthouseKeeper;

/// <summary>All 2D interface drawing: menu, HUD, pause overlay and game over screen (vector font + quads).</summary>
public sealed class UIManager
{
    private const float W = Camera.VirtualWidth;
    private const float H = Camera.VirtualHeight;

    private readonly VectorFont _font;

    private static readonly (string Key, string Action)[] Controls =
    {
        ("A / LEFT", "ROTATE BEAM COUNTER-CLOCKWISE (HOLD)"),
        ("D / RIGHT", "ROTATE BEAM CLOCKWISE (HOLD)"),
        ("UP / DOWN", "AUTO SWEEP SPEED + / - (HOLD)"),
        ("Q", "REVERSE SWEEP DIRECTION"),
        ("SHIFT", "FOCUS BEAM: LONGER, NARROWER (HOLD)"),
        ("SPACE", "PAUSE / RESUME"),
        ("R", "RESTART"),
        ("ESC", "BACK TO MENU / QUIT"),
    };

    public UIManager(VectorFont font) { _font = font; }

    // ================================================================== shared helpers

    private void Panel(Renderer2D r, float x, float y, float w, float h, float alpha = 0.82f)
    {
        r.Quad(x, y, w, h, new Color4(0.03f, 0.06f, 0.15f, alpha * 0.85f), new Color4(0.03f, 0.06f, 0.15f, alpha * 0.85f),
               new Color4(0.06f, 0.11f, 0.26f, alpha), new Color4(0.06f, 0.11f, 0.26f, alpha));
        Color4 edge = new Color4(0.45f, 0.6f, 0.9f, 0.55f);
        r.Line(x, y, x + w, y, edge);
        r.Line(x + w, y, x + w, y + h, edge);
        r.Line(x + w, y + h, x, y + h, edge);
        r.Line(x, y + h, x, y, edge);
    }

    private void ControlsList(Renderer2D r, float x, float topY, float width, float lineHeight, float size)
    {
        for (int i = 0; i < Controls.Length; i++)
        {
            float y = topY - i * lineHeight;
            _font.Draw(r, Controls[i].Key, x, y, size, Col.Gold);
            _font.Draw(r, Controls[i].Action, x + width * 0.27f, y, size, Col.UiText);
        }
    }

    // ================================================================== menu

    public void DrawMenu(Renderer2D r, int bestScore, float time)
    {
        _font.Draw(r, "LIGHTHOUSE KEEPER", 830, 620, 52, Col.UiText, TextAlign.Center, shadow: true);
        _font.Draw(r, "LAST SIGNAL", 830, 568, 34, Col.Gold, TextAlign.Center, shadow: true);

        float blink = 0.55f + 0.45f * MathF.Sin(time * 3f);
        _font.Draw(r, "PRESS ENTER TO START", 830, 505, 26, Col.A(Col.UiText, blink), TextAlign.Center, shadow: true);
        if (bestScore > 0)
            _font.Draw(r, $"BEST SCORE {bestScore}", 830, 468, 16, Col.UiMuted, TextAlign.Center);

        Panel(r, 560, 40, 690, 250);
        _font.Draw(r, "CONTROLS", 584, 258, 16, Col.UiMuted);
        ControlsList(r, 584, 226, 640, 24, 12.5f);
        _font.Draw(r, "ENTER  START GAME", 584, 58, 12.5f, Col.Gold);
    }

    // ================================================================== HUD

    public void DrawHud(Renderer2D r, GameManager g, float time)
    {
        // top bar: vertical gradient (vertex colours)
        r.VerticalGradient(0, H - 62, W, 62, new Color4(0.02f, 0.04f, 0.10f, 0.72f), new Color4(0.02f, 0.04f, 0.10f, 0.92f));
        r.Line(0, H - 62, W, H - 62, new Color4(0.45f, 0.6f, 0.9f, 0.4f));

        // score
        _font.Draw(r, "SCORE", 28, 697, 11, Col.UiMuted);
        _font.Draw(r, g.Score.ToString("000000"), 28, 668, 28, Col.UiText);

        // lives (lamp icons)
        _font.Draw(r, "LIVES", 262, 697, 11, Col.UiMuted);
        for (int i = 0; i < GameManager.StartingLives; i++)
        {
            float cx = 272 + i * 34, cy = 679;
            if (i < g.Lives)
            {
                r.SetAdditive(true);
                r.Circle(cx, cy, 17, new Color4(1f, 0.8f, 0.3f, 0.5f), new Color4(1f, 0.8f, 0.3f, 0f), 18);
                r.SetAdditive(false);
                r.Circle(cx, cy, 10, Col.BeamHot, Col.Gold, 18);
            }
            else
            {
                r.Ring(cx, cy, 9, 2f, new Color4(0.4f, 0.45f, 0.58f, 0.7f), 18);
            }
        }

        // level and guided ships
        _font.Draw(r, $"LEVEL {g.Level + 1}", 400, 697, 12, Col.UiMuted);
        _font.Draw(r, $"GUIDED {g.ShipsDocked}", 400, 668, 20, Col.UiGood);

        // weather indicator
        WeatherIcon(r, g.Weather.Current, 640, 682, time);
        _font.Draw(r, "WEATHER", 672, 697, 11, Col.UiMuted);
        Color4 wc = g.Weather.Current == WeatherType.Storm ? Col.UiBad : g.Weather.Current == WeatherType.Rain ? Col.UiWarn : Col.UiText;
        _font.Draw(r, g.Weather.Name, 672, 668, 22, wc);
        int vis = (int)MathF.Round(g.Weather.BeamRangeMultiplier * 100f);
        _font.Draw(r, $"VISIBILITY {vis}%", 802, 668, 12, Col.UiMuted);

        // beam speed indicator
        Lighthouse lh = g.Lighthouse;
        _font.Draw(r, "BEAM SPEED", 930, 697, 11, Col.UiMuted);
        float frac = (lh.AutoSpeed - Lighthouse.MinSpeed) / (Lighthouse.MaxSpeed - Lighthouse.MinSpeed);
        r.Quad(930, 672, 150, 10, new Color4(0.1f, 0.14f, 0.26f, 1f));
        r.HorizontalGradient(930, 672, 150 * Math.Clamp(frac, 0f, 1f), 10, Col.UiGood, Col.UiWarn);
        _font.Draw(r, $"{(int)(lh.AutoSpeed * 180f / MathF.PI)} DEG/S", 1092, 670, 14, Col.UiText);
        _font.Draw(r, lh.Direction < 0 ? "CW" : "CCW", 930, 656, 10, Col.UiMuted);
        if (lh.Beam.Focus > 0.5f) _font.Draw(r, "FOCUS", 968, 656, 10, Col.Gold);
        _font.Draw(r, $"SHIPS {g.ShipsOnScreen}", 1190, 697, 11, Col.UiMuted);
        _font.Draw(r, FormatTime(g.ElapsedTime), 1190, 668, 18, Col.UiText);

        // status line (bottom centre)
        if (g.StatusAlpha > 0.01f && g.StatusText.Length > 0)
        {
            float w = _font.Measure(g.StatusText, 20) + 40;
            r.Quad(W * 0.5f - w * 0.5f, 22, w, 38, new Color4(0.02f, 0.04f, 0.10f, 0.7f * g.StatusAlpha));
            _font.Draw(r, g.StatusText, W * 0.5f, 33, 20, Col.A(g.StatusColor, g.StatusAlpha), TextAlign.Center);
        }

        // hint
        _font.Draw(r, "SPACE PAUSE  R RESTART  ESC MENU", W - 16, 10, 10, new Color4(0.5f, 0.6f, 0.8f, 0.6f), TextAlign.Right);
    }

    private static string FormatTime(float seconds)
    {
        int s = (int)seconds;
        return $"{s / 60:00}:{s % 60:00}";
    }

    private void WeatherIcon(Renderer2D r, WeatherType type, float cx, float cy, float time)
    {
        Color4 cloud = Col.Rgb(170, 184, 214);
        switch (type)
        {
            case WeatherType.Clear:
                r.Circle(cx, cy, 15, new Color4(1f, 0.99f, 0.92f, 1f), new Color4(0.86f, 0.88f, 0.80f, 1f), 24);
                r.Circle(cx - 5, cy + 4, 3, new Color4(0.78f, 0.8f, 0.74f, 0.7f), 10);
                break;
            case WeatherType.Cloudy:
                r.Ellipse(cx - 6, cy - 2, 12, 8, Col.Mul(cloud, 1.1f), Col.Mul(cloud, 0.7f), 18);
                r.Ellipse(cx + 7, cy + 2, 10, 8, Col.Mul(cloud, 1.1f), Col.Mul(cloud, 0.7f), 18);
                break;
            case WeatherType.Rain:
                r.Ellipse(cx, cy + 5, 16, 9, Col.Mul(cloud, 0.9f), Col.Mul(cloud, 0.6f), 18);
                for (int i = 0; i < 3; i++)
                {
                    float o = (time * 24f + i * 6f) % 12f;
                    r.Line(cx - 8 + i * 8, cy - 4 - o * 0.4f, cx - 10 + i * 8, cy - 11 - o * 0.4f, new Color4(0.5f, 0.7f, 1f, 1f - o / 12f));
                }
                break;
            default:
                r.Ellipse(cx, cy + 6, 17, 9, Col.Mul(cloud, 0.55f), Col.Mul(cloud, 0.35f), 18);
                r.Triangle(cx + 2, cy + 1, cx - 6, cy - 8, cx + 1, cy - 6, Col.UiWarn);
                r.Triangle(cx + 1, cy - 6, cx + 7, cy - 6, cx - 3, cy - 16, Col.UiWarn);
                break;
        }
    }

    // ================================================================== pause

    public void DrawPause(Renderer2D r)
    {
        r.Quad(0, 0, W, H, new Color4(0.01f, 0.02f, 0.06f, 0.68f));
        _font.Draw(r, "PAUSED", W * 0.5f, 470, 64, Col.UiText, TextAlign.Center, shadow: true);
        Panel(r, 310, 150, 660, 270);
        _font.Draw(r, "CONTROLS", 334, 388, 16, Col.UiMuted);
        ControlsList(r, 334, 356, 612, 26, 13f);
        _font.Draw(r, "SPACE  RESUME", W * 0.5f, 170, 16, Col.Gold, TextAlign.Center);
    }

    // ================================================================== game over

    public void DrawGameOver(Renderer2D r, GameManager g, float time)
    {
        r.Quad(0, 0, W, H, new Color4(0.02f, 0.01f, 0.04f, 0.72f));
        _font.Draw(r, "GAME OVER", W * 0.5f, 480, 76, Col.UiBad, TextAlign.Center, shadow: true);
        _font.Draw(r, g.GameOverReason, W * 0.5f, 440, 20, Col.UiWarn, TextAlign.Center);

        Panel(r, 430, 250, 420, 160);
        _font.Draw(r, "FINAL SCORE", 460, 372, 14, Col.UiMuted);
        _font.Draw(r, g.Score.ToString("000000"), 460, 334, 34, Col.UiText);
        _font.Draw(r, $"BEST {Math.Max(g.BestScore, g.Score)}", 650, 340, 16, Col.Gold);
        _font.Draw(r, $"SHIPS GUIDED {g.ShipsDocked}", 460, 290, 16, Col.UiGood);
        _font.Draw(r, $"SHIPS LOST {g.ShipsLost}", 460, 266, 16, Col.UiBad);
        _font.Draw(r, $"TIME {FormatTime(g.ElapsedTime)}", 650, 290, 16, Col.UiText);

        float blink = 0.55f + 0.45f * MathF.Sin(time * 3f);
        _font.Draw(r, "R  PLAY AGAIN", W * 0.5f, 205, 22, Col.A(Col.UiText, blink), TextAlign.Center);
        _font.Draw(r, "ESC  MAIN MENU", W * 0.5f, 172, 16, Col.UiMuted, TextAlign.Center);
    }
}
