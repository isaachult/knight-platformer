using System.Globalization;
using Game.Domain.Shared.Config;
using Game.Domain.Tests.RepoRules;

namespace Game.Domain.Tests.Shared.Config;

/// <summary>
/// Keeps <see cref="GameConfig.Defaults"/> equal to the shipped <c>game/content/config/game_config.tres</c>
/// without the engine, by reading the resource's text format.
/// </summary>
public class GameConfigResourceFileTests
{
    private static readonly string ConfigPath = Path.Combine("game", "content", "config", "game_config.tres");

    [Fact]
    public void Shipped_config_file_matches_the_defaults()
    {
        var defaults = GameConfig.Defaults;
        var expected = new Dictionary<string, double>(StringComparer.Ordinal)
        {
            ["SkillSlotCount"] = defaults.SkillSlotCount,
            ["CheeseSlotCount"] = defaults.CheeseSlotCount,
            ["MaxEventsPerDrain"] = defaults.MaxEventsPerDrain,
            ["MaxTriggerDepth"] = defaults.MaxTriggerDepth,
            ["ModifierPercentMin"] = defaults.ModifierPercentRange.Min,
            ["ModifierPercentMax"] = defaults.ModifierPercentRange.Max,
            ["MaxSaveBytes"] = defaults.MaxSaveBytes,
        };

        var actual = ReadResourceProperties(Path.Combine(RepoRoot.Find(), ConfigPath));

        Assert.Equal(expected.OrderBy(pair => pair.Key, StringComparer.Ordinal), actual.OrderBy(pair => pair.Key, StringComparer.Ordinal));
    }

    // Numeric "Name = value" lines of the [resource] section; the script line is skipped.
    private static Dictionary<string, double> ReadResourceProperties(string path)
    {
        var properties = new Dictionary<string, double>(StringComparer.Ordinal);
        var inResource = false;
        foreach (var line in File.ReadLines(path))
        {
            if (line.StartsWith('['))
            {
                inResource = line == "[resource]";
                continue;
            }

            var parts = line.Split(" = ", 2);
            if (!inResource || parts.Length != 2 || parts[0] == "script")
            {
                continue;
            }

            properties.Add(parts[0], double.Parse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture));
        }

        return properties;
    }
}
