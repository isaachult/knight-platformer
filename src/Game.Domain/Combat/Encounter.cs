using System.Diagnostics.CodeAnalysis;
using Game.Domain.Combat.Contracts;
using Game.Domain.Shared.Config;
using Game.Domain.Shared.Events;

namespace Game.Domain.Combat;

/// <summary>
/// One room's fight: every combatant in it, hit resolution and the per-frame tick
/// (architecture.md, "One physics frame"). Presentation detects overlaps and calls
/// <see cref="ResolveHit"/>; the room calls <see cref="Tick"/> once per physics frame and acts on its result.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Events recorded since the last tick (by hits, dodges, removals) are published together at the end of
/// <see cref="Tick"/>. Removed combatants' events come first (in the order they were removed), then each
/// present combatant's in the order they were added; within one combatant they keep the order they happened.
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
