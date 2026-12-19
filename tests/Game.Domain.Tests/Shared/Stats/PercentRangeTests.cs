using Game.Domain.Shared.Stats;
using static Game.Domain.Tests.Shared.Stats.StatTestData;

namespace Game.Domain.Tests.Shared.Stats;

public class PercentRangeTests
{
    [Theory]
    [InlineData(-1f)]
    [InlineData(0f)]
    [InlineData(0.25f)]
    [InlineData(10f)]
    public void Default_range_accepts_percents_from_minus_one_to_ten(float value)
    {
        PercentRange.Default.Validate(PercentAdd(value));
        PercentRange.Default.Validate(PercentMult(value));
    }

    [Theory]
    [InlineData(-1.01f)]
    [InlineData(10.5f)]
    [InlineData(25f)]
    public void Default_range_rejects_percents_outside_it(float value)
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => PercentRange.Default.Validate(PercentAdd(value)));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => PercentRange.Default.Validate(PercentMult(value)));
    }

    [Fact]
    public void Flat_values_are_not_limited_by_the_percent_range()
    {
        PercentRange.Default.Validate(Flat(250f));
        PercentRange.Default.Validate(Flat(-250f));
    }

    [Fact]
    public void Non_finite_values_and_invalid_stats_are_rejected()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => PercentRange.Default.Validate(Flat(float.NaN)));
        _ = Assert.Throws<ArgumentException>(() => PercentRange.Default.Validate(new Modifier(default, ModifierOp.Flat, 1)));
    }

    [Fact]
    public void The_range_is_configurable_and_the_sheet_enforces_it()
    {
        var narrow = new PercentRange(-0.5f, 0.5f);
        var sheet = Sheet(percentRange: narrow);

        _ = sheet.AddGrant(SourceKind.Item, Sword, [PercentAdd(0.5f)]);
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => sheet.AddGrant(SourceKind.Item, Sword, [PercentAdd(0.75f)]));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => Sheet().AddGrant(SourceKind.Item, Sword, [PercentAdd(11f)]));
    }

    [Fact]
    public void Error_message_uses_invariant_formatting()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => PercentRange.Default.Validate(PercentAdd(-1.5f)));

        Assert.Contains("-1.5 is outside the percent range [-1, 10]", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(float.NaN, 1f)]
    [InlineData(-1f, float.NaN)]
    [InlineData(float.NegativeInfinity, 1f)]
    [InlineData(-1f, float.PositiveInfinity)]
    [InlineData(0.1f, 1f)]
    [InlineData(-1f, -0.1f)]
    public void The_constructor_rejects_invalid_ranges(float min, float max) =>
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new PercentRange(min, max));
}
