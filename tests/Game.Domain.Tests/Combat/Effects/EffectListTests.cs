using Game.Domain.Combat.Effects;
using Game.Domain.Shared;
using Game.Domain.Shared.Stats;

namespace Game.Domain.Tests.Combat.Effects;

public class EffectListTests
{
    [Fact]
    public void Valid_effects_make_a_list_in_order()
    {
        EffectDefinition[] effects = [new DealDamageEffect(10, 2), new HealEffect(5), new SpawnEffect(EffectTestData.Bolt)];

        Assert.True(EffectList.TryCreate(effects, "skill.x", out var list, out var problems));

        Assert.Empty(problems);
        Assert.Equal(effects, list);
    }

    [Fact]
    public void No_effects_is_the_empty_list()
    {
        Assert.True(EffectList.TryCreate([], "skill.x", out var list, out _));
        Assert.Same(EffectList.Empty, list);
    }

    public static TheoryData<EffectDefinition?, string> Invalid => new()
    {
        { null, "is empty" },
        { new DealDamageEffect(-1), "damage" },
        { new DealDamageEffect(1, float.NaN), "knockback" },
        { new HealEffect(float.PositiveInfinity), "amount" },
        { new RestoreStaminaEffect(-5), "amount" },
        { new AddModifiersEffect([], 1), "at least one modifier" },
        { new AddModifiersEffect([new Modifier(CoreStats.MoveSpeed, ModifierOp.PercentAdd, -0.5f)], 0), "duration" },
        { new AddModifiersEffect([new Modifier(CoreStats.MoveSpeed, (ModifierOp)99, 1)], 1), "known operation" },
        { new SpawnEffect(default), "ID of what to spawn" },
        { new HealEffect(1, (EffectSubject)7), "unknown subject" },
    };

    [Theory]
    [MemberData(nameof(Invalid))]
    public void Invalid_effects_are_reported_with_their_position(EffectDefinition? effect, string expected)
    {
        Assert.False(EffectList.TryCreate([new HealEffect(1), effect], "skill.x", out var list, out var problems));

        Assert.Null(list);
        var line = Assert.Single(problems);
        Assert.StartsWith("skill.x effect 2", line, StringComparison.Ordinal);
        Assert.Contains(expected, line, StringComparison.Ordinal);
    }

    [Fact]
    public void The_list_is_a_copy()
    {
        var effects = new List<EffectDefinition?> { new HealEffect(1) };
        Assert.True(EffectList.TryCreate(effects, "x", out var list, out _));

        effects[0] = new HealEffect(99);

        Assert.Equal(new HealEffect(1), list[0]);
    }

    [Fact]
    public void Effects_compare_by_value()
    {
        Assert.Equal(new SpawnEffect(ContentKey.Parse("projectile.a")), new SpawnEffect(ContentKey.Parse("projectile.a")));
    }
}
