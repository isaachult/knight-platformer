using System.Globalization;

namespace Game.Domain.Shared.Stats;

/// <summary>
/// A stat's definition: its default base value and the range every computed value is clamped to.
/// Every stat declares a min and a max (decision 0005).
/// </summary>
public sealed record StatDefinition
{
    /// <summary>Creates a definition; throws if a value isn't finite or <paramref name="defaultValue"/> is outside [min, max].</summary>
    public StatDefinition(StatId id, float defaultValue, float min, float max)
    {
        if (!id.IsValid)
        {
            throw new ArgumentException("Stat ID must be valid.", nameof(id));
        }

        if (!float.IsFinite(defaultValue) || !float.IsFinite(min) || !float.IsFinite(max))
        {
            throw new ArgumentException(string.Create(CultureInfo.InvariantCulture, $"{id}: default, min and max must be finite."));
        }

        if (min > max || defaultValue < min || defaultValue > max)
        {
            throw new ArgumentException(string.Create(
                CultureInfo.InvariantCulture,
                $"{id}: needs min <= default <= max, got {min} <= {defaultValue} <= {max}."));
        }

        Id = id;
        DefaultValue = defaultValue;
        Min = min;
        Max = max;
    }

    /// <summary>The stat.</summary>
    public StatId Id { get; }

    /// <summary>Base value when the owner doesn't set its own.</summary>
    public float DefaultValue { get; }

    /// <summary>Lowest computed value.</summary>
    public float Min { get; }

    /// <summary>Highest computed value.</summary>
    public float Max { get; }
}
