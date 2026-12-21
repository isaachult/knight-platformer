using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Game.Domain.Shared.Stats;

/// <summary>
/// A stat's definition: its default base value and the range every computed value is clamped to.
/// Every stat declares a min and a max (decision 0005).
/// </summary>
public sealed record StatDefinition : IContentDefinition<StatDefinition>
{
    /// <summary>Creates a definition; throws if a value isn't finite or <paramref name="defaultValue"/> is outside [min, max].</summary>
    /// <remarks>Content loading uses <see cref="TryCreate"/>, which doesn't throw.</remarks>
    public StatDefinition(StatId id, float defaultValue, float min, float max)
    {
        var problems = Check(id, defaultValue, min, max);
        if (problems.Count > 0)
        {
            throw new ArgumentException(string.Join(" ", problems), nameof(id));
        }

        Id = id;
        DefaultValue = defaultValue;
        Min = min;
        Max = max;
    }

    // For TryCreate, which has already checked the values.
    private StatDefinition(StatId id, float defaultValue, float min, float max, bool _)
    {
        Id = id;
        DefaultValue = defaultValue;
        Min = min;
        Max = max;
    }

    /// <summary>The ID type prefix (<c>stat</c>).</summary>
    public static string TypePrefix => "stat";

    /// <summary>The stat.</summary>
    public StatId Id { get; }

    /// <inheritdoc />
    public ContentKey Key => Id.Key;

    /// <summary>Base value when the owner doesn't set its own.</summary>
    public float DefaultValue { get; }

    /// <summary>Lowest computed value.</summary>
    public float Min { get; }

    /// <summary>Highest computed value.</summary>
    public float Max { get; }

    /// <summary>
    /// Validates and creates a definition without throwing: <paramref name="definition"/> is null and
    /// <paramref name="problems"/> says what is wrong unless it returns true.
    /// </summary>
    public static bool TryCreate(
        StatId id,
        float defaultValue,
        float min,
        float max,
        [NotNullWhen(true)] out StatDefinition? definition,
        out IReadOnlyList<string> problems)
    {
        problems = Check(id, defaultValue, min, max);
        definition = problems.Count == 0 ? new StatDefinition(id, defaultValue, min, max, true) : null;
        return definition is not null;
    }

    private static List<string> Check(StatId id, float defaultValue, float min, float max)
    {
        var found = new List<string>();
        if (!id.IsValid)
        {
            found.Add("Stat ID must be valid.");
        }
        else if (!float.IsFinite(defaultValue) || !float.IsFinite(min) || !float.IsFinite(max))
        {
            found.Add(string.Create(CultureInfo.InvariantCulture, $"{id}: default, min and max must be finite."));
        }
        else if (min > max || defaultValue < min || defaultValue > max)
        {
            found.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"{id}: needs min <= default <= max, got {min} <= {defaultValue} <= {max}."));
        }

        return found;
    }

    /// <inheritdoc />
    public void CollectReferences(ICollection<ContentKey> references)
    {
        // A stat points at no other content.
    }
}
