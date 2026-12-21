using System.Globalization;
using Game.Domain.Shared.Stats;
using Game.Domain.Tests.RepoRules;

namespace Game.Domain.Tests.Shared.Stats;

/// <summary>
/// Checks the shipped <c>game/content/stats/*.tres</c> files without the engine, by reading the
/// resource's text format. The numbers aren't pinned: only that each file is complete and valid.
/// </summary>
public class StatResourceFileTests
{
    private static string StatsFolder => Path.Combine(RepoRoot.Find(), "game", "content", "stats");

    [Fact]
    public void Every_file_is_a_valid_stat_whose_id_matches_the_file_name()
    {
        var files = Directory.GetFiles(StatsFolder, "*.tres");
        Assert.NotEmpty(files);
        foreach (var file in files)
        {
            var name = Path.GetFileName(file);
            var properties = ReadResource(file, out var scriptClass);

            Assert.True(scriptClass == "StatResource", $"{name}: script_class must be StatResource, found '{scriptClass}'.");
            Assert.True(StatId.TryParse(properties.GetValueOrDefault("Id"), out var id), $"{name}: Id must be a stat ID.");
            Assert.Equal(Path.GetFileNameWithoutExtension(file), id.Key.Name);
            var unknown = properties.Keys.Except(["Id", "DefaultValue", "Min", "Max"], StringComparer.Ordinal).ToList();
            Assert.True(unknown.Count == 0, $"{name}: unknown keys {string.Join(", ", unknown)}.");

            // Godot leaves out zero values, so a missing line means 0.
            var created = StatDefinition.TryCreate(id, Number(properties, "DefaultValue"), Number(properties, "Min"), Number(properties, "Max"), out _, out var problems);
            Assert.True(created, $"{name}: {string.Join(" ", problems)}");
        }
    }

    [Fact]
    public void Every_core_stat_has_a_file()
    {
        var ids = Directory.GetFiles(StatsFolder, "*.tres")
            .Select(file => ReadResource(file, out _).GetValueOrDefault("Id"))
            .ToHashSet(StringComparer.Ordinal);

        foreach (var stat in CoreStats.All)
        {
            Assert.True(ids.Contains(stat.ToString()), $"{stat} has no file in game/content/stats/.");
        }
    }

    private static float Number(Dictionary<string, string> properties, string key) =>
        properties.TryGetValue(key, out var text)
            ? float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture)
            : 0f;

    // "Name = value" lines of the [resource] section (strings unquoted); script_class from the header.
    private static Dictionary<string, string> ReadResource(string path, out string scriptClass)
    {
        scriptClass = "";
        var properties = new Dictionary<string, string>(StringComparer.Ordinal);
        var inResource = false;
        foreach (var line in File.ReadLines(path))
        {
            if (line.StartsWith("[gd_resource", StringComparison.Ordinal))
            {
                var marker = "script_class=\"";
                var start = line.IndexOf(marker, StringComparison.Ordinal);
                if (start >= 0)
                {
                    start += marker.Length;
                    scriptClass = line[start..line.IndexOf('"', start)];
                }
            }

            if (line.StartsWith('['))
            {
                inResource = line == "[resource]";
                continue;
            }

            var parts = line.Split(" = ", 2);
            if (inResource && parts.Length == 2 && parts[0] != "script")
            {
                properties[parts[0]] = parts[1].Trim('"');
            }
        }

        return properties;
    }
}
