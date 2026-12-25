using Game.Domain.Combat.Contracts;
using Game.Domain.Shared.Events;
using Game.Domain.Shared.Stats;

namespace Game.Domain.Combat;

/// <summary>
/// The domain side of one living entity in a fight, player or enemy: its stats, health, stamina and
/// combat timers. It records events (it never publishes); the <see cref="Encounter"/> drains and
/// publishes them once per tick (decision 0006). Changes go through the encounter, which owns the rules
/// that involve two combatants (teams, friendly fire).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Health is a whole number; damage rounds halves away from zero (decision 0005).</item>
/// <item>A max health drop clamps current health, a rise keeps it (no free heal). Max stamina works the same way.</item>
/// <item>Timers run on <see cref="Tick"/> only, never on wall time, so fights replay exactly.</item>
/// <item>Every number comes from <see cref="Stats"/>, so modifiers change dodges, regen and windows too.</item>
/// </list>
/// </remarks>
public sealed class Combatant : IRecordsEvents
{
    /// <summary>
    /// Stamina within this much of a cost still pays for it (1e-4), so regen summed from frame deltas
    /// that ends at 24.99999 still pays a cost of 25. For large values the tolerance grows with them
    /// (<see cref="StaminaRelativeTolerance"/>), because a float's step grows too.
    /// </summary>
    public const float StaminaEpsilon = 1e-4f;

    /// <summary>The relative part of the stamina tolerance (1e-6 of the larger of stamina and cost).</summary>
    public const float StaminaRelativeTolerance = 1e-6f;

    private static readonly StatId[] RequiredStats =
    [
        CoreStats.MaxHealth,
        CoreStats.MaxStamina,
        CoreStats.StaminaRegen,
        CoreStats.StaminaRegenDelay,
        CoreStats.DodgeCost,
        CoreStats.DodgeDuration,
        CoreStats.DodgeInvulnerability,
        CoreStats.HitInvulnerability,
        CoreStats.KnockbackResistance,
    ];

    private readonly EventRecorder _events = new();
    private double _invulnerableRemaining;
    private double _dodgeRemaining;
    private double _regenDelayRemaining;

    /// <summary>Creates a combatant at full health and stamina.</summary>
    /// <param name="id">A valid ID, unique among live combatants.</param>
    /// <param name="team">The side it fights on; not <see cref="Team.None"/>.</param>
    /// <param name="statDefinitions">
    /// Its stats. Must include every combat stat in <see cref="CoreStats"/>, and max health's minimum must be at
    /// least 1, so no max-health change can kill.
    /// </param>
    /// <param name="baseValues">Base values that differ from the definitions' defaults (an enemy's max health).</param>
    /// <param name="percentRange">Allowed percent modifier values (from <c>GameConfig</c>).</param>
    public Combatant(
        CombatantId id,
        Team team,
        IEnumerable<StatDefinition> statDefinitions,
        IReadOnlyDictionary<StatId, float>? baseValues = null,
        PercentRange? percentRange = null)
    {
        if (!id.IsValid)
        {
            throw new ArgumentException("Combatant ID must be valid (positive).", nameof(id));
        }

        if (team is not (Team.Player or Team.Enemy))
        {
            throw new ArgumentOutOfRangeException(nameof(team), team, "A combatant needs a real team.");
        }

        Id = id;
        Team = team;
        Stats = new StatSheet(statDefinitions, baseValues, percentRange, OnStatChanged);
        foreach (var stat in RequiredStats)
        {
            if (!Stats.StatIds.Contains(stat))
            {
                throw new ArgumentException($"Combatant {id} needs stat {stat}.", nameof(statDefinitions));
            }
        }

        if (Stats.Definition(CoreStats.MaxHealth).Min < 1)
        {
            throw new ArgumentException($"Combatant {id}: {CoreStats.MaxHealth} needs a minimum of at least 1.", nameof(statDefinitions));
        }

        Health = MaxHealth;
        Stamina = MaxStamina;
    }

    /// <summary>This combatant's ID.</summary>
    public CombatantId Id { get; }

    /// <summary>The side it fights on.</summary>
    public Team Team { get; }

    /// <summary>Its stats and modifiers. Add and remove grants here; the max-health and max-stamina rules apply.</summary>
    public StatSheet Stats { get; }

    /// <summary>Current health, from 0 (dead) to <see cref="MaxHealth"/>.</summary>
    public int Health { get; private set; }

    /// <summary>Max health: the stat, rounded halves away from zero.</summary>
    public int MaxHealth => QuantityRounding.RoundToInt(Stats.Value(CoreStats.MaxHealth));

    /// <summary>Current stamina, from 0 to <see cref="MaxStamina"/>.</summary>
    public float Stamina { get; private set; }

    /// <summary>Max stamina (the stat).</summary>
    public float MaxStamina => Stats.Value(CoreStats.MaxStamina);

    /// <summary>True at 0 health. A dead combatant takes no hits, can't dodge or spend stamina, and doesn't regenerate.</summary>
    public bool IsDead => Health == 0;

    /// <summary>True while hits are ignored (after taking damage, or early in a dodge).</summary>
    public bool IsInvulnerable => _invulnerableRemaining > 0;

    /// <summary>Seconds of invulnerability left; 0 when vulnerable.</summary>
    public float InvulnerableRemaining => (float)_invulnerableRemaining;

    /// <summary>True during a dodge. Presentation moves the body; the domain only tracks the window.</summary>
    public bool IsDodging => _dodgeRemaining > 0;

