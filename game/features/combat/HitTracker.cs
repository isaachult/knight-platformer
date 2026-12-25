using System.Collections.Generic;

namespace Game.Features.Combat;

/// <summary>
/// Which targets a hitbox overlaps and when each is due a hit. A target is due when it enters, keeps being due
/// until a hit lands (a hit on an invulnerable target doesn't count, so dodging through only delays it), and
/// after a landed hit is due again every <c>repeatSeconds</c> while it stays inside (0 = once per entry).
/// <see cref="ResetHits"/> starts a new swing: everyone inside is due again, without anyone leaving.
/// Allocation-free after warm-up; plain C# so it is unit-tested.
/// </summary>
/// <typeparam name="TTarget">The target (the hurtbox node in the game).</typeparam>
public sealed class HitTracker<TTarget>
    where TTarget : notnull
{
    // Summed float frame times fall a hair short of whole seconds (60 × 1/60f < 1); without this, a 1 s repeat
    // would take 61 frames. A float-precision limit, not a design number.
    private const float TimeEpsilon = 1e-4f;

    private readonly List<Entry> _entries = [];
    private readonly EqualityComparer<TTarget> _comparer = EqualityComparer<TTarget>.Default;

    /// <summary>How many targets are inside.</summary>
    public int Count => _entries.Count;

    /// <summary>The target at <paramref name="index"/>.</summary>
    public TTarget this[int index] => _entries[index].Target;

    /// <summary>A target came in. Entering twice is the same as once.</summary>
    public void Enter(TTarget target)
    {
        if (IndexOf(target) < 0)
        {
            _entries.Add(new Entry(target, false, 0f));
        }
    }

    /// <summary>A target left; it is due again when it comes back.</summary>
    public void Exit(TTarget target)
    {
        var index = IndexOf(target);
        if (index >= 0)
        {
            _entries.RemoveAt(index);
        }
    }

    /// <summary>Makes every target inside due again (a new swing), keeping who is inside.</summary>
    public void ResetHits()
    {
        for (var i = 0; i < _entries.Count; i++)
        {
            _entries[i] = _entries[i] with { Landed = false, SinceLanded = 0f };
        }
    }

    /// <summary>Advances the repeat timers.</summary>
    public void Advance(float deltaSeconds)
    {
        for (var i = 0; i < _entries.Count; i++)
        {
            var entry = _entries[i];
            if (entry.Landed)
            {
                _entries[i] = entry with { SinceLanded = entry.SinceLanded + deltaSeconds };
            }
        }
    }

    /// <summary>Whether the target at <paramref name="index"/> should be hit now.</summary>
    public bool IsDue(int index, float repeatSeconds)
    {
        var entry = _entries[index];
        return !entry.Landed || (repeatSeconds > 0f && entry.SinceLanded >= repeatSeconds - TimeEpsilon);
    }

    /// <summary>Records a hit attempt on the target at <paramref name="index"/>; only a landed hit starts its repeat timer.</summary>
    public void Record(int index, bool landed)
    {
        if (landed)
        {
            _entries[index] = _entries[index] with { Landed = true, SinceLanded = 0f };
        }
    }

    private int IndexOf(TTarget target)
    {
        for (var i = 0; i < _entries.Count; i++)
        {
            if (_comparer.Equals(_entries[i].Target, target))
            {
                return i;
            }
        }

        return -1;
    }

    private readonly record struct Entry(TTarget Target, bool Landed, float SinceLanded);
}
