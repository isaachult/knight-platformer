namespace Game.Domain.Combat.Contracts;

/// <summary>
/// One hit as presentation detected it (a hitbox overlapping a hurtbox, or a projectile in the grid).
/// The attacker's bonuses are already in <see cref="Damage"/>; the target's resistances apply in
/// <see cref="Encounter.ResolveHit"/>.
/// </summary>
/// <param name="AttackerTeam">
/// The team the hit comes from, carried by the hitbox or projectile so it still counts after its owner is
/// gone. <see cref="Team.None"/> is a neutral hazard that hits every team.
/// </param>
/// <param name="Damage">
/// Damage before rounding; finite and not negative. Rounded halves away from zero; anything from
/// <see cref="int.MaxValue"/> up counts as <see cref="int.MaxValue"/>.
/// </param>
/// <param name="Knockback">Knockback strength before the target's resistance; finite and not negative.</param>
public readonly record struct Hit(Team AttackerTeam, float Damage, float Knockback = 0f);
