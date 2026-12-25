using System.Globalization;
using Game.Domain.Shared.Stats;

namespace Game.Domain.Content;

/// <summary>Validates the base-stat list a player or enemy file holds: stat IDs, finite values, each stat once.</summary>
internal static class BaseStatList
{
    /// <summary>The valid entries, in order; every problem is added to <paramref name="problems"/>.</summary>
    public static StatValue[] Parse(IReadOnlyList<(string? Stat, float Value)> baseStats, ICollection<string> problems)
    {
        ArgumentNullException.ThrowIfNull(baseStats);
        var values = new List<StatValue>();
        var seen = new HashSet<StatId>();
        for (var i = 0; i < baseStats.Count; i++)
        {
            var (statText, value) = baseStats[i];
            var entry = i + 1;
            if (statText is null)
            {
                problems.Add(Invariant($"Base stat {entry} has no stat set."));
                continue;
            }

            if (!StatId.TryParse(statText, out var stat))
            {
                problems.Add(Invariant($"Base stat {entry}: '{statText}' is not a stat ID."));
                continue;
            }

            if (!float.IsFinite(value))
            {
                problems.Add(Invariant($"Base stat {entry} ({stat}): the value must be finite."));
                continue;
            }

            if (!seen.Add(stat))
            {
                problems.Add(Invariant($"Base stat {entry}: {stat} is set more than once."));
                continue;
            }

            values.Add(new StatValue(stat, value));
        }

        return [.. values];
    }

    private static string Invariant(FormattableString message) => message.ToString(CultureInfo.InvariantCulture);
}
