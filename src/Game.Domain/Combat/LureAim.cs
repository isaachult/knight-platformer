using System.Numerics;

namespace Game.Domain.Combat;

/// <summary>Where the lure's point lands and who is close enough to chase it. Pure maths, no allocation.</summary>
public static class LureAim
{
    /// <summary>
    /// <paramref name="aimPoint"/> (the cursor on the ground, or a point along the stick), pulled in to at most
    /// <paramref name="range"/> from <paramref name="origin"/>.
    /// </summary>
    public static Vector2 Point(Vector2 origin, Vector2 aimPoint, float range)
    {
        var offset = aimPoint - origin;
        var distance = offset.Length();
        return distance <= range ? aimPoint : origin + (offset * (range / distance));
    }

    /// <summary>Whether <paramref name="position"/> is within <paramref name="chaseRadius"/> of <paramref name="point"/>.</summary>
    public static bool InChaseRadius(Vector2 position, Vector2 point, float chaseRadius) =>
        Vector2.DistanceSquared(position, point) <= chaseRadius * chaseRadius;
}
