using Game.Domain.Combat.Effects;
using Game.Domain.Content;
using Game.Domain.Shared;
using Game.Domain.Shared.Stats;

namespace Game.Domain.Tests.Combat.Skills;

internal static class SkillTestData
{
    public const float BoltCooldown = 4f;
    public const float GuardCooldown = 10f;
    public static readonly ContentKey Bolt = ContentKey.Parse("projectile.test_bolt");

    /// <summary>Aimed: spawns a bolt. 4 s cooldown.</summary>
    public static SkillDefinition Shot() => Create("skill.test_shot", BoltCooldown, SkillTargeting.Aim, [new SpawnEffect(Bolt)], "throw");

    /// <summary>Self: full knockback resistance for 3 s and 20 stamina. 10 s cooldown.</summary>
    public static SkillDefinition Guard() => Create(
        "skill.test_guard",
        GuardCooldown,
        SkillTargeting.Self,
        [new AddModifiersEffect([new Modifier(CoreStats.KnockbackResistance, ModifierOp.Flat, 1)], 3f), new RestoreStaminaEffect(20)],
        null);

    public static SkillDefinition Create(string id, float cooldown, SkillTargeting targeting, EffectDefinition?[] effects, string? animation) =>
        SkillDefinition.TryCreate(id, cooldown, targeting, effects, animation, out var skill, out var problems)
            ? skill
            : throw new InvalidOperationException(string.Join(" ", problems));
}
