using Game.Domain.Combat.Contracts;

namespace Game.Domain.Combat.Effects;

/// <summary>What a list of effects did, for feedback in the same physics frame.</summary>
/// <param name="Hit">
/// The damage effects together: landed if any landed (damage and knockback summed, killed if one killed),
/// else the first damage effect's outcome; <see cref="HitOutcome.None"/> when there was no damage effect.
/// </param>
/// <param name="Healed">Health restored, in total.</param>
/// <param name="Spawned">Spawn requests recorded.</param>
public readonly record struct EffectsResult(HitResult Hit, int Healed, int Spawned);
