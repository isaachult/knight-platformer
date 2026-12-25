using Game.Domain.Combat.Effects;
using Game.Domain.Content;
using Game.Domain.Shared;
using Game.Domain.Shared.Config;
using Game.Domain.Shared.Stats;
using Game.Domain.Tests.Combat.Skills;

namespace Game.Domain.Tests.Content;

public sealed class SkillDefinitionTests
{
    [Fact]
    public void A_valid_skill_keeps_its_fields()
    {
        var skill = SkillTestData.Shot();

        Assert.Equal("skill.test_shot", skill.Id.ToString());
        Assert.Equal(SkillTestData.BoltCooldown, skill.CooldownSeconds);
        Assert.Equal(SkillTargeting.Aim, skill.Targeting);
        Assert.Equal(new SpawnEffect(SkillTestData.Bolt), skill.Effects[0]);
        Assert.Equal("throw", skill.Animation);
    }

    [Fact]
    public void No_animation_is_empty()
    {
        Assert.Equal(string.Empty, SkillTestData.Guard().Animation);
    }

    public static TheoryData<string, float, int, int, string?, string> Invalid => new()
    {
        { "projectile.shot", 1f, 0, 1, null, "skill ID" },
        { "skill.shot", 0f, 0, 1, null, "cooldown" },
        { "skill.shot", float.NaN, 0, 1, null, "cooldown" },
        { "skill.shot", 1f, 7, 1, null, "targeting" },
        { "skill.shot", 1f, 0, 0, null, "at least one effect" },
        { "skill.shot", 1f, 0, 1, "Throw", "animation" },
    };

    [Theory]
    [MemberData(nameof(Invalid))]
    public void Invalid_fields_are_reported(string id, float cooldown, int targeting, int effectCount, string? animation, string expected)
    {
        var effects = effectCount == 0 ? [] : new EffectDefinition?[] { new HealEffect(5) };

        Assert.False(SkillDefinition.TryCreate(id, cooldown, (SkillTargeting)targeting, effects, animation, out var skill, out var problems));

        Assert.Null(skill);
        Assert.Contains(problems, p => p.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void Invalid_effects_are_reported_with_the_skill_prefix()
    {
        Assert.False(SkillDefinition.TryCreate("skill.shot", 1f, SkillTargeting.Self, [null, new HealEffect(-1)], null, out _, out var problems));

        Assert.NotEmpty(problems);
        Assert.All(problems, p => Assert.Contains("Skill", p, StringComparison.Ordinal));
    }

    [Fact]
    public void Effects_that_would_land_on_nothing_are_reported()
    {
        Assert.False(SkillDefinition.TryCreate("skill.a", 1f, SkillTargeting.Aim, [new HealEffect(5, EffectSubject.Target)], null, out _, out var aimed));
        Assert.Contains(aimed, p => p.Contains("Aim skill has none", StringComparison.Ordinal));

        Assert.False(SkillDefinition.TryCreate("skill.b", 1f, SkillTargeting.Aim, [new DealDamageEffect(5)], null, out _, out var damage));
        Assert.Contains(damage, p => p.Contains("Aim skill has none", StringComparison.Ordinal));

        Assert.False(SkillDefinition.TryCreate("skill.c", 1f, SkillTargeting.Self, [new DealDamageEffect(5)], null, out _, out var self));
        Assert.Contains(self, p => p.Contains("Self skill", StringComparison.Ordinal));

        Assert.True(SkillDefinition.TryCreate("skill.d", 1f, SkillTargeting.Aim, [new SpawnEffect(SkillTestData.Bolt), new HealEffect(5)], null, out _, out _));
    }

    [Fact]
    public void A_skill_references_what_its_effects_name()
    {
        var references = new List<ContentKey>();

        SkillTestData.Guard().CollectReferences(references);
        SkillTestData.Shot().CollectReferences(references);

        Assert.Contains(CoreStats.KnockbackResistance.Key, references);
        Assert.Contains(SkillTestData.Bolt, references);
    }

    [Fact]
    public void Modifiers_outside_the_configured_percent_range_are_reported()
    {
        var skill = SkillTestData.Create(
            "skill.too_fast",
            1f,
            SkillTargeting.Self,
            [new AddModifiersEffect([new Modifier(CoreStats.MoveSpeed, ModifierOp.PercentAdd, 50)], 1f)],
            null);
        var problems = new List<string>();

        skill.CheckConfig(GameConfig.ForTests, problems);

        Assert.NotEmpty(problems);
    }
}
