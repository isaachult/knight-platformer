using Game.Domain.Shared.Random;

namespace Game.Domain.Tests.Shared.Random;

public class ShuffleTests
{
    private static readonly RunSeed Seed = new(0x0123456789ABCDEF);

    [Fact]
    public void Goldens_belong_to_seed_format_1() => Assert.True(SeedFormatVersion.Current == 1, "goldens belong to seed format 1");

    [Fact]
    public void Shuffle_is_golden_for_a_fixed_seed()
    {
        // Also computed by the independent Python implementation (Fisher–Yates from the last index).
        var items = Enumerable.Range(0, 10).ToList();

        Rng.For(Seed, "test.shuffle").Shuffle(items);

        Assert.Equal([2, 9, 1, 4, 0, 7, 5, 6, 3, 8], items);
    }

    [Fact]
    public void Shuffle_is_a_permutation_and_reproducible()
    {
        var first = Enumerable.Range(0, 100).ToArray();
        var second = Enumerable.Range(0, 100).ToArray();

        Rng.For(Seed, "test.shuffle_perm").Shuffle(first);
        Rng.For(Seed, "test.shuffle_perm").Shuffle(second);

        Assert.Equal(first, second);
        Assert.Equal(Enumerable.Range(0, 100), first.Order());
        Assert.NotEqual(Enumerable.Range(0, 100), first);
    }

    [Fact]
    public void Shuffle_handles_empty_and_single_lists()
    {
        var rng = Rng.For(Seed, "test.shuffle_small");
        var empty = new List<int>();
        var single = new List<int> { 42 };

        rng.Shuffle(empty);
        rng.Shuffle(single);

        Assert.Empty(empty);
        Assert.Equal([42], single);
    }
}
