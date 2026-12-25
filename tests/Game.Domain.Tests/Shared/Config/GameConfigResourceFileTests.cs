using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using Game.Domain.Shared.Config;
using Game.Domain.Tests.RepoRules;

namespace Game.Domain.Tests.Shared.Config;

/// <summary>
/// Checks the shipped <c>game/content/config/game_config.tres</c> without the engine, by reading the
/// resource's text format. Tuning is content-only: the file is checked for completeness and validity,
/// not against any particular numbers.
/// </summary>
public class GameConfigResourceFileTests
{
    private static readonly string[] PercentKeys = ["ModifierPercentMin", "ModifierPercentMax"];
    private static readonly string ConfigPath = Path.Combine("game", "content", "config", "game_config.tres");

    [Fact]
    public void Shipped_config_file_is_complete_and_valid()
    {
        var values = ReadResourceNumbers(Path.Combine(RepoRoot.Find(), ConfigPath));

        var unknown = values.Keys.Except(ExpectedKeys(), StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        Assert.True(unknown.Count == 0, $"Unknown keys in game_config.tres (stale or renamed?): {string.Join(", ", unknown)}");
        Assert.Empty(Build(values).Validate());
    }

    [Fact]
    public void Expected_keys_cover_every_required_property_with_the_percent_range_expanded()
    {
        var keys = ExpectedKeys();

        Assert.Contains("ModifierPercentMin", keys);
        Assert.Contains("ModifierPercentMax", keys);
        Assert.DoesNotContain(nameof(GameConfig.ModifierPercentRange), keys);
        Assert.Contains(nameof(GameConfig.SkillSlotCount), keys);
    }

    [Fact]
    public void Parser_reports_non_numeric_values_clearly()
    {
        var path = Path.Combine(Path.GetTempPath(), $"game_config_{Guid.NewGuid():N}.tres");
        File.WriteAllText(path, "[resource]\nscript = ExtResource(\"1_x\")\nSkillSlotCount = \"two\"\n");
        try
        {
            var exception = Assert.Throws<InvalidDataException>(() => ReadResourceNumbers(path));

            Assert.Contains("SkillSlotCount", exception.Message, StringComparison.Ordinal);
            Assert.Contains("number", exception.Message, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(path);
        }
    }

    // Required properties of GameConfig as .tres keys; the range is stored as its two ends.
    private static List<string> ExpectedKeys() =>
        typeof(GameConfig).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.GetCustomAttribute<RequiredMemberAttribute>() is not null)
            .SelectMany(property => property.Name == nameof(GameConfig.ModifierPercentRange)
                ? PercentKeys
                : [property.Name])
            .ToList();

    // Godot leaves out zero values, so a missing key counts as 0.
    private static GameConfig Build(Dictionary<string, double> values)
    {
        double Get(string key) => values.GetValueOrDefault(key);
        int GetInt(string key) => checked((int)Get(key));
        return new GameConfig
        {
            SkillSlotCount = GetInt(nameof(GameConfig.SkillSlotCount)),
            HealChargeCount = GetInt(nameof(GameConfig.HealChargeCount)),
            MaxEventsPerDrain = GetInt(nameof(GameConfig.MaxEventsPerDrain)),
            MaxTriggerDepth = GetInt(nameof(GameConfig.MaxTriggerDepth)),
            ModifierPercentRange = new PercentRange((float)Get("ModifierPercentMin"), (float)Get("ModifierPercentMax")),
            MaxSaveBytes = GetInt(nameof(GameConfig.MaxSaveBytes)),
            FriendlyFire = Get(nameof(GameConfig.FriendlyFire)) != 0,
        };
    }

    // "Name = value" lines of the [resource] section as numbers (true/false as 1/0); the script line is
    // skipped. Any other kind of value is an error: config holds numbers and booleans only.
    private static Dictionary<string, double> ReadResourceNumbers(string path)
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

            double number;
            if (parts[1] is "true" or "false")
            {
                number = parts[1] == "true" ? 1 : 0;
            }
            else if (!double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out number))
            {
                throw new InvalidDataException($"{parts[0]} = {parts[1]}: config values must be plain numbers, but this one isn't a number.");
            }

            properties.Add(parts[0], number);
        }

        return properties;
    }
}
