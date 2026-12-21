using System.Globalization;

namespace Game.Domain.Shared.Random;

/// <summary>
/// The 64-bit seed a run's map and rewards derive from. Internal: never shown to players
/// (decision 0008); logged and saved as invariant hexadecimal, always 16 upper-case digits when formatted (e.g. <c>00000000DEADBEEF</c>).
/// </summary>
public readonly record struct RunSeed(ulong Value)
{
    private const int HexDigits = 16;
    private const string AsciiWhitespace = " \t\r\n\v\f";

    /// <summary>16 upper-case hex digits, independent of the current culture.</summary>
    public override string ToString() => Value.ToString("X16", CultureInfo.InvariantCulture);

    /// <summary>
    /// Parses 1 to 16 ASCII hex digits (<c>0-9</c>, <c>a-f</c>, <c>A-F</c>), ignoring surrounding ASCII
    /// whitespace (space, tab, CR, LF, vertical tab, form feed) only. No sign, prefix, separators,
    /// non-ASCII digits or other whitespace (NBSP, ideographic space, NUL). Never throws: returns
    /// <see langword="false"/> for null or malformed input.
    /// </summary>
    public static bool TryParse(string? text, out RunSeed seed)
    {
        seed = default;
        if (text is null)
        {
            return false;
        }

        var digits = text.AsSpan().Trim(AsciiWhitespace);
        if (digits.Length is 0 or > HexDigits)
        {
            return false;
        }

        ulong value = 0;
        foreach (var digit in digits)
        {
            if (!char.IsAsciiHexDigit(digit))
            {
                return false;
            }

            value = (value << 4) | (uint)HexValue(digit);
        }

        seed = new RunSeed(value);
        return true;
    }

    private static int HexValue(char digit) => digit switch
    {
        <= '9' => digit - '0',
        <= 'F' => digit - 'A' + 10,
        _ => digit - 'a' + 10,
    };
}
