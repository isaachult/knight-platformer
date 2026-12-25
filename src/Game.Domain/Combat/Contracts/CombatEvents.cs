using System.Numerics;
using Game.Domain.Shared;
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

/// <summary>A combatant got health back.</summary>
/// <param name="Target">Who was healed.</param>
/// <param name="Amount">Health restored (after the cap at the maximum).</param>
/// <param name="HealthLeft">Health after the heal.</param>
public sealed record Healed(CombatantId Target, int Amount, int HealthLeft) : IDomainEvent;

/// <summary>An effect asked presentation to spawn something (a projectile, an area).</summary>
/// <param name="Source">Who it belongs to (gets the credit for its hits).</param>
/// <param name="SourceTeam">The team it is on.</param>
/// <param name="What">The content to spawn.</param>
/// <param name="Origin">Where on the ground plane.</param>
/// <param name="Direction">Which way; a unit vector, or zero.</param>
public sealed record SpawnRequested(CombatantId Source, Team SourceTeam, ContentKey What, Vector2 Origin, Vector2 Direction) : IDomainEvent;
