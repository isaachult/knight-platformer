namespace Game.Domain.Combat.Contracts;

/// <summary>
/// What the room acts on after <see cref="Encounter.Tick"/>: whether either side is defeated. A side is
/// defeated when it has had at least one member in the encounter and none of those present is alive. The
/// encounter doesn't know about waves; a room with more to spawn decides itself whether "enemies defeated"
/// clears it.
/// </summary>
/// <param name="PlayerDefeated">Every player-team combatant present is dead.</param>
/// <param name="EnemiesDefeated">Every enemy-team combatant present is dead.</param>
/// <param name="FirstDefeated">
/// Which side lost its last living member first, by kill order; <see cref="Team.None"/> if neither has.
/// Settles a frame where the player and the last enemy both die.
/// </param>
public readonly record struct EncounterTickResult(bool PlayerDefeated, bool EnemiesDefeated, Team FirstDefeated);
