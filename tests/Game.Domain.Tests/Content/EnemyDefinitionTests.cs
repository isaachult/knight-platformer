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
}
