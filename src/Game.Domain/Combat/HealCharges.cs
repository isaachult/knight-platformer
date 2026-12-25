using Game.Domain.Shared.Stats;

namespace Game.Domain.Combat;

/// <summary>
/// A combatant's heal charges: a limited number of uses, each taking <c>stat.heal_charge_seconds</c> and then
/// restoring <c>stat.heal_charge_amount</c> health (both stats, so upgrades and modifiers change them). Losing
/// health (damage, or a lowered maximum), dodging or dying during the use interrupts it, and the charge is kept:
/// it is spent only when the use finishes, and not at all if something else healed to full meanwhile. Presentation calls <see cref="TryStart"/> on the input and <see cref="Tick"/> every physics frame,
/// and slows the body by <c>stat.heal_move_factor</c> while <see cref="IsUsing"/>. Allocates nothing per tick.
/// </summary>
public sealed class HealCharges
{
    private readonly Combatant _holder;
    private double _remaining;
    private int _lastHealth;

    /// <summary>Gives <paramref name="holder"/> <paramref name="count"/> charges (full).</summary>
    /// <param name="holder">Who heals; must have the heal stats.</param>
    /// <param name="count">How many charges, full; 0 or more (the run's count comes from the config).</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative.</exception>
    /// <exception cref="ArgumentException">The holder lacks a heal stat.</exception>
    public HealCharges(Combatant holder, int count)
    {
        ArgumentNullException.ThrowIfNull(holder);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        // Fails early (ArgumentException) instead of at the first use.
        _ = holder.Stats.Definition(CoreStats.HealChargeAmount);
        _ = holder.Stats.Definition(CoreStats.HealChargeSeconds);

        _holder = holder;
        Max = count;
        Count = count;
    }

    /// <summary>Charges left.</summary>
    public int Count { get; private set; }

    /// <summary>Charges when full.</summary>
    public int Max { get; }

    /// <summary>Whether a charge is being used now.</summary>
    public bool IsUsing { get; private set; }

    /// <summary>How far the current use is, from 0 to 1; 0 when not using.</summary>
    public float Progress
    {
        get
        {
            if (!IsUsing)
            {
                return 0f;
            }

            var total = _holder.Stats.Value(CoreStats.HealChargeSeconds);
            return total <= 0f ? 1f : Math.Clamp(1f - (float)(_remaining / total), 0f, 1f);
        }
    }

    /// <summary>
    /// Starts using a charge, if there is one, the holder is alive, not dodging, not already using one and not at
    /// full health (a charge isn't wasted).
    /// </summary>
    /// <returns>Whether a use started.</returns>
    public bool TryStart()
    {
        if (IsUsing || Count == 0 || _holder.IsDead || _holder.IsDodging || _holder.Health >= _holder.MaxHealth)
        {
            return false;
        }

        IsUsing = true;
        _remaining = _holder.Stats.Value(CoreStats.HealChargeSeconds);
        _lastHealth = _holder.Health;
        return true;
    }

    /// <summary>Stops the current use without spending the charge (for example a stagger, later).</summary>
    public void Interrupt() => IsUsing = false;

    /// <summary>Adds charges back, up to <see cref="Max"/> (a reward, a rest room).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="charges"/> is negative.</exception>
    public void Refill(int charges)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(charges);
        Count = charges >= Max - Count ? Max : Count + charges;
    }

    /// <summary>Advances the current use; interrupts it on damage, a dodge or death, and heals when it finishes.</summary>
    /// <returns>Health restored this tick (0 unless a use finished).</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="deltaSeconds"/> is negative or not finite.</exception>
    public int Tick(float deltaSeconds)
    {
        if (!(float.IsFinite(deltaSeconds) && deltaSeconds >= 0f))
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Must be finite and not negative.");
        }

        if (!IsUsing)
        {
            return 0;
        }

        // Damage taken since the last tick (health rising, from another heal, doesn't interrupt).
        if (_holder.IsDead || _holder.IsDodging || _holder.Health < _lastHealth)
        {
            IsUsing = false;
            return 0;
        }

        _lastHealth = _holder.Health;
        _remaining -= deltaSeconds;
        if (_remaining > 0)
        {
            return 0;
        }

        IsUsing = false;
        if (_holder.Health >= _holder.MaxHealth)
        {
            // Healed to full by something else meanwhile: the charge isn't wasted.
            return 0;
        }

        Count--;
        return _holder.Heal(_holder.Stats.Value(CoreStats.HealChargeAmount));
    }
}
