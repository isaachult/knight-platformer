using Game.Domain.Shared;
using Game.Domain.Shared.Stats;
using static Game.Domain.Tests.Shared.Stats.StatTestData;

namespace Game.Domain.Tests.Shared.Stats;

public class StatSheetFormulaTests
{

    [Fact]
    public void Without_modifiers_the_value_is_the_base()
    {
        var sheet = Sheet(powerBase: 100);

        Assert.Equal(100f, sheet.Value(Power));
        Assert.Equal(100f, sheet.BaseValue(Power));
    }

    [Fact]
    public void Base_values_can_differ_from_the_definition_default()
    {
        var sheet = new StatSheet(
            [new StatDefinition(Power, 100, 0, 1_000)],
            baseValues: new Dictionary<StatId, float> { [Power] = 30 });

        Assert.Equal(30f, sheet.Value(Power));
    }

    [Fact]
    public void Flat_modifiers_add_to_the_base()
    {
        var sheet = Sheet(powerBase: 100);
        _ = sheet.AddGrant(SourceKind.Item, Sword, [Flat(10), Flat(-4)]);

        Assert.Equal(106f, sheet.Value(Power));
    }

    [Fact]
    public void PercentAdd_modifiers_are_summed_then_applied_once()
    {
        var sheet = Sheet(powerBase: 100);
        _ = sheet.AddGrant(SourceKind.Item, Sword, [PercentAdd(0.25f), PercentAdd(0.25f)]);

        Assert.Equal(150f, sheet.Value(Power), 4);
    }

    [Fact]
    public void PercentMult_modifiers_multiply_each_on_its_own()
    {
        var sheet = Sheet(powerBase: 100);
        _ = sheet.AddGrant(SourceKind.Item, Sword, [PercentMult(0.5f), PercentMult(0.5f)]);

        Assert.Equal(225f, sheet.Value(Power), 4);
    }

    [Fact]
    public void All_three_combine_as_base_plus_flat_times_additive_times_multiplicative()
    {
        var sheet = Sheet(powerBase: 100);
        _ = sheet.AddGrant(SourceKind.Item, Sword, [Flat(20), PercentAdd(0.5f), PercentAdd(-0.25f), PercentMult(1f), PercentMult(-0.5f)]);

        // (100 + 20) × (1 + 0.5 − 0.25) × (1 + 1) × (1 − 0.5) = 120 × 1.25 × 2 × 0.5 = 150
        Assert.Equal(150f, sheet.Value(Power), 4);
    }

    [Fact]
    public void Additive_percent_factor_floors_at_zero()
    {
        var sheet = Sheet(powerBase: 100, min: -1_000);
        _ = sheet.AddGrant(SourceKind.Status, Haste, [PercentAdd(-1f), PercentAdd(-0.75f), Flat(50)]);

        // max(0, 1 − 1.75) = 0, never a negative factor.
        Assert.Equal(0f, sheet.Value(Power));
    }

    [Fact]
    public void Each_multiplicative_factor_floors_at_zero()
    {
        // A wider percent range than the default, so a factor can go below −1.
        var sheet = Sheet(powerBase: 100, min: -1_000, percentRange: new PercentRange(-5f, 10f));
        _ = sheet.AddGrant(SourceKind.Status, Haste, [PercentMult(-3f), PercentMult(-3f)]);

        // Without flooring, (1 − 3) × (1 − 3) = 4 would give +400.
        Assert.Equal(0f, sheet.Value(Power));
    }

    [Fact]
    public void Values_clamp_to_the_stat_min_and_max()
    {
        var sheet = Sheet(powerBase: 100, min: 10, max: 200);
        var big = sheet.AddGrant(SourceKind.Item, Sword, [Flat(1_000)]);
        Assert.Equal(200f, sheet.Value(Power));

        _ = sheet.RemoveBySource(big);
        _ = sheet.AddGrant(SourceKind.Item, Sword, [Flat(-1_000)]);
        Assert.Equal(10f, sheet.Value(Power));
    }

