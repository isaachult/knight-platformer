using Game.Domain.Shared;

namespace Game.Domain.Tests.Shared;

public class ContentKeyTests
{
    [Theory]
    [InlineData("stat.max_health", "stat")]
    [InlineData("run_effect.fire_on_hit", "run_effect")]
    [InlineData("enemy.alley_cat2", "enemy")]
    public void Parses_well_formed_ids(string text, string type)
    {
        Assert.True(ContentKey.TryParse(text, out var key));
        Assert.Equal(text, key.Value);
        Assert.Equal(type, key.Type);
        Assert.True(key.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("stat")]
    [InlineData("stat.")]
    [InlineData(".max_health")]
    [InlineData("Stat.max_health")]
    [InlineData("stat.max-health")]
    [InlineData("stat.max health")]
    [InlineData("stat.a.b")]
    [InlineData("1stat.x")]
    [InlineData("stat._x")]
    [InlineData("stat.x_")]
    [InlineData("stat_.x")]
    [InlineData("stat.a__b")]
    [InlineData("stat.max_health\n")]
    [InlineData("stat.max_health\r\n")]
    [InlineData("stat.m\u00E4x")]
    [InlineData("stat.\uFF4D\uFF41\uFF58")]
    [InlineData("stat.\u0661")]
    public void Rejects_malformed_ids_without_throwing(string? text)
    {
        Assert.False(ContentKey.TryParse(text, out var key));
        Assert.False(key.IsValid);
    }

    [Fact]
    public void Parse_throws_for_malformed_ids()
    {
        _ = Assert.Throws<FormatException>(() => ContentKey.Parse("Not An Id"));
    }

    [Fact]
    public void Default_is_invalid()
    {
        Assert.False(default(ContentKey).IsValid);
        Assert.Equal(string.Empty, default(ContentKey).Type);
    }

    [Fact]
    public void Compares_ordinally()
    {
        // Ordinal: '_' (0x5F) sorts before 'a' (0x61); culture-aware comparison would differ.
        Assert.True(ContentKey.Compare(ContentKey.Parse("stat.a_b"), ContentKey.Parse("stat.ab")) < 0);
        Assert.True(ContentKey.Compare(ContentKey.Parse("stat.b"), ContentKey.Parse("stat.a")) > 0);
        Assert.Equal(0, ContentKey.Compare(ContentKey.Parse("stat.a"), ContentKey.Parse("stat.a")));
    }

    [Fact]
    public void Segments_are_at_most_64_characters()
    {
        var longest = new string('a', ContentKey.MaxSegmentLength);

        Assert.True(ContentKey.TryParse($"{longest}.{longest}", out _));
        Assert.False(ContentKey.TryParse($"{longest}a.x", out _));
        Assert.False(ContentKey.TryParse($"stat.{longest}a", out _));
    }

    [Theory]
    [InlineData("stat.max_health", "max_health")]
    [InlineData("run_effect.fire_on_hit", "fire_on_hit")]
    [InlineData("enemy.a", "a")]
    public void Name_is_the_part_after_the_dot(string text, string name)
    {
        Assert.Equal(name, ContentKey.Parse(text).Name);
    }

    [Fact]
    public void Name_of_default_is_empty()
    {
        Assert.Equal(string.Empty, default(ContentKey).Name);
    }
}
