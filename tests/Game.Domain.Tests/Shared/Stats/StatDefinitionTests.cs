using System.Reflection;
using Game.Domain.Shared;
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

public class StatDefinitionTryCreateTests
{
    private static readonly StatId Id = StatId.Parse("stat.x");

    [Fact]
    public void Valid_values_create_a_definition_without_problems()
    {
        Assert.True(StatDefinition.TryCreate(Id, 5, 1, 9, out var definition, out var problems));

        Assert.Empty(problems);
        Assert.Equal(Id, definition.Id);
        Assert.Equal(Id.Key, definition.Key);
        Assert.Equal(5, definition.DefaultValue);
        Assert.Equal(1, definition.Min);
        Assert.Equal(9, definition.Max);
    }

    [Theory]
    [InlineData(float.NaN, 0, 1)]
    [InlineData(0, float.NegativeInfinity, 1)]
    [InlineData(0, 0, float.PositiveInfinity)]
    public void Non_finite_values_are_reported_not_thrown(float defaultValue, float min, float max)
    {
        Assert.False(StatDefinition.TryCreate(Id, defaultValue, min, max, out var definition, out var problems));

        Assert.Null(definition);
        Assert.Contains("finite", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(2, 3, 1)]
    [InlineData(0, 1, 5)]
    [InlineData(6, 1, 5)]
    public void Min_above_max_or_default_out_of_range_is_reported(float defaultValue, float min, float max)
    {
        Assert.False(StatDefinition.TryCreate(Id, defaultValue, min, max, out var definition, out var problems));

        Assert.Null(definition);
        Assert.Contains("min <= default <= max", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void Default_id_is_reported()
    {
        Assert.False(StatDefinition.TryCreate(default, 0, 0, 1, out _, out var problems));

        Assert.Single(problems);
    }

    [Fact]
    public void Stat_id_is_the_typed_content_id_and_the_type_prefix_is_stat()
    {
        Assert.Equal("stat", StatDefinition.TypePrefix);
        Assert.Equal(typeof(ContentId<StatDefinition>), typeof(StatId));
    }

    [Fact]
    public void A_stat_references_no_other_content()
    {
        var references = new List<ContentKey>();

        new StatDefinition(Id, 0, 0, 1).CollectReferences(references);

        Assert.Empty(references);
    }
}

public class CoreStatsTests
{
    [Fact]
    public void All_lists_every_public_static_stat_id_field()
    {
        var fields = typeof(CoreStats).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType == typeof(StatId))
            .Select(field => (StatId)field.GetValue(null)!)
            .OrderBy(id => id.ToString(), StringComparer.Ordinal);

        Assert.Equal(fields, CoreStats.All.OrderBy(id => id.ToString(), StringComparer.Ordinal));
        Assert.Equal(CoreStats.All.Count, CoreStats.All.Distinct().Count());
    }
}
