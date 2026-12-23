using OpenTK.Mathematics;

namespace LighthouseKeeper;

/// <summary>Creates ships over time. Spawn rate, ship mix and speed all scale with the game level.</summary>
public sealed class ShipSpawner
{
    private readonly Random _rng = new Random(2026);
    private float _timer = 1.5f;

    public void Reset() => _timer = 1.5f;

    public static float SpeedScaleForLevel(int level) => MathF.Min(1f + 0.06f * level, 1.9f);

    public Ship Update(float dt, int level, IReadOnlyList<Ship> ships, IReadOnlyList<Rock> rocks)
    {
        _timer -= dt;
        if (_timer > 0f) return null;

        int alive = 0;
        foreach (Ship s in ships) if (s.State == ShipState.Sailing) alive++;
        int maxShips = Math.Min(3 + level / 2, 7);

        float interval = MathF.Max(3.2f, 8f - 0.6f * level);
        _timer = interval * _rng.NextFloat(0.8f, 1.2f);
        if (alive >= maxShips) return null;

        // choose ship type: heavier ships appear as the level grows
        float roll = _rng.NextFloat(0f, 1f);
        ShipType type;
        if (level < 2) type = roll < 0.6f ? ShipType.Skiff : ShipType.Freighter;
        else type = roll < 0.4f ? ShipType.Skiff : roll < 0.75f ? ShipType.Freighter : ShipType.Tanker;

        // spawn point on the west, north or south edge (never on top of another ship)
        Vector2 pos = Vector2.Zero;
        for (int attempt = 0; attempt < 12; attempt++)
        {
            float edge = _rng.NextFloat(0f, 1f);
            if (edge < 0.6f) pos = new Vector2(28f, _rng.NextFloat(80f, 620f));
            else if (edge < 0.8f) pos = new Vector2(_rng.NextFloat(80f, 560f), 622f);
            else pos = new Vector2(_rng.NextFloat(80f, 560f), 28f);

            bool free = true;
            foreach (Rock rk in rocks)
                if ((rk.Position - pos).Length < rk.Radius + 60f) { free = false; break; }
            foreach (Ship s in ships)
                if (s.State == ShipState.Sailing && (s.Position - pos).Length < 90f) { free = false; break; }
            if (free) break;
        }

        // the rock this ship will drift toward if nobody guides it
        Rock target = rocks[_rng.Next(rocks.Count)];
        for (int attempt = 0; attempt < 8; attempt++)
        {
            Rock candidate = rocks[_rng.Next(rocks.Count)];
            if ((candidate.Position - pos).Length > 220f) { target = candidate; break; }
        }

        float timeScale = MathF.Max(0.7f, 1f - 0.03f * level);
        return new Ship(type, pos, target.Position, SpeedScaleForLevel(level), timeScale, _rng);
    }
}
