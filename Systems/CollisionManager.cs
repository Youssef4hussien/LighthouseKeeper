using OpenTK.Mathematics;

namespace LighthouseKeeper;

/// <summary>Axis aligned rectangle used for the harbour breakwaters.</summary>
public readonly struct Aabb
{
    public readonly float MinX, MinY, MaxX, MaxY;
    public Aabb(float minX, float minY, float maxX, float maxY) { MinX = minX; MinY = minY; MaxX = maxX; MaxY = maxY; }
}

/// <summary>A circular obstacle (rock or island) used both for collision and for ship path planning.</summary>
public readonly struct CircleObstacle
{
    public readonly Vector2 Center;
    public readonly float Radius;
    public CircleObstacle(Vector2 center, float radius) { Center = center; Radius = radius; }
}

public enum CollisionResult { None, HitObstacle, Docked }

/// <summary>Geometric tests: circle-circle, circle-rectangle and point-in-polygon.</summary>
public static class CollisionManager
{
    /// <summary>Two circles overlap when the distance of their centres is smaller than the sum of radii.</summary>
    public static bool CircleVsCircle(Vector2 a, float ra, Vector2 b, float rb)
    {
        float dx = a.X - b.X, dy = a.Y - b.Y;
        float r = ra + rb;
        return dx * dx + dy * dy < r * r; // squared distance: avoids a square root
    }

    /// <summary>Circle vs AABB: clamp the circle centre into the box and measure the distance.</summary>
    public static bool CircleVsAabb(Vector2 c, float r, Aabb box)
    {
        float nx = Math.Clamp(c.X, box.MinX, box.MaxX);
        float ny = Math.Clamp(c.Y, box.MinY, box.MaxY);
        float dx = c.X - nx, dy = c.Y - ny;
        return dx * dx + dy * dy < r * r;
    }

    /// <summary>Ray casting (even-odd) point in polygon test.</summary>
    public static bool PointInPolygon(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            bool crosses = (poly[i].Y > p.Y) != (poly[j].Y > p.Y) &&
                           p.X < (poly[j].X - poly[i].X) * (p.Y - poly[i].Y) / (poly[j].Y - poly[i].Y) + poly[i].X;
            if (crosses) inside = !inside;
        }
        return inside;
    }

    /// <summary>Tests one sailing ship against rocks, island, breakwaters and the harbour basin.</summary>
    public static CollisionResult Test(Ship ship, IReadOnlyList<CircleObstacle> obstacles, Harbor harbor)
    {
        foreach (CircleObstacle o in obstacles)
            if (CircleVsCircle(ship.Position, ship.CollisionRadius, o.Center, o.Radius))
                return CollisionResult.HitObstacle;

        foreach (Aabb arm in harbor.Breakwaters)
            if (CircleVsAabb(ship.Position, ship.CollisionRadius * 0.8f, arm))
                return CollisionResult.HitObstacle;

        if (PointInPolygon(ship.Position, harbor.DockZone))
            return CollisionResult.Docked;

        return CollisionResult.None;
    }
}
