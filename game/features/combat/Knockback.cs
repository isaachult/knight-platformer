using Game.Features.Camera;
using Godot;

namespace Game.Features.Combat;

/// <summary>
/// A body's knockback: a push on the ground plane added to its own movement, fading with a half-life.
/// A hit's knockback strength is the push's starting speed in m/s, so it travels about
/// <c>strength × halfLife / ln 2</c> metres. Plain C# with Godot value types, so it is unit-tested.
/// </summary>
public sealed class Knockback
{
    // Below this the push is over; a precision floor, not a design number.
    private const float StopSpeed = 0.01f;

    /// <summary>The push's current velocity on the ground plane.</summary>
    public Vector2 Velocity { get; private set; }

    /// <summary>Adds a push of <paramref name="strength"/> m/s along <paramref name="direction"/> (normalized here; zero does nothing).</summary>
    public void Add(Vector2 direction, float strength)
    {
        if (strength > 0f && direction.LengthSquared() > 0f)
        {
            Velocity += direction.Normalized() * strength;
        }
    }

    /// <summary>Fades the push; a half-life of 0 or less ends it at once.</summary>
    public void Step(float deltaSeconds, float halfLifeSeconds)
    {
        Velocity *= 1f - CameraRigMath.SmoothingFactor(halfLifeSeconds, deltaSeconds);
        if (Velocity.LengthSquared() < StopSpeed * StopSpeed)
        {
            Velocity = Vector2.Zero;
        }
    }

    /// <summary>A wall with outward <paramref name="normal"/> (unit length) stopped the body: drops the part of the push into it.</summary>
    public void Block(Vector2 normal) => Velocity = WithoutInto(Velocity, normal);

    /// <summary>
    /// <paramref name="velocity"/> without its part going into a wall with outward <paramref name="normal"/> (unit
    /// length); velocity along or away from the wall is kept.
    /// </summary>
    public static Vector2 WithoutInto(Vector2 velocity, Vector2 normal)
    {
        var into = velocity.Dot(normal);
        return into < 0f ? velocity - (normal * into) : velocity;
    }

    /// <summary>Ends the push.</summary>
    public void Clear() => Velocity = Vector2.Zero;
}
