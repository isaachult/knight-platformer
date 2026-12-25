using System.Diagnostics.CodeAnalysis;
using Game.Domain.Combat.Contracts;
using Game.Domain.Combat.Effects;
using Game.Domain.Shared.Config;
using Game.Domain.Shared.Events;
using Game.Domain.Shared.Stats;

namespace Game.Domain.Combat;

/// <summary>
/// One room's fight: every combatant in it, hit resolution and the per-frame tick
/// (architecture.md, "One physics frame"). Presentation detects overlaps and calls
/// <see cref="ResolveHit"/>; the room calls <see cref="Tick"/> once per physics frame and acts on its result.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Events recorded since the last tick (by hits, dodges, removals) are published together at the end of
/// <see cref="Tick"/>. Events no longer tied to a present combatant come first, in the order they were recorded:
/// removed combatants' events (when they were removed) and spawn requests (when the effect ran). Then each
/// present combatant's, in the order they were added; within one combatant they keep the order they happened.
/// Same-frame feedback uses <see cref="HitResult"/>.</item>
/// <item>Before the room ends the run, clears the room or is freed, it calls <see cref="DequeueEvents"/> and
/// the use case publishes them (decision 0006).</item>
/// <item>Event handlers must not call <see cref="Tick"/> (it would advance the frame twice); doing so throws.</item>
/// <item>An idle <see cref="Tick"/> (no events) allocates nothing (decision 0011).</item>
/// </list>
/// </remarks>
public sealed class Encounter : IRecordsEvents
{
    private readonly List<Combatant> _combatants = [];
    private readonly Dictionary<CombatantId, Combatant> _byId = [];
    private readonly List<IDomainEvent> _pending = [];
    private readonly IEventBus _bus;
    private readonly bool _friendlyFire;
    private bool _hadPlayer;
    private bool _hadEnemy;
    private Team _firstDefeated;
    private bool _ticking;

