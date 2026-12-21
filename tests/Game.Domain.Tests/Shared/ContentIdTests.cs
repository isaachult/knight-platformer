using Game.Domain.Shared;
using Game.Domain.Tests.Content;

namespace Game.Domain.Tests.Shared;

public class ContentIdTests
{
    [Fact]
    public void TryParse_accepts_an_id_with_the_types_prefix()
    {
        Assert.True(ContentId<TestItem>.TryParse("item.apple", out var id));
        Assert.Equal("item.apple", id.ToString());
        Assert.True(id.IsValid);
    }

    [Fact]
    public void TryParse_rejects_another_types_prefix()
    {
        Assert.False(ContentId<TestItem>.TryParse("part.apple", out var id));
        Assert.False(id.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("item")]
    [InlineData("Item.a")]
    [InlineData("item.")]
    [InlineData(".a")]
    [InlineData("item.a.b")]
    [InlineData("item.a__b")]
    public void TryParse_rejects_malformed_text_without_throwing(string? text)
    {
        Assert.False(ContentId<TestItem>.TryParse(text, out var id));
        Assert.Equal(default, id);
    }

    [Fact]
    public void Default_is_invalid()
    {
        Assert.False(default(ContentId<TestItem>).IsValid);
        Assert.Equal(string.Empty, default(ContentId<TestItem>).ToString());
    }

    [Fact]
    public void Parse_throws_FormatException_for_invalid_text()
    {
        Assert.Throws<FormatException>(() => ContentId<TestItem>.Parse("part.apple"));
        Assert.Throws<FormatException>(() => ContentId<TestItem>.Parse("nonsense"));
    }

    [Fact]
    public void TryFrom_round_trips_a_content_key()
    {
        var key = ContentKey.Parse("item.apple");

        Assert.True(ContentId<TestItem>.TryFrom(key, out var id));
        Assert.Equal(key, id.Key);
        Assert.False(ContentId<TestPart>.TryFrom(key, out _));
        Assert.False(ContentId<TestItem>.TryFrom(default, out _));
    }

    [Fact]
    public void Compare_is_ordinal()
    {
        var upperDigit = ContentId<TestItem>.Parse("item.a1");
        var lower = ContentId<TestItem>.Parse("item.a_b");
        var letter = ContentId<TestItem>.Parse("item.ab");

        // '1' (0x31) < '_' (0x5F) < 'b' (0x62)
        Assert.True(ContentId<TestItem>.Compare(upperDigit, lower) < 0);
        Assert.True(ContentId<TestItem>.Compare(lower, letter) < 0);
        Assert.True(ContentId<TestItem>.Compare(default, upperDigit) < 0);
        Assert.Equal(0, ContentId<TestItem>.Compare(letter, letter));
    }

    [Fact]
    public void ToString_is_the_id()
    {
        Assert.Equal("item.apple", ContentId<TestItem>.Parse("item.apple").ToString());
    }
}
