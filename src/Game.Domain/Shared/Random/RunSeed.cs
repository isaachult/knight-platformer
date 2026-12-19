using System.Globalization;

namespace Game.Domain.Shared.Random;

/// <summary>
/// The 64-bit seed a run's map and rewards derive from. Shown and entered as invariant hexadecimal,
/// always 16 upper-case digits when formatted (e.g. <c>00000000DEADBEEF</c>).
/// </summary>
public readonly record struct RunSeed(ulong Value)
{
    private const int HexDigits = 16;

    /// <summary>16 upper-case hex digits, independent of the current culture.</summary>
    public override string ToString() => Value.ToString("X16", CultureInfo.InvariantCulture);

    /// <summary>
    /// Parses 1 to 16 hex digits (either case), ignoring surrounding whitespace. No sign, prefix or
    /// separators. Never throws: returns <see langword="false"/> for null or malformed input.
    /// </summary>
    public static bool TryParse(string? text, out RunSeed seed)
    {
        seed = default;
        if (text is null)
        {
            return false;
        }

        var digits = text.AsSpan().Trim();
        if (digits.Length is 0 or > HexDigits)
        {
            return false;
        }

        if (!ulong.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        seed = new RunSeed(value);
        return true;
    }
}
