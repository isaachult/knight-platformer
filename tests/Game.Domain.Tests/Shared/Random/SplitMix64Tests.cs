using Game.Domain.Shared.Random;

namespace Game.Domain.Tests.Shared.Random;

public class SplitMix64Tests
{
    [Fact]
    public void Matches_the_reference_sequence_for_seed_1234567()
    {
        // Same values as Vigna's splitmix64.c and Java's SplittableRandom for this seed.
        ulong[] expected = [6457827717110365317, 3203168211198807973, 9817491932198370423, 4593380528125082431, 16408922859458223821];
        var state = 1234567UL;

        var actual = expected.Select(_ => SplitMix64.Next(ref state)).ToArray();

        Assert.Equal(expected, actual);
    }
}
