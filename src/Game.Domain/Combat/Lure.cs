using System.Numerics;
using Game.Domain.Combat.Enemies;
using Game.Domain.Content;
using Game.Domain.Shared.Stats;

namespace Game.Domain.Combat;

/// <summary>
/// A combatant's lure (docs/design.md, Combat): held to shine a point on the ground up to <c>stat.lure_range</c>
/// away; enemies with the lure's tag within <c>stat.lure_chase_radius</c> of the point chase it (<see cref="TryPull"/>).
/// A battery drains while shining (<c>stat.lure_battery_seconds</c> from full). Empty, it locks until it is back to
/// <c>stat.lure_restart_fraction</c>; it refills at <c>stat.lure_refill_rate</c> (shares of a full battery per second)
/// once the button has been let go for <c>stat.lure_refill_delay</c> seconds. Holding the button through a lock
/// neither shines nor refills: the player lets go, as the design's "refills once you let go" says. All numbers are stats, read every frame,
/// so modifiers change them. Presentation calls <see cref="Step"/> every physics frame. Allocates nothing.
/// </summary>
public sealed class Lure
{
    private readonly Combatant _holder;
    private double _sinceShone = double.PositiveInfinity;

    /// <summary>A full battery for <paramref name="holder"/>; enemies tagged <paramref name="tag"/> chase the point.</summary>
    /// <param name="holder">Who shines it; must have the lure stats.</param>
    /// <param name="tag">The tag of the enemies it pulls (content data).</param>
    /// <exception cref="ArgumentException">The holder lacks a lure stat, or the tag is empty.</exception>
    public Lure(Combatant holder, string tag)
    {
        ArgumentNullException.ThrowIfNull(holder);
        ArgumentException.ThrowIfNullOrEmpty(tag);
        // Fails early (ArgumentException) instead of at the first shine.
        foreach (var stat in Stats)
        {
            _ = holder.Stats.Definition(stat);
        }

        _holder = holder;
        Tag = tag;
    }

    /// <summary>The lure's stats, all required on the holder.</summary>
    public static IReadOnlyList<StatId> Stats { get; } =
    [
        CoreStats.LureRange,
        CoreStats.LureChaseRadius,
        CoreStats.LureBatterySeconds,
        CoreStats.LureRefillDelay,
        CoreStats.LureRefillRate,
        CoreStats.LureRestartFraction,
        CoreStats.LureDistractSeconds,
    ];

    /// <summary>The tag of the enemies it pulls.</summary>
    public string Tag { get; }

    /// <summary>How far from the holder the point can be (m), now.</summary>
    public float Range => _holder.Stats.Value(CoreStats.LureRange);

    /// <summary>Battery charge from 0 (empty) to 1 (full).</summary>
    public float Charge { get; private set; } = 1f;

    /// <summary>Whether it shone in the last <see cref="Step"/>.</summary>
    public bool IsShining { get; private set; }

    /// <summary>Ran empty and isn't back to the restart share yet: holding the button does nothing.</summary>
    public bool IsLocked { get; private set; }

    /// <summary>Where the point is (valid while <see cref="IsShining"/>).</summary>
    public Vector2 Point { get; private set; }

    /// <summary>Advances the battery and moves the point.</summary>
    /// <param name="deltaSeconds">The frame time.</param>
    /// <param name="held">Whether the lure button is held.</param>
    /// <param name="origin">The holder's position.</param>
    /// <param name="aimPoint">Where it aims on the ground; pulled in to <see cref="Range"/> from <paramref name="origin"/>.</param>
    /// <returns>Whether it shines this frame.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="deltaSeconds"/> is negative or not finite.</exception>
    public bool Step(float deltaSeconds, bool held, Vector2 origin, Vector2 aimPoint)
    {
        if (!(float.IsFinite(deltaSeconds) && deltaSeconds >= 0f))
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Must be finite and not negative.");
        }

        var stats = _holder.Stats;
        IsShining = held && !IsLocked && !_holder.IsDead;
        if (IsShining)
        {
            Point = LureAim.Point(origin, aimPoint, stats.Value(CoreStats.LureRange));
            _sinceShone = 0;
            Charge = Math.Max(0f, Charge - (deltaSeconds / stats.Value(CoreStats.LureBatterySeconds)));
            IsLocked = Charge <= 0f;
            return true;
        }

        // Held while locked: no refill; the delay starts when the button is let go.
        if (held)
        {
            _sinceShone = 0;
            return false;
        }

        // The delay counts from the release; only the part of this frame past the delay refills.
        var delay = stats.Value(CoreStats.LureRefillDelay);
        var before = _sinceShone;
        _sinceShone += deltaSeconds;
        var refillSeconds = before >= delay ? deltaSeconds : Math.Max(0.0, _sinceShone - delay);
        Charge = (float)Math.Min(1.0, Charge + (refillSeconds * stats.Value(CoreStats.LureRefillRate)));
        if (IsLocked && Charge >= stats.Value(CoreStats.LureRestartFraction))
        {
            IsLocked = false;
        }

        return false;
    }

    /// <summary>
    /// The pull on an enemy at <paramref name="position"/>: while shining, if it has the lure's tag and is within the
    /// chase radius of the point.
    /// </summary>
    public bool TryPull(EnemyDefinition enemy, Vector2 position, out LurePull pull)
    {
        ArgumentNullException.ThrowIfNull(enemy);
        var stats = _holder.Stats;
        if (IsShining && enemy.HasTag(Tag) && LureAim.InChaseRadius(position, Point, stats.Value(CoreStats.LureChaseRadius)))
        {
            pull = new LurePull(Point, stats.Value(CoreStats.LureDistractSeconds));
            return true;
        }

        pull = default;
        return false;
    }
}
