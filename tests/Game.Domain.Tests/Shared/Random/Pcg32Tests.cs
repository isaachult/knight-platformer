using Game.Domain.Shared.Random;

namespace Game.Domain.Tests.Shared.Random;

public class Pcg32Tests
{
    [Fact]
    public void Matches_the_published_pcg32_demo_sequence_for_seed_42_sequence_54()
    {
        // Reference output of pcg32-demo from pcg-c-basic (https://www.pcg-random.org/).
        var generator = new Pcg32(42, 54);
        uint[] expected = [0xa15c02b7, 0x7b47f409, 0xba1d3330, 0x83d2f293, 0xbfa4784b, 0xcbed606e];

        var actual = expected.Select(_ => generator.NextUInt()).ToArray();

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Different_sequences_from_the_same_state_differ()
    {
        var a = new Pcg32(42, 54);
        var b = new Pcg32(42, 55);

        Assert.NotEqual(Enumerable.Range(0, 4).Select(_ => a.NextUInt()), Enumerable.Range(0, 4).Select(_ => b.NextUInt()));
    }
}
