using Game.Domain.Content;
using Game.Domain.Shared;
using static Game.Domain.Tests.Combat.Weapons.WeaponTestData;

namespace Game.Domain.Tests.Content;

public class EnemyDefinitionTests
{
    [Fact]
    public void A_valid_enemy_keeps_its_values_and_refers_to_its_stats()
    {
        Assert.True(EnemyDefinition.TryCreate("enemy.sample", [("stat.max_health", 60f)], 2f, Step(), 8f, 1f, out var enemy, out var problems), string.Join(" ", problems));

        Assert.Equal("enemy.sample", enemy.Id.ToString());
        Assert.Equal(60f, enemy.BaseStatValues[StatId.Parse("stat.max_health")]);
        Assert.Equal(2f, enemy.Size);
        var references = new List<ContentKey>();
        enemy.CollectReferences(references);
        Assert.Equal([StatId.Parse("stat.max_health").Key], references);
    }

    [Fact]
    public void Every_problem_is_reported()
    {
        var bad = Step() with { Width = 0 };

        Assert.False(EnemyDefinition.TryCreate("cat", [("stat.max_health", 1f), ("stat.max_health", 2f)], 0f, bad, float.NaN, -1f, out var enemy, out var problems));

        Assert.Null(enemy);
        Assert.Contains(problems, p => p.Contains("enemy ID", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("set more than once", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.StartsWith("The size", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.StartsWith("The notice range", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.StartsWith("The attack range", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.StartsWith("Attack: the width", StringComparison.Ordinal));
    }

    [Fact]
    public void An_enemy_needs_an_attack()
    {
        Assert.False(EnemyDefinition.TryCreate("enemy.sample", [], 1f, null, 8f, 2f, out _, out var problems));
        Assert.Equal(["An enemy needs an attack."], problems);
    }

    [Fact]
    public void The_attack_range_must_not_exceed_the_reach()
    {
        Assert.False(EnemyDefinition.TryCreate("enemy.sample", [], 1f, Step() with { Reach = 1.5f }, 8f, 2f, out _, out var problems));
        Assert.Contains(problems, p => p.StartsWith("The attack range (2) must not exceed", StringComparison.Ordinal));
    }

    public static TheoryData<EnemyBehaviour, float, string> InvalidBehaviours => new()
    {
        { new EnemyBehaviour(EnemyBehaviourKind.Ranged, Projectile: Shot), 6f, "keep distance" },
        { new EnemyBehaviour(EnemyBehaviourKind.Ranged, KeepDistance: 6f, Projectile: Shot), 6f, "keep distance" },
        { new EnemyBehaviour(EnemyBehaviourKind.Ranged, KeepDistance: 3f), 6f, "needs a projectile" },
        { new EnemyBehaviour(EnemyBehaviourKind.Ranged, KeepDistance: 3f, Projectile: ContentKey.Parse("enemy.other")), 6f, "needs a projectile" },
        { new EnemyBehaviour(EnemyBehaviourKind.Melee, Projectile: Shot), 1f, "Only a ranged enemy has a projectile" },
        { new EnemyBehaviour(EnemyBehaviourKind.Pounce), 2f, "leap distance" },
        { new EnemyBehaviour(EnemyBehaviourKind.Pounce, LeapDistance: 1f), 9f, "reach plus the leap" },
        { new EnemyBehaviour((EnemyBehaviourKind)9), 1f, "Unknown enemy behaviour" },
        { new EnemyBehaviour(EnemyBehaviourKind.Melee, LeapDistance: 3f), 1f, "Only a pouncing enemy" },
        { new EnemyBehaviour(EnemyBehaviourKind.Pounce, KeepDistance: 1f, LeapDistance: 1f), 1f, "Only a ranged enemy" },
    };

    [Theory]
    [MemberData(nameof(InvalidBehaviours))]
    public void Behaviour_numbers_are_checked_per_kind(EnemyBehaviour behaviour, float attackRange, string expected)
    {
        Assert.False(EnemyDefinition.TryCreate("enemy.sample", [], 1f, Step(), 10f, attackRange, out _, out var problems, behaviour));

        Assert.Contains(problems, line => line.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void A_ranged_enemy_may_attack_from_beyond_its_reach_and_a_pounce_from_reach_plus_leap()
    {
        Assert.True(EnemyDefinition.TryCreate("enemy.a", [], 1f, Step() with { Reach = 1f }, 10f, 8f, out var ranged, out var p1, new EnemyBehaviour(EnemyBehaviourKind.Ranged, KeepDistance: 3f, Projectile: Shot)), string.Join(" ", p1));
        Assert.True(EnemyDefinition.TryCreate("enemy.b", [], 1f, Step() with { Reach = 1f }, 10f, 4f, out var pounce, out var p2, new EnemyBehaviour(EnemyBehaviourKind.Pounce, LeapDistance: 3f)), string.Join(" ", p2));

        Assert.Equal(EnemyBehaviourKind.Ranged, ranged.Behaviour.Kind);
        Assert.Equal(3f, pounce.Behaviour.LeapDistance);
    }

    [Fact]
    public void Without_a_behaviour_it_is_melee_with_no_tags()
    {
        Assert.True(EnemyDefinition.TryCreate("enemy.sample", [], 1f, Step(), 8f, 1f, out var enemy, out _));

        Assert.Same(EnemyBehaviour.Melee, enemy.Behaviour);
        Assert.Empty(enemy.Tags);
    }

    [Theory]
    [InlineData("Cat")]
    [InlineData("cat-like")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("_cat")]
    [InlineData("9lives")]
    public void Tags_must_be_snake_case(string? tag)
    {
        Assert.False(EnemyDefinition.TryCreate("enemy.sample", [], 1f, Step(), 8f, 1f, out _, out var problems, tags: [tag]));

        Assert.Contains(problems, line => line.Contains("snake_case", StringComparison.Ordinal));
    }

    [Fact]
    public void A_tag_listed_twice_is_a_problem_and_tags_come_out_sorted()
    {
        Assert.False(EnemyDefinition.TryCreate("enemy.sample", [], 1f, Step(), 8f, 1f, out _, out var problems, tags: ["cat", "cat"]));
        Assert.Contains(problems, line => line.Contains("twice", StringComparison.Ordinal));

        Assert.True(EnemyDefinition.TryCreate("enemy.sample", [], 1f, Step(), 8f, 1f, out var enemy, out _, tags: ["fluffy", "cat"]));
        Assert.Equal(["cat", "fluffy"], enemy.Tags);
    }

    private static readonly ContentKey Shot = ContentKey.Parse("projectile.shot");

    [Fact]
    public void A_ranged_enemy_references_its_projectile()
    {
        Assert.True(EnemyDefinition.TryCreate("enemy.a", [("stat.max_health", 5f)], 1f, Step(), 10f, 6f, out var enemy, out _, new EnemyBehaviour(EnemyBehaviourKind.Ranged, KeepDistance: 3f, Projectile: Shot)));
        var references = new List<ContentKey>();

        enemy.CollectReferences(references);

        Assert.Equal([ContentKey.Parse("stat.max_health"), Shot], references);
    }
}
