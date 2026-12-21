using Game.Domain.Shared.Stats;

namespace Game.Domain.Tests.Shared.Stats;

public class StatIdTests
{
    [Fact]
    public void Accepts_only_stat_type_ids()
    {
        Assert.True(StatId.TryParse("stat.max_health", out var id));
        Assert.Equal("stat.max_health", id.ToString());
        Assert.False(StatId.TryParse("enemy.alley_cat", out _));
        Assert.False(StatId.TryParse("not valid", out _));
        _ = Assert.Throws<FormatException>(() => StatId.Parse("enemy.alley_cat"));
    }

    [Fact]
    public void Default_is_invalid_and_ids_compare_by_value()
    {
        Assert.False(default(StatId).IsValid);
        Assert.Equal(StatId.Parse("stat.a"), StatId.Parse("stat.a"));
        Assert.Equal(CoreStats.MaxHealth, StatId.Parse("stat.max_health"));
    }
}

public class StatDefinitionTests
{
    [Fact]
    public void Requires_min_default_max_in_order_and_finite()
    {
        var id = StatId.Parse("stat.x");
        _ = new StatDefinition(id, 5, 5, 5);
        _ = Assert.Throws<ArgumentException>(() => new StatDefinition(id, 1, 2, 3));
        _ = Assert.Throws<ArgumentException>(() => new StatDefinition(id, 4, 2, 3));
        _ = Assert.Throws<ArgumentException>(() => new StatDefinition(id, 2, 3, 1));
        _ = Assert.Throws<ArgumentException>(() => new StatDefinition(id, float.NaN, 0, 1));
        _ = Assert.Throws<ArgumentException>(() => new StatDefinition(id, 0, 0, float.PositiveInfinity));
        _ = Assert.Throws<ArgumentException>(() => new StatDefinition(default, 0, 0, 1));
    }

    [Fact]
    public void Error_messages_use_invariant_formatting()
    {
        // Tests run under sv-SE: a culture leak would print "1,5" and "−1".
        var error = Assert.Throws<ArgumentException>(() => new StatDefinition(StatId.Parse("stat.x"), 1.5f, -1f, 1f));
        Assert.Contains("-1 <= 1.5 <= 1", error.Message, StringComparison.Ordinal);
    }
}
