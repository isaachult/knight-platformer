using System.Globalization;

namespace Game.Domain.Shared.Random;

/// <summary>
/// A seeded random stream (decision 0008). Get one with <see cref="For(RunSeed, string)"/> or an overload
/// with discriminators: every purpose (and map node) gets its own independent stream,
/// so adding a roll in one place never shifts results elsewhere. Not thread-safe; not cryptographic.
/// </summary>
/// <remarks>
/// Every method draws a fixed, documented number of values for given arguments (except the rare
/// rejection loop in <see cref="NextInt(int)"/>), so call sites stay reproducible. There is no float
/// API on purpose: weighted and chance rolls use integers.
/// </remarks>
public sealed class Rng
{
    // Tags keep the discriminator arities apart: "key + one int" and "key + two ints" streams start
    // from differently tagged values, so they don't line up with each other or with the key-only stream.
    private const ulong DiscriminatorTag = 0xD1B54A32D192ED03UL;
    private const ulong DiscriminatorPairTag = 0x8CB92BA72F3D8DD7UL;

    // Fixed-point scale of RoundProbabilistically: amounts are given in thousandths.
    private const int ThousandthsPerUnit = 1000;

    // TODO: snapshot/restore of the generator state once mid-run saves are decided (architecture.md,
    // "Open questions: Mid-run saves"; 0008 requires stream state to be serialisable). The state is the
    // two numbers in Pcg32.
    private readonly Pcg32 _generator;

    private Rng(ulong derivedSeed)
    {
        var splitMixState = derivedSeed;
        var initState = SplitMix64.Next(ref splitMixState);
        var initSequence = SplitMix64.Next(ref splitMixState);
        _generator = new Pcg32(initState, initSequence);
    }

    /// <summary>The stream for <paramref name="key"/> (see <see cref="RngStreams"/>), e.g. <c>Rng.For(seed, RngStreams.Map)</c>.</summary>
    public static Rng For(RunSeed runSeed, string key) => new(DeriveKeyed(runSeed, key));

    /// <summary>
    /// The stream for <paramref name="key"/> and one <paramref name="discriminator"/>. Different
    /// discriminators always give different derived seeds (the derivation is a bijection of the
    /// discriminator for a given seed and key).
    /// </summary>
    public static Rng For(RunSeed runSeed, string key, int discriminator)
    {
        var tagged = unchecked((ulong)(long)discriminator) ^ DiscriminatorTag;
        return new(MixIn(DeriveKeyed(runSeed, key), tagged));
    }

    /// <summary>
    /// The stream for <paramref name="key"/> and two discriminators, e.g. a map node:
    /// <c>Rng.For(seed, RngStreams.Reward, mapIndex, nodeId)</c> (see <see cref="RngStreams"/>).
    /// Different pairs always give different derived seeds: both 32-bit values are packed into one
    /// 64-bit value without loss, and every later step is a bijection.
    /// </summary>
    /// <remarks>
    /// Streams with a different number of discriminators are separated by tags, not by construction:
    /// the pair space alone fills all 2^64 derived seeds, so a cross-arity collision can't be ruled out,
    /// only made a coincidence. Use one arity per key (as <see cref="RngStreams"/> documents).
    /// </remarks>
    public static Rng For(RunSeed runSeed, string key, int discriminator1, int discriminator2)
    {
        var packed = unchecked(((ulong)(uint)discriminator1 << 32) | (uint)discriminator2);
        return new(MixIn(DeriveKeyed(runSeed, key), packed ^ DiscriminatorPairTag));
    }

    /// <summary>The next 32 uniformly distributed bits. One draw.</summary>
    public uint NextUInt() => _generator.NextUInt();

    /// <summary>The next 64 uniformly distributed bits: high word first, then low word. Two draws.</summary>
    public ulong NextULong()
    {
        ulong high = _generator.NextUInt();
        return (high << 32) | _generator.NextUInt();
    }