    /// <summary>Creates an empty encounter.</summary>
    /// <param name="config">Global rules (friendly fire).</param>
    /// <param name="bus">Where <see cref="Tick"/> publishes the frame's events.</param>
    public Encounter(GameConfig config, IEventBus bus)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(bus);
        _friendlyFire = config.FriendlyFire;
        _bus = bus;
    }

    /// <summary>Number of combatants in the encounter, dead ones included.</summary>
    public int Count => _combatants.Count;

    /// <summary>Adds a combatant (the attached player, or a spawned enemy).</summary>
    /// <exception cref="ArgumentException">A combatant with this ID is already in the encounter.</exception>
    public void Add(Combatant combatant)
    {
        ArgumentNullException.ThrowIfNull(combatant);
        if (!_byId.TryAdd(combatant.Id, combatant))
        {
            throw new ArgumentException($"{combatant.Id} is already in the encounter.", nameof(combatant));
        }

        _combatants.Add(combatant);
        _hadPlayer |= combatant.Team == Team.Player;
        _hadEnemy |= combatant.Team == Team.Enemy;

        // A living newcomer (a new wave) undoes its side's defeat.
        if (!combatant.IsDead && _firstDefeated == combatant.Team)
        {
            _firstDefeated = Team.None;
        }
    }

    /// <summary>
    /// Removes a combatant (despawned, or the player leaving the room). Its unpublished events are kept and
    /// published at the next <see cref="Tick"/>, so a kill is never lost. Projectiles it fired still land.
    /// </summary>
    /// <returns>False if it wasn't in the encounter.</returns>
    public bool Remove(CombatantId id)
    {
        if (!_byId.Remove(id, out var combatant))
        {
            return false;
        }

        _ = _combatants.Remove(combatant);
        Collect(combatant);
        return true;
    }

    /// <summary>Finds a combatant in the encounter.</summary>
    public bool TryGet(CombatantId id, [NotNullWhen(true)] out Combatant? combatant) => _byId.TryGetValue(id, out combatant);

    /// <summary>Living combatants of a team.</summary>
    public int CountAlive(Team team)
    {
        var alive = 0;
        foreach (var combatant in _combatants)
        {
            if (combatant.Team == team && !combatant.IsDead)
            {
                alive++;
            }
        }

        return alive;
    }

    /// <summary>
    /// Resolves a hit that presentation detected. Never throws for game-state reasons: a hit on a dead,
    /// invulnerable, same-team or absent target is ignored, and the outcome says why.
    /// </summary>
    /// <param name="attacker">
    /// Who gets the credit. It needn't be in the encounter (a projectile whose shooter despawned), and is
    /// <c>default</c> for a hazard. Teams come from <see cref="Hit.AttackerTeam"/>, not from the attacker.
    /// </param>
    /// <param name="target">Who was hit; must be in the encounter, or the hit is ignored.</param>
    /// <param name="hit">The hit.</param>
    /// <exception cref="ArgumentOutOfRangeException">Damage or knockback is negative or not finite, or the team is unknown.</exception>
    public HitResult ResolveHit(CombatantId attacker, CombatantId target, Hit hit)
    {
        if (!Enum.IsDefined(hit.AttackerTeam))
        {
            throw new ArgumentOutOfRangeException(nameof(hit), hit.AttackerTeam, "Unknown attacker team.");
        }

        RequireNonNegative(hit.Damage, nameof(hit));
        RequireNonNegative(hit.Knockback, nameof(hit));

        if (!_byId.TryGetValue(target, out var victim))
        {
            return HitResult.Ignored(HitOutcome.NotInEncounter);
        }

        if (attacker == target || (hit.AttackerTeam == victim.Team && !_friendlyFire))
        {
            return HitResult.Ignored(HitOutcome.SameTeam);
        }

        var result = victim.TakeHit(attacker, hit);
        if (result.Killed && _firstDefeated == Team.None && CountAlive(victim.Team) == 0)
        {
            _firstDefeated = victim.Team;
        }

        return result;
    }

    /// <summary>
    /// Runs a list of effects in order (decision 0005). Damage goes through <see cref="ResolveHit"/>, so teams,
    /// invulnerability and death apply; heals, stamina and timed modifiers go to the target or the source
    /// (<see cref="EffectDefinition.Subject"/>), and are skipped when that combatant isn't in the encounter;
    /// spawns record <see cref="SpawnRequested"/>, published at the next <see cref="Tick"/> before present
    /// combatants' events. Allocates nothing for effects that change nothing. A landed damage effect usually makes
    /// the target briefly invulnerable, so later damage effects in the same list don't land (see <see cref="EffectsResult.Hit"/>).
    /// </summary>
    /// <param name="effects">The effects, in order.</param>
    /// <param name="context">Who, against whom, where.</param>
    /// <exception cref="ArgumentException">A timed-modifier effect runs without a valid <see cref="EffectContext.SourceContent"/>.</exception>
    public EffectsResult ApplyEffects(EffectList effects, in EffectContext context)
    {
        ArgumentNullException.ThrowIfNull(effects);
        var hit = default(HitResult);
        var anyLanded = false;
        var healed = 0;
        var spawned = 0;
        for (var i = 0; i < effects.Count; i++)
        {
            switch (effects[i])
            {
                case DealDamageEffect damage:
                    var result = ResolveHit(context.Source, context.Target, new Hit(context.SourceTeam, damage.Damage, damage.Knockback));
                    if (result.Landed)
                    {
                        hit = anyLanded
                            ? new HitResult(HitOutcome.Landed, SaturatingAdd(hit.Damage, result.Damage), hit.Killed || result.Killed, hit.Knockback + result.Knockback)
                            : result;
                        anyLanded = true;
                    }
                    else if (hit.Outcome == HitOutcome.None)
                    {
                        hit = result;
                    }

                    break;
                case HealEffect heal when Subject(heal, context) is { } patient:
                    healed = SaturatingAdd(healed, patient.Heal(heal.Amount));
                    break;
                case RestoreStaminaEffect stamina when Subject(stamina, context) is { } runner:
                    runner.RestoreStamina(stamina.Amount);
                    break;
                case AddModifiersEffect grant when Subject(grant, context) is { IsDead: false } holder:
                    if (!context.SourceContent.IsValid)
                    {
                        throw new ArgumentException("Timed modifiers need the effect's source content.", nameof(context));
                    }

                    _ = holder.Stats.AddGrant(SourceKind.Timed, context.SourceContent, grant.Modifiers, duration: grant.DurationSeconds);
                    break;
                case SpawnEffect spawn:
                    _pending.Add(new SpawnRequested(context.Source, context.SourceTeam, spawn.What, context.Point, context.Direction));
                    spawned++;
                    break;
                default:
                    break;
            }
        }

        return new EffectsResult(hit, healed, spawned);
    }

    /// <summary>
    /// Whether a hit from <paramref name="attacker"/> (team <paramref name="attackerTeam"/>) would reach
    /// <paramref name="target"/> now: <see cref="HitOutcome.Landed"/> if so, else why not (not in the encounter, same
    /// team, dead, invulnerable or dodging). Changes nothing. A projectile asks before it runs its effects, so
    /// non-damage effects follow the same rules as damage.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The team is unknown.</exception>
    public HitOutcome CheckHit(CombatantId attacker, Team attackerTeam, CombatantId target)
    {
        if (!Enum.IsDefined(attackerTeam))
        {
            throw new ArgumentOutOfRangeException(nameof(attackerTeam), attackerTeam, "Unknown attacker team.");
        }

        if (!_byId.TryGetValue(target, out var victim))
        {
            return HitOutcome.NotInEncounter;
        }

        if (attacker == target || (attackerTeam == victim.Team && !_friendlyFire))
        {
            return HitOutcome.SameTeam;
        }

        return victim.IsDead ? HitOutcome.TargetDead
            : victim.IsInvulnerable ? HitOutcome.Invulnerable
            : HitOutcome.Landed;
    }

    /// <summary>Starts a dodge: needs the combatant alive, not dodging, and with stamina for the dodge cost.</summary>
    /// <returns>False if it can't dodge now, or isn't in the encounter.</returns>
    public bool TryStartDodge(CombatantId id) => _byId.TryGetValue(id, out var combatant) && combatant.TryStartDodge();

    /// <summary>Spends stamina (a heavy attack, a skill) if the combatant has enough.</summary>
    /// <returns>False if it hasn't enough, is dead, or isn't in the encounter.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> is negative or not finite.</exception>
    public bool TrySpendStamina(CombatantId id, float amount)
    {
        RequireNonNegative(amount, nameof(amount));
        return _byId.TryGetValue(id, out var combatant) && combatant.TrySpendStamina(amount);
    }

    /// <summary>
    /// Advances every combatant (timed grants, invulnerability, dodges, stamina regen) in the order they were
    /// added, publishes all events recorded since the last tick in one batch, and reports whether either side
    /// is defeated.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="deltaSeconds"/> is negative or not finite.</exception>
    /// <exception cref="InvalidOperationException">Called from an event handler during this encounter's own tick.</exception>
    public EncounterTickResult Tick(float deltaSeconds)
    {
        RequireNonNegative(deltaSeconds, nameof(deltaSeconds));
        if (_ticking)
        {
            throw new InvalidOperationException("Encounter.Tick must not be called from an event handler during its own tick.");
        }

        _ticking = true;
        try
        {
            for (var i = 0; i < _combatants.Count; i++)
            {
                _combatants[i].Tick(deltaSeconds);
            }

            var events = TakePending();
            if (events.Length > 0)
            {
                _bus.PublishAll(events);
            }
        }
        finally
        {
            _ticking = false;
        }

        return new EncounterTickResult(
            _hadPlayer && CountAlive(Team.Player) == 0,
            _hadEnemy && CountAlive(Team.Enemy) == 0,
            _firstDefeated);
    }

    /// <inheritdoc />
    /// <remarks>Everything <see cref="Tick"/> would publish next, for the room's last drain.</remarks>
    public IReadOnlyList<IDomainEvent> DequeueEvents() => TakePending();

    private static int SaturatingAdd(int a, int b) => (int)Math.Min(int.MaxValue, (long)a + b);

    private Combatant? Subject(EffectDefinition effect, in EffectContext context) =>
        _byId.GetValueOrDefault(effect.Subject == EffectSubject.Self ? context.Source : context.Target);

    private static void RequireNonNegative(float value, string name)
    {
        if (!float.IsFinite(value) || value < 0)
        {
            throw new ArgumentOutOfRangeException(name, value, "Must be finite and not negative.");
        }
    }

    // Copies out and clears the pending events, so a handler that changes the encounter while they are
    // delivered can't disturb the batch. Allocates only when there are events.
    private IDomainEvent[] TakePending()
    {
        for (var i = 0; i < _combatants.Count; i++)
        {
            Collect(_combatants[i]);
        }

        if (_pending.Count == 0)
        {
            return [];
        }

        var events = _pending.ToArray();
        _pending.Clear();
        return events;
    }

    private void Collect(Combatant combatant)
    {
        if (combatant.HasEvents)
        {
            _pending.AddRange(combatant.DequeueEvents());
        }
    }
}