    [Fact]
    public void Modifiers_only_affect_their_own_stat()
    {
        var sheet = Sheet(powerBase: 100);
        _ = sheet.AddGrant(SourceKind.Item, Sword, [Flat(5, Speed)]);

        Assert.Equal(100f, sheet.Value(Power));
        Assert.Equal(15f, sheet.Value(Speed));
    }

    [Fact]
    public void Summation_order_is_fixed_so_any_add_order_gives_bit_identical_results()
    {
        // Flats chosen so double addition order matters: summed naively, these orders give two different
        // float results (1.4 and 1.40000010...) for base 1.1.
        (SourceKind Kind, string Id, Modifier[] Mods)[] grants =
        [
            (SourceKind.Item, "item.a", [Flat(1e8f)]),
            (SourceKind.RunEffect, "run_effect.b", [Flat(0.1f)]),
            (SourceKind.Status, "status.c", [Flat(-1e8f)]),
            (SourceKind.Upgrade, "upgrade.d", [Flat(0.2f)]),
        ];
        int[][] orders = [[0, 1, 2, 3], [3, 2, 1, 0], [1, 3, 0, 2], [0, 2, 1, 3]];

        var results = orders.Select(order =>
        {
            var sheet = Sheet(powerBase: 1.1f, min: -1e9f, max: 1e9f);
            foreach (var index in order)
            {
                var (kind, id, mods) = grants[index];
                _ = sheet.AddGrant(kind, ContentKey.Parse(id), mods);
            }

            return BitConverter.SingleToInt32Bits(sheet.Value(Power));
        }).ToList();

        Assert.All(results, bits => Assert.Equal(results[0], bits));
    }

    [Fact]
    public void ModifiersFor_lists_modifiers_in_summation_order()
    {
        var sheet = Sheet();
        var status = sheet.AddGrant(SourceKind.Status, Haste, [Flat(1)]);
        var item2 = sheet.AddGrant(SourceKind.Item, Sword, [Flat(2), Flat(3)]);
        var item1 = sheet.AddGrant(SourceKind.Item, FireOnHitAsItem, [Flat(4)]);

        var order = sheet.ModifiersFor(Power).Select(m => (m.Source, m.Modifier.Value)).ToList();

        // Kind (Item < Status), then ID ordinal ("item.fire" < "item.sword"), then order within the grant.
        Assert.Equal([(item1, 4f), (item2, 2f), (item2, 3f), (status, 1f)], order);
    }

    [Fact]
    public void Unknown_stats_are_rejected()
    {
        var sheet = Sheet();
        var unknown = StatId.Parse("stat.unknown");

        _ = Assert.Throws<ArgumentException>(() => sheet.Value(unknown));
        _ = Assert.Throws<ArgumentException>(() => sheet.AddGrant(SourceKind.Item, Sword, [Flat(1, unknown)]));
        Assert.Equal(0, sheet.GrantCount);
    }

    [Fact]
    public void Duplicate_definitions_are_rejected()
    {
        _ = Assert.Throws<ArgumentException>(() => new StatSheet([new StatDefinition(Power, 1, 0, 2), new StatDefinition(Power, 1, 0, 2)]));
    }

    [Fact]
    public void A_large_flat_value_clamps_to_max()
    {
        var sheet = Sheet(powerBase: 100, max: 500);

        _ = sheet.AddGrant(SourceKind.Item, Sword, [Flat(1e30f)]);

        Assert.Equal(500f, sheet.Value(Power));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Non_finite_base_values_are_rejected_by_the_constructor(float value)
    {
        StatDefinition[] definitions = [new StatDefinition(Power, 1, 0, 2)];

        _ = Assert.Throws<ArgumentException>(() => new StatSheet(definitions, new Dictionary<StatId, float> { [Power] = value }));
    }
}
