using Game.Domain.Shared.Stats;

namespace Game.Domain.Tests.Shared.Stats;

public class QuantityRoundingTests
{
    [Theory]
    [InlineData(2.5f, 3)]
    [InlineData(3.5f, 4)]
    [InlineData(-2.5f, -3)]
    [InlineData(2.4f, 2)]
    [InlineData(2.6f, 3)]
    [InlineData(-2.4f, -2)]
    [InlineData(0f, 0)]
    [InlineData(0.5f, 1)]
    public void Rounds_halves_away_from_zero(float value, int expected)
    {
        Assert.Equal(expected, QuantityRounding.RoundToInt(value));
    }

    [Fact]
    public void Rejects_non_finite_and_out_of_range_values()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => QuantityRounding.RoundToInt(float.NaN));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => QuantityRounding.RoundToInt(float.NegativeInfinity));
        _ = Assert.Throws<OverflowException>(() => QuantityRounding.RoundToInt(3e9f));
    }
}
