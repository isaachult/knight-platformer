using System.Numerics;
using Game.Domain.Content;

namespace Game.Domain.Combat.Projectiles;

/// <summary>
/// One projectile's flight on the ground plane: straight at the definition's speed, gone when its lifetime ends
/// or it has hit its last target. The node moves to <see cref="Position"/> each physics frame. Made once per
/// projectile; stepping allocates nothing.
/// </summary>
public sealed class ProjectileFlight
{
    private readonly float _speed;
    private readonly float _lifetime;
    private readonly int _maxHits;

    /// <summary>Starts a flight.</summary>
    /// <param name="projectile">What flies.</param>
    /// <param name="origin">Where it starts.</param>
    /// <param name="direction">Where it goes; normalised here. A zero or non-finite direction is refused.</param>
    /// <exception cref="ArgumentException">The direction has no length or isn't finite, or the origin isn't finite.</exception>
    public ProjectileFlight(ProjectileDefinition projectile, Vector2 origin, Vector2 direction)
    {
        ArgumentNullException.ThrowIfNull(projectile);
        var length = direction.Length();
        if (!(float.IsFinite(length) && length > 1e-6f))
        {
            throw new ArgumentException("A projectile needs a finite direction with a length.", nameof(direction));
        }

        if (!(float.IsFinite(origin.X) && float.IsFinite(origin.Y)))
        {
            throw new ArgumentException("A projectile needs a finite origin.", nameof(origin));
        }

        _speed = projectile.Speed;
        _lifetime = projectile.LifetimeSeconds;
        _maxHits = projectile.MaxHits;
        Direction = direction / length;
        Position = origin;
    }

    /// <summary>Where it is now.</summary>
    public Vector2 Position { get; private set; }

    /// <summary>Its unit direction.</summary>
    public Vector2 Direction { get; }

    /// <summary>How long it has flown.</summary>
    public float Age { get; private set; }

    /// <summary>Targets hit so far.</summary>
    public int Hits { get; private set; }

    /// <summary>Whether its flight is over (lifetime ended or last hit made); the node then frees itself.</summary>
    public bool IsDone { get; private set; }

    /// <summary>
    /// Moves it on by <paramref name="deltaSeconds"/>, but never past the end of its lifetime, so the distance flown
    /// is exactly speed times lifetime whatever the frame rate.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="deltaSeconds"/> is negative or not finite.</exception>
    public void Step(float deltaSeconds)
    {
        if (!(float.IsFinite(deltaSeconds) && deltaSeconds >= 0f))
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Must be finite and not negative.");
        }

        if (IsDone)
        {
            return;
        }

        var step = Math.Min(deltaSeconds, _lifetime - Age);
        Position += Direction * (_speed * step);
        Age += step;
        if (Age >= _lifetime)
        {
            IsDone = true;
        }
    }

    /// <summary>Counts a hit; the last allowed hit ends the flight.</summary>
    public void RecordHit()
    {
        if (IsDone)
        {
            return;
        }

        Hits++;
        if (Hits >= _maxHits)
        {
            IsDone = true;
        }
    }

    /// <summary>Ends the flight early (a wall stopped it).</summary>
    public void Stop() => IsDone = true;
}
