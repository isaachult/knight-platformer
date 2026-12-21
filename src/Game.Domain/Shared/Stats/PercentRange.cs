using System.Globalization;

namespace Game.Domain.Shared.Stats;

/// <summary>
/// Allowed range for percent modifier values (fractions). Content mapping rejects values outside it;
/// <see cref="StatSheet"/> checks again when a grant is added.
/// </summary>
// TODO(#20): the default comes from GameConfig.ModifierPercentRange once config exists.
public readonly record struct PercentRange
{
    /// <summary>Creates a range; both ends must be finite with Min &lt;= 0 &lt;= Max (0 = "no change" is always allowed).</summary>
    public PercentRange(float min, float max)
    {
        if (!float.IsFinite(min) || !float.IsFinite(max) || min > 0 || max < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(min),
                string.Create(CultureInfo.InvariantCulture, $"A percent range needs finite ends with min <= 0 <= max, but is [{min}, {max}]."));
        }

        Min = min;
        Max = max;
    }

    /// <summary>Lowest allowed value.</summary>
    public float Min { get; }

    /// <summary>Highest allowed value.</summary>
    public float Max { get; }

    /// <summary>The default range [-1, 10] (decision 0005).</summary>
    public static PercentRange Default { get; } = new(-1f, 10f);

    /// <summary>True if <paramref name="value"/> is within [Min, Max].</summary>
    public bool Contains(float value) => value >= Min && value <= Max;

    /// <summary>Throws if the modifier's value isn't finite, or is a percent outside this range.</summary>
    public void Validate(Modifier modifier)
    {
        ArgumentNullException.ThrowIfNull(modifier);
        if (!modifier.Stat.IsValid)
        {
            throw new ArgumentException("Modifier stat must be a valid stat ID.", nameof(modifier));
        }

        if (!float.IsFinite(modifier.Value))
        {
            throw new ArgumentOutOfRangeException(
                nameof(modifier),
                string.Create(CultureInfo.InvariantCulture, $"{modifier.Stat} {modifier.Op}: value must be finite."));
        }

        if (modifier.Op != ModifierOp.Flat && !Contains(modifier.Value))
        {
            throw new ArgumentOutOfRangeException(
                nameof(modifier),
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{modifier.Stat} {modifier.Op}: {modifier.Value} is outside the percent range [{Min}, {Max}] (percents are fractions)."));
        }
    }
}