    /// <summary>Uniform integer in [0, <paramref name="exclusiveBound"/>). Unbiased (Lemire's method).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="exclusiveBound"/> is not positive.</exception>
    public int NextInt(int exclusiveBound)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(exclusiveBound);
        return (int)NextBelow((uint)exclusiveBound);
    }

    /// <summary>Uniform integer in [<paramref name="min"/>, <paramref name="maxExclusive"/>). Unbiased.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxExclusive"/> is not above <paramref name="min"/>.</exception>
    public int NextInt(int min, int maxExclusive)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(maxExclusive, min);
        var range = (uint)((long)maxExclusive - min);
        return (int)(min + NextBelow(range));
    }

    /// <summary>
    /// <see langword="true"/> with probability <paramref name="numerator"/> / <paramref name="denominator"/>.
    /// Always consumes the same draws as <c>NextInt(denominator)</c>, even for 0 or certain chances,
    /// so changing a chance never shifts later rolls on the stream.
    /// </summary>
    public bool NextChance(int numerator, int denominator)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(denominator);
        ArgumentOutOfRangeException.ThrowIfNegative(numerator);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(numerator, denominator);
        return NextInt(denominator) < numerator;
    }

    /// <summary>
    /// Rounds <paramref name="thousandths"/> / 1000 to a neighbouring integer so the expected result is
    /// exact: 2400 (2.4) gives 3 with chance 400/1000, otherwise 2; -2400 gives -2 with chance 600/1000,
    /// otherwise -3. Always one <c>NextInt(1000)</c> draw, even for whole numbers. Draw from the
    /// <see cref="RngStreams.RewardRounding"/> stream for reward amounts.
    /// </summary>
    public int RoundProbabilistically(int thousandths)
    {
        var whole = Math.DivRem(thousandths, ThousandthsPerUnit, out var fraction);
        if (fraction < 0)
        {
            whole--;
            fraction += ThousandthsPerUnit;
        }

        return NextInt(ThousandthsPerUnit) < fraction ? whole + 1 : whole;
    }

    /// <summary>
    /// Picks one entry with probability weight / total weight, using one <c>NextInt(total)</c> roll.
    /// Entries with weight 0 are never picked.
    /// </summary>
    /// <param name="entries">
    /// Candidates sorted by <see cref="WeightedEntry{T}.Id"/> with <see cref="StringComparer.Ordinal"/>,
    /// IDs unique and non-empty (decision 0008: seeded code only rolls over ID-sorted collections).
    /// Checked on every call.
    /// </param>
    /// <exception cref="ArgumentException">
    /// Empty, an empty ID, not strictly sorted by ID, a negative weight, or a total weight above
    /// <see cref="int.MaxValue"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">Every weight is zero, so nothing can be picked.</exception>
    public T PickWeighted<T>(IReadOnlyList<WeightedEntry<T>> entries)
    {
        var (total, _) = ValidateWeighted(entries);
        if (total == 0)
        {
            throw new InvalidOperationException("Every entry has weight 0, so none can be picked.");
        }

        var roll = NextInt(total);
        for (var i = 0; i < entries.Count; i++)
        {
            roll -= entries[i].Weight;
            if (roll < 0)
            {
                return entries[i].Value;
            }
        }

        throw new InvalidOperationException("Unreachable: the roll is below the total weight.");
    }

    /// <summary>
    /// Picks <paramref name="count"/> different entries, in pick order (e.g. "choose 1 of 3" offers). Each
    /// pick is one <c>NextInt(remaining total)</c> roll over the entries not picked yet, so the first pick
    /// has the same odds as <see cref="PickWeighted{T}(IReadOnlyList{WeightedEntry{T}})"/>. Entries with
    /// weight 0 are never picked. Same preconditions on <paramref name="entries"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="count"/> is negative or more than the number of entries with positive weight.
    /// </exception>
    /// <exception cref="ArgumentException">See <see cref="PickWeighted{T}(IReadOnlyList{WeightedEntry{T}})"/>.</exception>
    public IReadOnlyList<T> PickWeightedDistinct<T>(IReadOnlyList<WeightedEntry<T>> entries, int count)
    {
        var (total, positiveCount) = ValidateWeighted(entries);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, positiveCount);

        var remaining = new int[entries.Count];
        for (var i = 0; i < entries.Count; i++)
        {
            remaining[i] = entries[i].Weight;
        }

        var picks = new List<T>(count);
        while (picks.Count < count)
        {
            var roll = NextInt(total);
            var index = 0;
            while (roll >= remaining[index])
            {
                roll -= remaining[index];
                index++;
            }

            picks.Add(entries[index].Value);
            total -= remaining[index];
            remaining[index] = 0;
        }

        return picks;
    }

    /// <summary>
    /// Shuffles <paramref name="items"/> in place (Fisher–Yates, from the last index down). Draws
    /// <c>NextInt(i + 1)</c> for i = Count - 1 down to 1. Sort the list first if its order isn't already
    /// deterministic.
    /// </summary>
    public void Shuffle<T>(IList<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = NextInt(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    // Shared checks for weighted picks: returns the total weight and how many entries can be picked.
    private static (int Total, int PositiveCount) ValidateWeighted<T>(IReadOnlyList<WeightedEntry<T>> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (entries.Count == 0)
        {
            throw new ArgumentException("There must be at least one entry.", nameof(entries));
        }

        long total = 0;
        var positiveCount = 0;
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            ArgumentException.ThrowIfNullOrEmpty(entry.Id, nameof(entries));
            if (entry.Weight < 0)
            {
                throw new ArgumentException(
                    string.Create(CultureInfo.InvariantCulture, $"Entry '{entry.Id}' has negative weight {entry.Weight}."),
                    nameof(entries));
            }

            if (i > 0 && string.CompareOrdinal(entries[i - 1].Id, entry.Id) >= 0)
            {
                throw new ArgumentException(
                    $"Entries must be sorted by ID (ordinal) with unique IDs, but '{entries[i - 1].Id}' comes before '{entry.Id}'.",
                    nameof(entries));
            }

            total += entry.Weight;
            if (total > int.MaxValue)
            {
                throw new ArgumentException("The total weight must not exceed int.MaxValue.", nameof(entries));
            }

            if (entry.Weight > 0)
            {
                positiveCount++;
            }
        }

        return ((int)total, positiveCount);
    }

    private static ulong DeriveKeyed(RunSeed runSeed, string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        var seeded = SplitMix64.Mix(unchecked(runSeed.Value + SplitMix64.Gamma));
        return SplitMix64.Mix(unchecked((seeded ^ StableHash.Of(key)) + SplitMix64.Gamma));
    }

    // For a fixed keyed value, a bijection of the tagged discriminator (Mix, xor and add are bijections).
    private static ulong MixIn(ulong keyed, ulong tagged) =>
        SplitMix64.Mix(unchecked((keyed ^ SplitMix64.Mix(tagged)) + SplitMix64.Gamma));

    // Lemire, "Fast Random Integer Generation in an Interval" (ACM TOMACS, 2019): multiply-shift with
    // rejection of the small biased zone. Usually one draw; a second draw happens with probability < bound / 2^32.
    private uint NextBelow(uint bound)
    {
        unchecked
        {
            var product = (ulong)_generator.NextUInt() * bound;
            var low = (uint)product;
            if (low < bound)
            {
                var threshold = (0u - bound) % bound;
                while (low < threshold)
                {
                    product = (ulong)_generator.NextUInt() * bound;
                    low = (uint)product;
                }
            }

            return (uint)(product >> 32);
        }
    }
}
