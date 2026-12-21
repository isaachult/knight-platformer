using System.Buffers.Binary;
using System.Text;

namespace Game.Domain.Shared.Random;

/// <summary>
/// A 64-bit string hash that is the same in every process, on every platform and .NET version.
/// Use it for stream keys and anything else that needs a reproducible hash; never
/// <c>string.GetHashCode</c>, which is randomised per process.
/// </summary>
/// <remarks>
/// Algorithm: the UTF-8 bytes of the string are read as little-endian 64-bit words (the last one
/// zero-padded) and folded in with the SplitMix64 finaliser, starting from the byte length so that
/// trailing zero bytes still change the hash. Not cryptographic.
/// Uses wrapping (modulo 2^64) arithmetic, always <c>unchecked</c>.
/// Changing it changes every seed: bump <see cref="SeedFormatVersion.Current"/>.
/// </remarks>
public static class StableHash
{
    // Strict: a string that isn't valid UTF-16 (a lone surrogate) throws instead of being silently
    // replaced with U+FFFD, which would make different keys hash alike. Stream keys are constants.
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>Hashes the UTF-8 bytes of <paramref name="text"/>.</summary>
    /// <exception cref="EncoderFallbackException"><paramref name="text"/> contains a lone surrogate.</exception>
    public static ulong Of(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Of(StrictUtf8.GetBytes(text));
    }

    /// <summary>Hashes raw bytes with the same algorithm as <see cref="Of(string)"/>.</summary>
    public static ulong Of(ReadOnlySpan<byte> bytes)
    {
        var hash = SplitMix64.Mix(SplitMix64.Gamma ^ (ulong)bytes.Length);
        Span<byte> word = stackalloc byte[sizeof(ulong)];
        for (var offset = 0; offset < bytes.Length; offset += sizeof(ulong))
        {
            word.Clear();
            var chunk = bytes[offset..Math.Min(offset + sizeof(ulong), bytes.Length)];
            chunk.CopyTo(word);
            hash = SplitMix64.Mix(unchecked((hash ^ BinaryPrimitives.ReadUInt64LittleEndian(word)) + SplitMix64.Gamma));
        }

        return hash;
    }
}
