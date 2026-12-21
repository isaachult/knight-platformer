using Game.Domain.Shared.Random;

namespace Game.Domain.Tests.Shared.Random;

public class WeightedPickTests
{
    private static readonly RunSeed Seed = new(0x0123456789ABCDEF);

    private static readonly WeightedEntry<string>[] Entries =
    [
        new("a", 1, "a"),
        new("b", 0, "b"),
        new("c", 3, "c"),
        new("d", 6, "d"),
    ];

    [Fact]
    public void Goldens_belong_to_seed_format_1() => Assert.True(SeedFormatVersion.Current == 1, "goldens belong to seed format 1");

    [Fact]
    public void Picks_are_golden_for_a_fixed_seed()
    {
        // Also computed by the independent Python implementation (one NextInt(total) per pick).
        var rng = Rng.For(Seed, "test.weighted");

        var picks = Enumerable.Range(0, 10).Select(_ => rng.PickWeighted(Entries));

        Assert.Equal(["d", "d", "d", "c", "d", "c", "c", "c", "d", "d"], picks);
    }

    [Fact]
    public void Picks_follow_the_weights_and_never_pick_zero_weight()
    {
        var rng = Rng.For(Seed, "test.weighted_ratio");
        var counts = Enumerable.Range(0, 10_000)
            .Select(_ => rng.PickWeighted(Entries))
            .GroupBy(id => id, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

        Assert.False(counts.ContainsKey("b"));
        Assert.InRange(counts["a"], 850, 1150);
        Assert.InRange(counts["c"], 2700, 3300);
        Assert.InRange(counts["d"], 5700, 6300);
    }

    [Fact]
    public void A_single_positive_weight_is_always_picked()
    {
        var rng = Rng.For(Seed, "test.weighted_single");
        WeightedEntry<int>[] entries = [new("x", 0, 1), new("y", 5, 2), new("z", 0, 3)];

        Assert.All(Enumerable.Range(0, 200), _ => Assert.Equal(2, rng.PickWeighted(entries)));
    }

    [Fact]
    public void Rejects_negative_weights()
    {
        var rng = Rng.For(Seed, "test.weighted_invalid");

        Assert.Throws<ArgumentException>(() => rng.PickWeighted<int>([new("a", 1, 1), new("b", -1, 2)]));
    }

    [Fact]
    public void Rejects_entries_not_sorted_by_ordinal_id()
    {
        var rng = Rng.For(Seed, "test.weighted_invalid");

        Assert.Throws<ArgumentException>(() => rng.PickWeighted<int>([new("b", 1, 1), new("a", 1, 2)]));
        Assert.Throws<ArgumentException>(() => rng.PickWeighted<int>([new("a", 1, 1), new("a", 1, 2)]));
        // Ordinal, not culture: "B" (0x42) sorts before "a" (0x61), so this order is wrong.
        Assert.Throws<ArgumentException>(() => rng.PickWeighted<int>([new("a", 1, 1), new("B", 1, 2)]));
        Assert.Equal(1, rng.PickWeighted<int>([new("B", 1, 1), new("a", 0, 2)]));
    }

    [Fact]
    public void Rejects_empty_and_all_zero_entries()
    {
        var rng = Rng.For(Seed, "test.weighted_invalid");

        Assert.Throws<ArgumentException>(() => rng.PickWeighted<int>([]));
        Assert.Throws<InvalidOperationException>(() => rng.PickWeighted<int>([new("a", 0, 1), new("b", 0, 2)]));
    }

    [Fact]
    public void Rejects_a_total_weight_that_overflows()
    {
        var rng = Rng.For(Seed, "test.weighted_invalid");

        Assert.Throws<ArgumentException>(() => rng.PickWeighted<int>([new("a", int.MaxValue, 1), new("b", 1, 2)]));
        Assert.Equal(1, rng.PickWeighted<int>([new("a", int.MaxValue, 1), new("b", 0, 2)]));
    }

    [Fact]
    public void Rejects_empty_ids()
    {
        var rng = Rng.For(Seed, "test.weighted_invalid");

        Assert.Throws<ArgumentException>(() => rng.PickWeighted<int>([new("", 1, 1), new("a", 1, 2)]));
        Assert.ThrowsAny<ArgumentException>(() => rng.PickWeighted<int>([new(null!, 1, 1), new("a", 1, 2)]));
        Assert.Throws<ArgumentException>(() => rng.PickWeightedDistinct<int>([new("", 1, 1), new("a", 1, 2)], 1));
    }

    [Fact]
    public void Distinct_picks_are_golden_for_a_fixed_seed()
    {
        // Also computed by the independent Python implementation (one NextInt(remaining total) per pick,
        // each pick removed). The next draw afterwards pins the number of draws consumed.
        (int Count, string[] Picks, uint Next)[] cases =
        [
            (0, [], 1715083648u),
            (1, ["c"], 3262814330u),
            (2, ["c", "d"], 1863817425u),
            (3, ["c", "d", "a"], 1079535201u),
        ];

        foreach (var (count, expected, next) in cases)
        {
            var rng = Rng.For(Seed, "test.distinct");

            Assert.Equal(expected, rng.PickWeightedDistinct(Entries, count));
            Assert.Equal(next, rng.NextUInt());
        }
    }

    [Fact]
    public void Distinct_picks_never_repeat_or_pick_zero_weight()
    {
        var rng = Rng.For(Seed, "test.distinct_many");

        for (var i = 0; i < 200; i++)
        {
            var picks = rng.PickWeightedDistinct(Entries, 3);

            Assert.Equal(3, picks.Distinct().Count());
            Assert.DoesNotContain("b", picks);
        }
    }

    [Fact]
    public void Distinct_first_pick_follows_the_weights()
    {
        var rng = Rng.For(Seed, "test.distinct_ratio");
        var counts = Enumerable.Range(0, 10_000)
            .Select(_ => rng.PickWeightedDistinct(Entries, 1)[0])
            .GroupBy(id => id, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

        Assert.InRange(counts["a"], 850, 1150);
        Assert.InRange(counts["c"], 2700, 3300);
        Assert.InRange(counts["d"], 5700, 6300);
    }

    [Fact]
    public void Distinct_rejects_too_many_or_negative_counts_and_bad_entries()
    {
        var rng = Rng.For(Seed, "test.distinct_invalid");

        Assert.Throws<ArgumentOutOfRangeException>(() => rng.PickWeightedDistinct(Entries, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => rng.PickWeightedDistinct(Entries, -1));
        Assert.Throws<ArgumentException>(() => rng.PickWeightedDistinct<int>([], 0));
        Assert.Throws<ArgumentException>(() => rng.PickWeightedDistinct<int>([new("b", 1, 1), new("a", 1, 2)], 1));
        Assert.Throws<ArgumentException>(() => rng.PickWeightedDistinct<int>([new("a", -1, 1)], 0));
        Assert.Throws<ArgumentException>(() => rng.PickWeightedDistinct<int>([new("a", int.MaxValue, 1), new("b", 1, 2)], 1));
    }
}
