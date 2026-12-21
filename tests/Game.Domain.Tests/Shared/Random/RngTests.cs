using Game.Domain.Shared.Random;

namespace Game.Domain.Tests.Shared.Random;

public class RngTests
{
    private static readonly RunSeed Seed = new(0x0123456789ABCDEF);

    private static uint[] Draw(Rng rng, int count) => Enumerable.Range(0, count).Select(_ => rng.NextUInt()).ToArray();

    [Fact]
    public void Goldens_belong_to_seed_format_1() => Assert.True(SeedFormatVersion.Current == 1, "goldens belong to seed format 1");

    // Golden values, also computed by an independent Python implementation of the derivation
    // (SplitMix64 + StableHash + PCG32). A change here changes every seed: bump SeedFormatVersion.
    [Fact]
    public void Key_only_stream_is_golden() =>
        Assert.Equal([3095387712u, 831904729u, 1892592070u, 4074047272u, 153189088u], Draw(Rng.For(Seed, RngStreams.Map), 5));

    [Fact]
    public void Discriminated_stream_is_golden()
    {
        Assert.Equal([265857270u, 2391758333u, 1725624113u, 984727067u, 3139317927u], Draw(Rng.For(Seed, RngStreams.Reward, 7), 5));
        Assert.Equal([4184607878u, 509323025u, 1204988607u], Draw(Rng.For(Seed, RngStreams.Reward, -1), 3));
    }

    [Fact]
    public void NextULong_is_golden()
    {
        var rng = Rng.For(Seed, "test.ulong");

        Assert.Equal([2776316935904402826UL, 8423103147978044628UL], [rng.NextULong(), rng.NextULong()]);
    }

    [Fact]
    public void NextULong_is_high_word_then_low_word()
    {
        var words = Rng.For(Seed, "test.ulong_words");
        var longs = Rng.For(Seed, "test.ulong_words");

        ulong high = words.NextUInt();
        ulong low = words.NextUInt();

        Assert.Equal((high << 32) | low, longs.NextULong());
    }

    [Fact]
    public void NextInt_is_golden()
    {
        var rng = Rng.For(Seed, "test.nextint");

        Assert.Equal([0, 3, 1, 0, 5, 1, 4, 5, 3, 3], Enumerable.Range(0, 10).Select(_ => rng.NextInt(6)));
    }

    [Fact]
    public void NextInt_rejection_path_is_golden()
    {
        // The range is 3 * 2^30, so about a quarter of first draws fall in the rejected zone. Goldens and the
        // draw count (23 draws for 20 values) come from the Python implementation.
        const int Min = int.MinValue;
        const int Max = 1 << 30; // int.MinValue + 3 * 2^30
        var rng = Rng.For(Seed, "test.rejection");
        var twin = Rng.For(Seed, "test.rejection");

        var values = Enumerable.Range(0, 20).Select(_ => rng.NextInt(Min, Max)).ToArray();

        Assert.Equal(
            [-1854751877, -1541331586, 1047558930, -1957024642, 855435989, 819661074, 312045092, -1488826081, -2080372057, -477114045,
             -1841665986, -1387049342, -544934969, -466391330, 835314256, 583040406, -1878417050, 1060249655, -1370917051, -323761530],
            values);
        _ = Draw(twin, 23);
        Assert.Equal(twin.NextUInt(), rng.NextUInt());
    }

    [Fact]
    public void Two_discriminator_stream_is_golden()
    {
        Assert.Equal([1950845619u, 3578231113u, 798189523u, 1406915587u, 464578731u], Draw(Rng.For(Seed, RngStreams.Reward, 2, 7), 5));
        Assert.Equal([669221656u, 2583449538u, 3414835422u], Draw(Rng.For(Seed, RngStreams.Reward, 7, 2), 3));
        Assert.Equal([2997789367u, 341086442u, 3746318649u], Draw(Rng.For(Seed, RngStreams.Reward, -1, int.MinValue), 3));
    }

