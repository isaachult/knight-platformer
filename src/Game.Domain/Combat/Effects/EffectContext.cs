using System.Numerics;
using Game.Domain.Combat.Contracts;
using Game.Domain.Shared;

namespace Game.Domain.Combat.Effects;

/// <summary>Where and by whom a list of effects is used, for <see cref="Encounter.ApplyEffects"/>.</summary>
/// <param name="Source">Who uses them, and gets the credit; needn't be in the encounter (a projectile whose shooter is gone).</param>
/// <param name="SourceTeam">The team they come from (carried by the projectile or hitbox).</param>
/// <param name="SourceContent">The content they belong to (a skill, a projectile): the source of timed modifiers.</param>
/// <param name="Target">Who was hit, or <c>default</c> when the effects aim at a point (a skill cast at the ground).</param>
/// <param name="Point">Where on the ground plane (spawns start here).</param>
/// <param name="Direction">Which way (spawns fly this way); a unit vector, or zero.</param>
public readonly record struct EffectContext(
    CombatantId Source,
    Team SourceTeam,
    ContentKey SourceContent,
    CombatantId Target,
    Vector2 Point,
    Vector2 Direction);
