using Game.Domain.Shared.Events;

namespace Game.Domain.Combat.Contracts;

/// <summary>A hit landed on <paramref name="Target"/> (also when it rounds to 0 damage).</summary>
/// <param name="Attacker">Who dealt it; may have left the encounter, or be <c>default</c> for a hazard.</param>
/// <param name="Target">Who took it.</param>
/// <param name="Amount">Damage after rounding, not capped by the health left (overkill counts).</param>
/// <param name="HealthLeft">The target's health afterwards; 0 when killed.</param>
public sealed record DamageDealt(CombatantId Attacker, CombatantId Target, int Amount, int HealthLeft) : IDomainEvent;

/// <summary>An enemy-team combatant reached 0 health.</summary>
/// <param name="Enemy">The combatant that died.</param>
/// <param name="Killer">
/// Who dealt the killing hit; <c>default</c> for a hazard. With friendly fire on it can be another enemy, so
/// reward and credit handlers should check it.
/// </param>
public sealed record EnemyKilled(CombatantId Enemy, CombatantId Killer) : IDomainEvent;

/// <summary>A player-team combatant reached 0 health.</summary>
/// <param name="Player">The combatant that died.</param>
/// <param name="Killer">Who dealt the killing hit; <c>default</c> for a hazard.</param>
public sealed record PlayerDied(CombatantId Player, CombatantId Killer) : IDomainEvent;

/// <summary>A combatant started a dodge (stamina spent, invulnerability started).</summary>
/// <param name="Combatant">Who dodged.</param>
public sealed record DodgeStarted(CombatantId Combatant) : IDomainEvent;