    [Fact]
    public void Two_discriminator_streams_do_not_collide_with_other_overloads_or_each_other()
    {
        Rng[] streams =
        [
            Rng.For(Seed, RngStreams.Reward),
            Rng.For(Seed, RngStreams.Reward, 0),
            Rng.For(Seed, RngStreams.Reward, 2),
            Rng.For(Seed, RngStreams.Reward, 7),
            Rng.For(Seed, RngStreams.Reward, 0, 0),
            Rng.For(Seed, RngStreams.Reward, 0, 2),
            Rng.For(Seed, RngStreams.Reward, 2, 0),
            Rng.For(Seed, RngStreams.Reward, 2, 7),
            Rng.For(Seed, RngStreams.Reward, 7, 2),
            Rng.For(Seed, RngStreams.Reward, 0, 7),
            Rng.For(Seed, RngStreams.Reward, 1, -1),
            Rng.For(Seed, RngStreams.Reward, -1, 1),
            Rng.For(Seed, RngStreams.Reward, -1, -1),
            Rng.For(Seed, RngStreams.Reward, int.MinValue, int.MaxValue),
            Rng.For(Seed, RngStreams.Reward, int.MaxValue, int.MinValue),
            Rng.For(Seed, RngStreams.RewardRounding, 2, 7),
        ];

        var sequences = streams.Select(rng => string.Join(',', Draw(rng, 8))).ToList();

        Assert.Equal(sequences.Count, sequences.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Same_inputs_give_the_same_sequence()
    {
        Assert.Equal(Draw(Rng.For(Seed, RngStreams.Map), 50), Draw(Rng.For(Seed, RngStreams.Map), 50));
        Assert.Equal(Draw(Rng.For(Seed, RngStreams.Reward, 3), 50), Draw(Rng.For(new RunSeed(0x0123456789ABCDEF), RngStreams.Reward, 3), 50));
    }

    [Fact]
    public void Different_keys_seeds_and_discriminators_give_different_sequences()
    {
        Rng[] streams =
        [
            Rng.For(Seed, RngStreams.Map),
            Rng.For(Seed, RngStreams.Combat),
            Rng.For(Seed, RngStreams.Reward),
            Rng.For(Seed, RngStreams.Reward, 0),
            Rng.For(Seed, RngStreams.Reward, 1),
            Rng.For(Seed, RngStreams.Reward, -1),
            Rng.For(Seed, RngStreams.RewardRounding, 0),
            Rng.For(Seed, RngStreams.EffectPool, 0),
            Rng.For(new RunSeed(Seed.Value + 1), RngStreams.Map),
            Rng.For(new RunSeed(0), RngStreams.Map),
        ];

        var sequences = streams.Select(rng => string.Join(',', Draw(rng, 8))).ToList();

        Assert.Equal(sequences.Count, sequences.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Drawing_from_one_stream_does_not_affect_another()
    {
        var untouched = Draw(Rng.For(Seed, RngStreams.Reward, 7), 10);

        var map = Rng.For(Seed, RngStreams.Map);
        _ = Draw(map, 1000);
        var reward = Rng.For(Seed, RngStreams.Reward, 7);
        _ = Draw(map, 1000);

        Assert.Equal(untouched, Draw(reward, 10));
    }

    [Fact]
    public void Stream_keys_are_validated()
    {
        Assert.Throws<ArgumentException>(() => Rng.For(Seed, ""));
        Assert.Throws<ArgumentNullException>(() => Rng.For(Seed, null!, 1));
        Assert.Throws<ArgumentException>(() => Rng.For(Seed, "", 1, 2));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(7)]
    [InlineData(int.MaxValue)]
    public void NextInt_stays_within_bound(int bound)
    {
        var rng = Rng.For(Seed, "test.bounds");
        for (var i = 0; i < 10_000; i++)
        {
            var value = rng.NextInt(bound);
            Assert.InRange(value, 0, bound - 1);
        }
    }

    [Theory]
    [InlineData(-3, 4)]
    [InlineData(10, 11)]
    [InlineData(int.MinValue, int.MaxValue)]
    [InlineData(int.MinValue, int.MinValue + 2)]
    public void NextInt_range_stays_within_range(int min, int maxExclusive)
    {
        var rng = Rng.For(Seed, "test.range");
        for (var i = 0; i < 10_000; i++)
        {
            var value = rng.NextInt(min, maxExclusive);
            Assert.InRange(value, min, maxExclusive - 1);
        }
    }

    [Fact]
    public void NextInt_range_reaches_both_ends()
    {
        var rng = Rng.For(Seed, "test.range_ends");
        var seen = Enumerable.Range(0, 1000).Select(_ => rng.NextInt(-2, 3)).ToHashSet();

        Assert.Equal([-2, -1, 0, 1, 2], seen.Order());
    }

    [Fact]
    public void NextInt_rejects_invalid_bounds()
    {
        var rng = Rng.For(Seed, "test.invalid");

        Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextInt(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextInt(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextInt(5, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextInt(5, 4));
    }

    [Fact]
    public void NextInt_is_roughly_uniform()
    {
        // Deterministic chi-square check: 10 buckets, 100 000 draws. With 9 degrees of freedom the
        // statistic is below 27.9 with 99.9% probability for a uniform source; the seed is fixed,
        // so this either always passes or always fails.
        const int Buckets = 10;
        const int Draws = 100_000;
        var rng = Rng.For(Seed, "test.uniformity");
        var counts = new int[Buckets];
        for (var i = 0; i < Draws; i++)
        {
            counts[rng.NextInt(Buckets)]++;
        }

        const double Expected = (double)Draws / Buckets;
        var chiSquare = counts.Sum(count => (count - Expected) * (count - Expected) / Expected);

        Assert.True(chiSquare < 27.9, $"chi-square {chiSquare} for counts [{string.Join(", ", counts)}]");
    }

    [Fact]
    public void NextChance_hits_the_extremes_and_roughly_the_ratio()
    {
        var rng = Rng.For(Seed, "test.chance");

        Assert.All(Enumerable.Range(0, 1000), _ => Assert.False(rng.NextChance(0, 5)));
        Assert.All(Enumerable.Range(0, 1000), _ => Assert.True(rng.NextChance(5, 5)));
        var hits = Enumerable.Range(0, 10_000).Count(_ => rng.NextChance(1, 4));
        Assert.InRange(hits, 2300, 2700);
    }

    [Fact]
    public void NextChance_always_consumes_one_roll()
    {
        var a = Rng.For(Seed, "test.chance_draws");
        var b = Rng.For(Seed, "test.chance_draws");

        _ = a.NextChance(0, 100);
        _ = b.NextChance(100, 100);

        Assert.Equal(a.NextUInt(), b.NextUInt());
    }

    [Fact]
    public void NextChance_rejects_invalid_odds()
    {
        var rng = Rng.For(Seed, "test.chance_invalid");

        Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextChance(1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextChance(-1, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextChance(5, 4));
    }

    [Fact]
    public void Stream_keys_match_decision_0008()
    {
        Assert.Equal("map", RngStreams.Map);
        Assert.Equal("reward", RngStreams.Reward);
        Assert.Equal("effect_pool", RngStreams.EffectPool);
        Assert.Equal("reward_rounding", RngStreams.RewardRounding);
        Assert.Equal("combat", RngStreams.Combat);
    }

    [Fact]
    public void RoundProbabilistically_is_golden()
    {
        var rng = Rng.For(Seed, "test.rounding");
        int[] inputs = [2400, 2400, 2400, 2400, -2400, -2400, -2400, 2000, 0, -1, 999, 1000, -1000];

        var results = inputs.Select(rng.RoundProbabilistically).ToArray();

        Assert.Equal([3, 2, 2, 2, -2, -2, -3, 2, 0, 0, 1, 1, -1], results);
        // One NextInt(1000) per call, whole numbers included.
        Assert.Equal(2890256304u, rng.NextUInt());
    }

    [Fact]
    public void RoundProbabilistically_is_exact_for_whole_numbers_and_roughly_unbiased()
    {
        var rng = Rng.For(Seed, "test.rounding_ratio");

        Assert.All(Enumerable.Range(0, 500), _ => Assert.Equal(3, rng.RoundProbabilistically(3000)));
        Assert.All(Enumerable.Range(0, 500), _ => Assert.Equal(-3, rng.RoundProbabilistically(-3000)));
        var sum = Enumerable.Range(0, 10_000).Sum(_ => rng.RoundProbabilistically(2400));
        Assert.InRange(sum, 23_600, 24_400);
        Assert.InRange(rng.RoundProbabilistically(int.MinValue), -2147484, -2147483);
        Assert.InRange(rng.RoundProbabilistically(int.MaxValue), 2147483, 2147484);
    }
}
