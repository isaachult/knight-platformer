using System.Globalization;
using System.Text.RegularExpressions;
using Game.Domain.Content;
using Game.Domain.Tests.RepoRules;

namespace Game.Domain.Tests.Content;

/// <summary>
/// Checks the shipped <c>game/content/players/*.tres</c> files without the engine, by reading the
/// resource's text format: each maps to a valid <see cref="PlayerDefinition"/> whose stats have files.
/// The numbers aren't pinned.
/// </summary>
public partial class PlayerResourceFileTests
{
    private const string StatValueScript = "res://definitions/stats/StatValueResource.cs";
    private const string StatsFolder = "res://content/stats/";

    private static string GameFolder => Path.Combine(RepoRoot.Find(), "game");

    private static string PlayersFolder => Path.Combine(GameFolder, "content", "players");

    [Fact]
    public void The_default_player_file_exists()
    {
        Assert.True(File.Exists(Path.Combine(PlayersFolder, PlayerDefinition.DefaultId.Key.Name + ".tres")));
    }

    [Fact]
    public void Every_player_file_maps_to_a_valid_player_named_like_its_file()
    {
        var files = Directory.GetFiles(PlayersFolder, "*.tres");
        Assert.NotEmpty(files);
        foreach (var file in files)
        {
            var name = Path.GetFileName(file);
            var (id, baseStats, lureTag) = Read(name, File.ReadAllLines(file));

            Assert.True(PlayerDefinition.TryCreate(id, baseStats, lureTag, out var player, out var problems), $"{name}: {string.Join(" ", problems)}");
            Assert.Equal(Path.GetFileNameWithoutExtension(name), player.Id.Key.Name);
        }
    }

    [Fact]
    public void The_reader_follows_base_stats_to_their_stat_files()
    {
        string[] lines =
        [
            "[gd_resource type=\"Resource\" script_class=\"PlayerResource\" format=3]",
            "[ext_resource type=\"Script\" path=\"res://definitions/stats/StatValueResource.cs\" id=\"1_a\"]",
            "[ext_resource type=\"Resource\" path=\"res://content/stats/max_health.tres\" id=\"2_b\"]",
            "[sub_resource type=\"Resource\" id=\"Resource_x\"]",
            "script = ExtResource(\"1_a\")",
            "Stat = ExtResource(\"2_b\")",
            "Value = 120.5",
            "[sub_resource type=\"Resource\" id=\"Resource_y\"]",
            "script = ExtResource(\"1_a\")",
            "[resource]",
            "Id = \"player.sample\"",
            "LureTag = \"sample_tag\"",
            "BaseStats = Array[ExtResource(\"1_a\")]([SubResource(\"Resource_x\"), SubResource(\"Resource_y\")])",
        ];

        var (id, baseStats, lureTag) = Read("sample.tres", lines);

        Assert.Equal("player.sample", id);
        Assert.Equal("sample_tag", lureTag);
        Assert.Equal([("stat.max_health", 120.5f), (null, 0f)], baseStats);
    }

    // The player's Id, its LureTag and, for each BaseStats entry, the referenced stat file's Id (null if the entry has no
    // Stat) and its Value (0 when Godot left it out). Fails the test on anything it can't follow.
    private static (string? Id, List<(string? Stat, float Value)> BaseStats, string? LureTag) Read(string name, string[] lines)
    {
        Assert.Contains(lines, line => line.StartsWith("[gd_resource", StringComparison.Ordinal) && line.Contains("script_class=\"PlayerResource\"", StringComparison.Ordinal));

        var externals = new Dictionary<string, string>(StringComparer.Ordinal);
        var sections = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        Dictionary<string, string>? current = null;
        foreach (var line in lines)
        {
            if (ExtResource().Match(line) is { Success: true } external)
            {
                externals[external.Groups["id"].Value] = external.Groups["path"].Value;
            }
            else if (SubResource().Match(line) is { Success: true } sub)
            {
                current = sections[sub.Groups["id"].Value] = new(StringComparer.Ordinal);
            }
            else if (line == "[resource]")
            {
                current = sections["[resource]"] = new(StringComparer.Ordinal);
            }
            else if (line.StartsWith('['))
            {
                current = null;
            }
            else if (current is not null && line.Split(" = ", 2) is [var key, var value])
            {
                current[key] = value;
            }
        }

        var resource = sections["[resource]"];
        var id = resource.TryGetValue("Id", out var idText) ? idText.Trim('"') : null;
        var baseStats = new List<(string? Stat, float Value)>();
        foreach (Match entry in SubResourceRef().Matches(resource.GetValueOrDefault("BaseStats", "")))
        {
            var fields = sections[entry.Groups["id"].Value];
            var script = externals[ExtResourceRef().Match(fields.GetValueOrDefault("script", "")).Groups["id"].Value];
            Assert.True(script == StatValueScript, $"{name}: a BaseStats entry uses {script}, not {StatValueScript}.");
            string? stat = null;
            if (fields.TryGetValue("Stat", out var statRef))
            {
                var path = externals[ExtResourceRef().Match(statRef).Groups["id"].Value];
                Assert.True(path.StartsWith(StatsFolder, StringComparison.Ordinal), $"{name}: {path} is not in {StatsFolder}, so it isn't a registered stat.");
                var file = Path.Combine(GameFolder, path["res://".Length..]);
                Assert.True(File.Exists(file), $"{name}: {path} doesn't exist.");
                stat = File.ReadLines(file).Select(l => l.Split(" = ", 2)).First(p => p[0] == "Id")[1].Trim('"');
            }

            var value = fields.TryGetValue("Value", out var valueText)
                ? float.Parse(valueText, NumberStyles.Float, CultureInfo.InvariantCulture)
                : 0f;
            baseStats.Add((stat, value));
        }

        return (id, baseStats, resource.TryGetValue("LureTag", out var tag) ? tag.Trim('"') : null);
    }

    [GeneratedRegex("""^\[ext_resource [^\]]*path="(?<path>[^"]+)"[^\]]* id="(?<id>[^"]+)"\]$""")]
    private static partial Regex ExtResource();

    [GeneratedRegex("""^\[sub_resource [^\]]*id="(?<id>[^"]+)"\]$""")]
    private static partial Regex SubResource();

    [GeneratedRegex("""SubResource\("(?<id>[^"]+)"\)""")]
    private static partial Regex SubResourceRef();

    [GeneratedRegex("""ExtResource\("(?<id>[^"]+)"\)""")]
    private static partial Regex ExtResourceRef();
}
