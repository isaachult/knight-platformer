using System.Globalization;

namespace Game.Domain.Shared.Random;

/// <summary>
/// A seeded random stream (decision 0008). Get one with <see cref="For(ulong, string)"/> or
/// <see cref="For(ulong, string, int)"/>: every purpose (and map node) gets its own independent stream,
/// so adding a roll in one place never shifts results elsewhere. Not thread-safe; not cryptographic.
/// </summary>
/// <remarks>
/// Every method draws a fixed, documented number of values for given arguments (except the rare
/// rejection loop in <see cref="NextInt(int)"/>), so call sites stay reproducible. There is no float
/// API on purpose: weighted and chance rolls use integers.
/// </remarks>
public sealed class Rng
{
    // Separates "key + discriminator" streams from "key only" streams.
    private const ulong DiscriminatorTag = 0xD1B54A32D192ED03UL;

    private readonly Pcg32 _generator;

    private Rng(ulong derivedSeed)
    {
        var splitMixState = derivedSeed;
        var initState = SplitMix64.Next(ref splitMixState);
        var initSequence = SplitMix64.Next(ref splitMixState);
        _generator = new Pcg32(initState, initSequence);
    }

    /// <summary>The stream for <paramref name="key"/> (see <see cref="RngStreams"/>), e.g. <c>Rng.For(seed, RngStreams.Map)</c>.</summary>
    public static Rng For(ulong runSeed, string key) => new(DeriveKeyed(runSeed, key));

    /// <summary>
    /// The stream for <paramref name="key"/> and <paramref name="discriminator"/> (usually a map node ID),
    /// e.g. <c>Rng.For(seed, RngStreams.Reward, nodeId)</c>. Independent of the key-only stream and of
    /// every other discriminator.
    /// </summary>
    public static Rng For(ulong runSeed, string key, int discriminator)
    {
        var keyed = DeriveKeyed(runSeed, key);
        var tagged = unchecked((ulong)(long)discriminator) ^ DiscriminatorTag;
        return new(SplitMix64.Mix(unchecked((keyed ^ SplitMix64.Mix(tagged)) + SplitMix64.Gamma)));
    }

    /// <inheritdoc cref="For(ulong, string)"/>
    public static Rng For(RunSeed runSeed, string key) => For(runSeed.Value, key);

    /// <inheritdoc cref="For(ulong, string, int)"/>
    public static Rng For(RunSeed runSeed, string key, int discriminator) => For(runSeed.Value, key, discriminator);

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
    /// Picks one entry with probability weight / total weight, using one <c>NextInt(total)</c> roll.
    /// Entries with weight 0 are never picked.
    /// </summary>
    /// <param name="entries">
    /// Candidates sorted by <see cref="WeightedEntry{T}.Id"/> with <see cref="StringComparer.Ordinal"/>,
    /// IDs unique (decision 0008: seeded code only rolls over ID-sorted collections). Checked on every call.
    /// </param>
    /// <exception cref="ArgumentException">
    /// Empty, not strictly sorted by ID, a negative weight, or a total weight above <see cref="int.MaxValue"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">Every weight is zero, so nothing can be picked.</exception>
    public T PickWeighted<T>(IReadOnlyList<WeightedEntry<T>> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (entries.Count == 0)
        {
            throw new ArgumentException("There must be at least one entry.", nameof(entries));
        }

        long total = 0;
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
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
        }

        if (total == 0)
        {
            throw new InvalidOperationException("Every entry has weight 0, so none can be picked.");
        }

        var roll = NextInt((int)total);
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

    private static ulong DeriveKeyed(ulong runSeed, string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        var seeded = SplitMix64.Mix(unchecked(runSeed + SplitMix64.Gamma));
        return SplitMix64.Mix(unchecked((seeded ^ StableHash.Of(key)) + SplitMix64.Gamma));
    }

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
