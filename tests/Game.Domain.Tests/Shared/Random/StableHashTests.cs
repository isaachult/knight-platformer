using System.Text;
using Game.Domain.Shared.Random;

namespace Game.Domain.Tests.Shared.Random;

public class StableHashTests
{
    [Fact]
    public void Goldens_belong_to_seed_format_1() => Assert.True(SeedFormatVersion.Current == 1, "goldens belong to seed format 1");

    // Golden values, also computed by an independent Python implementation of the documented algorithm.
    // A change here changes every seed: bump SeedFormatVersion.
    [Theory]
    [InlineData("", 16294208416658607535UL)]
    [InlineData("a", 9415617958454629687UL)]
    [InlineData("map", 15871354851978288926UL)]
    [InlineData("reward_rounding", 8233192915238687845UL)]
    [InlineData("räv 🐭", 10200799662967481917UL)]
    public void Is_stable(string text, ulong expected) => Assert.Equal(expected, StableHash.Of(text));

    [Fact]
    public void String_and_utf8_bytes_hash_the_same()
    {
        const string Text = "effect_pool";

        Assert.Equal(StableHash.Of(Text), StableHash.Of(Encoding.UTF8.GetBytes(Text)));
    }

    [Fact]
    public void Trailing_zero_bytes_change_the_hash() =>
        Assert.NotEqual(StableHash.Of([0x61]), StableHash.Of([0x61, 0x00]));

    [Fact]
    public void Similar_keys_differ()
    {
        string[] keys = ["map", "Map", "map ", "reward", "reward_rounding", "reward_roundinh", "12345678", "123456789"];

        Assert.Equal(keys.Length, keys.Select(StableHash.Of).Distinct().Count());
    }

    [Fact]
    public void Lone_surrogates_throw_instead_of_being_replaced()
    {
        Assert.Throws<EncoderFallbackException>(() => StableHash.Of("a\uD800"));
        Assert.Throws<EncoderFallbackException>(() => StableHash.Of("\uDC00b"));
    }
}
