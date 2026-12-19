using System.Globalization;
using Game.Domain.Shared.Random;

namespace Game.Domain.Tests.Shared.Random;

public sealed class RunSeedTests : IDisposable
{
    private readonly CultureInfo _originalCulture = CultureInfo.CurrentCulture;

    // Swedish uses U+2212 for minus and a comma decimal separator: formatting must not depend on it.
    public RunSeedTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("sv-SE");

    public void Dispose() => CultureInfo.CurrentCulture = _originalCulture;

    [Theory]
    [InlineData(0UL, "0000000000000000")]
    [InlineData(0xDEADBEEFUL, "00000000DEADBEEF")]
    [InlineData(ulong.MaxValue, "FFFFFFFFFFFFFFFF")]
    [InlineData(0x0123456789ABCDEFUL, "0123456789ABCDEF")]
    public void Formats_as_16_upper_case_hex_digits(ulong value, string expected) =>
        Assert.Equal(expected, new RunSeed(value).ToString());

    [Theory]
    [InlineData(0UL)]
    [InlineData(1UL)]
    [InlineData(0x8000000000000000UL)]
    [InlineData(ulong.MaxValue)]
    [InlineData(0x0123456789ABCDEFUL)]
    public void Round_trips(ulong value)
    {
        var seed = new RunSeed(value);

        Assert.True(RunSeed.TryParse(seed.ToString(), out var parsed));
        Assert.Equal(seed, parsed);
    }

    [Theory]
    [InlineData("deadbeef", 0xDEADBEEFUL)]
    [InlineData("DeadBeef", 0xDEADBEEFUL)]
    [InlineData("  0f\t", 0xFUL)]
    [InlineData("0", 0UL)]
    [InlineData(" \t\r\n\v\f1F \f", 0x1FUL)]
    public void Parses_short_and_mixed_case_input(string text, ulong expected)
    {
        Assert.True(RunSeed.TryParse(text, out var seed));
        Assert.Equal(expected, seed.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("0x1F")]
    [InlineData("-1")]
    [InlineData("\u22121")]
    [InlineData("+1")]
    [InlineData("12 34")]
    [InlineData("1_000")]
    [InlineData("GHIJ")]
    [InlineData("1.5")]
    [InlineData("1,5")]
    [InlineData("10000000000000000")]
    [InlineData("FFFFFFFFFFFFFFFFF")]
    [InlineData("０１")]
    [InlineData("\u00A01F")]
    [InlineData("1F\u00A0")]
    [InlineData("\u30001F")]
    [InlineData("1F\u3000")]
    [InlineData("1F\0")]
    [InlineData("\01F")]
    public void Rejects_malformed_input_without_throwing(string? text)
    {
        Assert.False(RunSeed.TryParse(text, out var seed));
        Assert.Equal(default, seed);
    }
}