    /// <summary>Seconds of dodge left; 0 when not dodging.</summary>
    public float DodgeRemaining => (float)_dodgeRemaining;

    /// <summary>True if events are waiting to be dequeued.</summary>
    public bool HasEvents => _events.HasEvents;

    /// <inheritdoc />
    public IReadOnlyList<IDomainEvent> DequeueEvents() => _events.DequeueEvents();

    /// <summary>Applies a hit that passed the encounter's team checks.</summary>
    internal HitResult TakeHit(CombatantId attacker, Hit hit)
    {
        if (IsDead)
        {
            return HitResult.Ignored(HitOutcome.TargetDead);
        }

        if (IsInvulnerable)
        {
            return HitResult.Ignored(HitOutcome.Invulnerable);
        }

        // Huge damage (stacked multipliers) is capped instead of overflowing the rounding.
        var damage = hit.Damage >= int.MaxValue ? int.MaxValue : QuantityRounding.RoundToInt(hit.Damage);
        Health = damage >= Health ? 0 : Health - damage;
        var killed = Health == 0;

        var resistance = Math.Clamp(Stats.Value(CoreStats.KnockbackResistance), 0f, 1f);
        var knockback = hit.Knockback * (1f - resistance);

        _events.RecordEvent(new DamageDealt(attacker, Id, damage, Health));
        if (killed)
        {
            _invulnerableRemaining = 0;
            _dodgeRemaining = 0;
            _events.RecordEvent(Team == Team.Player ? new PlayerDied(Id, attacker) : new EnemyKilled(Id, attacker));
        }
        else if (damage > 0)
        {
            _invulnerableRemaining = Math.Max(_invulnerableRemaining, Stats.Value(CoreStats.HitInvulnerability));
        }

        return new HitResult(HitOutcome.Landed, damage, killed, knockback);
    }

    /// <summary>Restores health up to the maximum; records <see cref="Healed"/> when any was restored.</summary>
    /// <returns>Health restored; 0 when dead or already full.</returns>
    internal int Heal(float amount)
    {
        if (IsDead)
        {
            return 0;
        }

        var rounded = amount >= int.MaxValue ? int.MaxValue : QuantityRounding.RoundToInt(amount);
        var healed = Math.Min(rounded, MaxHealth - Health);
        if (healed <= 0)
        {
            return 0;
        }

        Health += healed;
        _events.RecordEvent(new Healed(Id, healed, Health));
        return healed;
    }

    /// <summary>Restores stamina up to the maximum (not while dead). It doesn't touch the regen delay.</summary>
    internal void RestoreStamina(float amount)
    {
        if (!IsDead && amount > 0)
        {
            Stamina = Math.Min(MaxStamina, Stamina + amount);
        }
    }

    /// <summary>Spends stamina if there is enough; spending any restarts the regen delay.</summary>
    internal bool TrySpendStamina(float amount)
    {
        var tolerance = Math.Max(StaminaEpsilon, Math.Max(Stamina, amount) * StaminaRelativeTolerance);
        if (IsDead || Stamina < amount - tolerance)
        {
            return false;
        }

        Stamina = Math.Max(0f, Stamina - amount);
        if (amount > 0)
        {
            _regenDelayRemaining = Stats.Value(CoreStats.StaminaRegenDelay);
        }

        return true;
    }

    /// <summary>Starts a dodge if alive, not already dodging, and able to pay its stamina cost.</summary>
    internal bool TryStartDodge()
    {
        if (IsDead || IsDodging || !TrySpendStamina(Stats.Value(CoreStats.DodgeCost)))
        {
            return false;
        }

        _dodgeRemaining = Stats.Value(CoreStats.DodgeDuration);
        _invulnerableRemaining = Math.Max(_invulnerableRemaining, Stats.Value(CoreStats.DodgeInvulnerability));
        _events.RecordEvent(new DodgeStarted(Id));
        return true;
    }

    /// <summary>Advances timed grants, combat timers and stamina regen. Allocates nothing.</summary>
    internal void Tick(float deltaSeconds)
    {
        _ = Stats.Tick(deltaSeconds);
        if (IsDead)
        {
            return;
        }

        _invulnerableRemaining = CountDown(_invulnerableRemaining, deltaSeconds);
        _dodgeRemaining = CountDown(_dodgeRemaining, deltaSeconds);

        // The part of the tick left after the regen delay ends counts as regen time.
        double regenSeconds = deltaSeconds;
        if (_regenDelayRemaining > 0)
        {
            var used = Math.Min(_regenDelayRemaining, regenSeconds);
            regenSeconds -= used;
            _regenDelayRemaining = CountDown(_regenDelayRemaining, used);
        }

        var max = MaxStamina;
        if (regenSeconds > 0 && Stamina < max)
        {
            Stamina = (float)Math.Min(max, Stamina + (Stats.Value(CoreStats.StaminaRegen) * regenSeconds));
        }
    }

    // Same expiry rule as timed grants: at most ExpiryEpsilon left counts as done.
    private static double CountDown(double remaining, double deltaSeconds)
    {
        var left = remaining - deltaSeconds;
        return left <= StatSheet.ExpiryEpsilon ? 0 : left;
    }

    private void OnStatChanged(StatValueChange change)
    {
        if (change.Stat == CoreStats.MaxHealth)
        {
            Health = Math.Min(Health, QuantityRounding.RoundToInt(change.NewValue));
        }
        else if (change.Stat == CoreStats.MaxStamina)
        {
            Stamina = Math.Min(Stamina, change.NewValue);
        }
    }
}
