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
            var problem = Check(Path.GetFileName(file), File.ReadLines(file));
            Assert.True(problem is null, problem);
        }
    }

    [Fact]
    public void Editor_written_bookkeeping_keys_are_accepted()
    {
        string[] lines =
        [
            "[gd_resource type=\"Resource\" script_class=\"StatResource\" format=3]",
            "[ext_resource type=\"Script\" path=\"res://definitions/stats/StatResource.cs\" id=\"1_x\"]",
            "[resource]",
            "resource_local_to_scene = false",
            "resource_name = \"x\"",
            "script = ExtResource(\"1_x\")",
            "Id = \"stat.x\"",
            "Max = 5.0",
            "metadata/_custom_type_script = \"uid://abc\"",
        ];

        Assert.Null(Check("x.tres", lines));
    }

    [Theory]
    [InlineData("Max = inf")]
    [InlineData("Max = nan")]
    public void Non_finite_numbers_fail_with_the_file_name(string line)
    {
        string[] lines = ["[gd_resource type=\"Resource\" script_class=\"StatResource\" format=3]", "[resource]", "Id = \"stat.x\"", line];

        var problem = Check("x.tres", lines);

        Assert.NotNull(problem);
        Assert.StartsWith("x.tres:", problem, StringComparison.Ordinal);
    }

    // Null when the file is a valid stat; else a message starting with the file name.
    private static string? Check(string name, IEnumerable<string> lines)
    {
        var properties = ReadResource(lines, out var scriptClass);
        if (scriptClass != "StatResource")
        {
            return $"{name}: script_class must be StatResource, found '{scriptClass}'.";
        }

        if (!StatId.TryParse(properties.GetValueOrDefault("Id"), out var id))
        {
            return $"{name}: Id must be a stat ID.";
        }

        if (!string.Equals(Path.GetFileNameWithoutExtension(name), id.Key.Name, StringComparison.Ordinal))
        {
            return $"{name}: the file name must match the ID's name '{id.Key.Name}'.";
        }

        // The editor adds bookkeeping keys (metadata/..., resource_name, ...); they aren't stat data.
        var unknown = properties.Keys
            .Where(key => !key.StartsWith("metadata/", StringComparison.Ordinal) && !key.StartsWith("resource_", StringComparison.Ordinal))
            .Except(["Id", "DefaultValue", "Min", "Max"], StringComparer.Ordinal)
            .ToList();
        if (unknown.Count > 0)
        {
            return $"{name}: unknown keys {string.Join(", ", unknown)}.";
        }

        // Godot leaves out zero values, so a missing line means 0.
        var numbers = new float[3];
        string[] keys = ["DefaultValue", "Min", "Max"];
        for (var index = 0; index < keys.Length; index++)
        {
            if (properties.TryGetValue(keys[index], out var text)
                && !(float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[index]) && float.IsFinite(numbers[index])))
            {
                return $"{name}: {keys[index]} = {text} is not a finite number.";
            }
        }

        return StatDefinition.TryCreate(id, numbers[0], numbers[1], numbers[2], out _, out var problems)
            ? null
            : $"{name}: {string.Join(" ", problems)}";
    }

    [Fact]
    public void Every_core_stat_has_a_file()
    {
        var ids = Directory.GetFiles(StatsFolder, "*.tres")
            .Select(file => ReadResource(File.ReadLines(file), out _).GetValueOrDefault("Id"))
            .ToHashSet(StringComparer.Ordinal);

        foreach (var stat in CoreStats.All)
        {
            Assert.True(ids.Contains(stat.ToString()), $"{stat} has no file in game/content/stats/.");
        }
    }

    // "Name = value" lines of the [resource] section (strings unquoted); script_class from the header.
    private static Dictionary<string, string> ReadResource(IEnumerable<string> lines, out string scriptClass)
    {
        scriptClass = "";
        var properties = new Dictionary<string, string>(StringComparer.Ordinal);
        var inResource = false;
        foreach (var line in lines)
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
