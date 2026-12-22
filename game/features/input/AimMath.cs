using System;
using Godot;

namespace Game.Features.Input;

/// <summary>Engine-free aim math: where a mouse ray meets the ground, and a stick's direction.</summary>
public static class AimMath
{
    // Rays closer to parallel with the ground than this are treated as parallel. A floating-point
    // limit of the division below, not a design number.
    private const float ParallelEpsilon = 1e-6f;

    /// <summary>
    /// Intersects a ray with the ground plane (y = 0). False when the ray is parallel to it, points
    /// away from it, or an input is zero or not finite. The hit's y is exactly 0. A unit direction is
    /// expected (a camera's <c>ProjectRayNormal</c> gives one); other lengths work too, as the
    /// parallel check uses the direction's angle, not its length.
    /// </summary>
    public static bool TryGroundPoint(Vector3 rayOrigin, Vector3 rayDirection, out Vector3 point)
    {
        point = default;
        if (!IsFinite(rayOrigin) || !IsFinite(rayDirection) || rayDirection == Vector3.Zero)
        {
            return false;
        }

        if (MathF.Abs(rayDirection.Y) < ParallelEpsilon * rayDirection.Length())
        {
            return false;
        }

        var t = -rayOrigin.Y / rayDirection.Y;
        if (t < 0f || !float.IsFinite(t))
        {
            return false;
        }

        var x = rayOrigin.X + (rayDirection.X * t);
        var z = rayOrigin.Z + (rayDirection.Z * t);
        if (!float.IsFinite(x) || !float.IsFinite(z))
        {
            return false;
        }

        point = new Vector3(x, 0f, z);
        return true;
    }

    /// <summary>
    /// The unit direction of a stick, or false when it is inside the deadzone (length below
    /// <paramref name="deadzone"/>) or not finite.
    /// </summary>
    public static bool TryStickDirection(Vector2 stick, float deadzone, out Vector2 direction)
    {
        direction = default;
        if (!float.IsFinite(stick.X) || !float.IsFinite(stick.Y) || !float.IsFinite(deadzone))
        {
            return false;
        }

        var length = stick.Length();
        if (length < deadzone || length <= 0f)
        {
            return false;
        }

        direction = stick / length;
        return true;
    }

    private static bool IsFinite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
}
