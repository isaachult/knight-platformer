using System.Text;
using System.Text.RegularExpressions;

namespace Game.Domain.Tests.RepoRules;

/// <summary>
/// Architecture rule (principle 11): player-facing text is a translation key in <c>game/localization/en.csv</c>.
/// Scene texts are keys (or empty, or on a node with auto-translate disabled: developer text); code never
/// assigns a string literal to a control's text; every key used in scenes and code exists; en.csv has no
/// unused keys. Content name and description keys (<c>&lt;id&gt;.name</c>, <c>&lt;id&gt;.desc</c>) are checked
/// at startup and by <c>--validate-content</c>, where the content types are known.
/// </summary>
public partial class TranslationKeysTests
{
    // Properties holding text a player reads, in scenes (snake_case) and code (PascalCase).
    private static readonly string[] SceneTextProperties = ["text", "tooltip_text", "placeholder_text"];

    [GeneratedRegex(@"^[a-z0-9_]+(\.[a-z0-9_]+)+$")]
    private static partial Regex KeyPattern();

    [GeneratedRegex(@"^\[node name=""(?<name>[^""]*)""")]
    private static partial Regex NodeHeader();

    [GeneratedRegex(@"^(?<property>[a-z_]+) = ""(?<value>(?:[^""\\]|\\.)*)""$")]
    private static partial Regex StringProperty();

    [GeneratedRegex(@"\b(?:Text|TooltipText|PlaceholderText)\s*=\s*\$?@?""")]
    private static partial Regex LiteralTextAssignment();

    [GeneratedRegex(@"""(?<key>ui\.[a-z0-9_.]+)""")]
    private static partial Regex UiKeyLiteral();

    [GeneratedRegex(@"^Id = ""(?<id>[a-z0-9_.]+)""$", RegexOptions.Multiline)]
    private static partial Regex ContentId();

    private static string Root => RepoRoot.Find();

    [Fact]
    public void En_csv_has_a_header_and_well_formed_unique_keys()
    {
        var lines = File.ReadAllLines(Path.Combine(Root, "game", "localization", "en.csv"));
        Assert.Equal("keys,en", lines[0]);
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (key, value) in ReadEnCsv())
        {
            Assert.Matches(KeyPattern(), key);
            Assert.True(keys.Add(key), $"en.csv lists '{key}' twice.");
            Assert.False(string.IsNullOrWhiteSpace(value), $"en.csv has no English text for '{key}'.");
        }
    }

    [Fact]
    public void Scene_texts_are_existing_keys()
    {
        var keys = Keys();
        var problems = new List<string>();
        foreach (var (file, node, property, value, translated) in SceneTexts())
        {
            if (value.Length == 0 || !translated)
            {
                continue;
            }

            if (!KeyPattern().IsMatch(value))
            {
                problems.Add($"{file}: node '{node}' {property} is display text (\"{value}\"), not a translation key. Put the text in en.csv and the key here, or disable auto-translate for developer text.");
            }
            else if (!keys.Contains(value))
            {
                problems.Add($"{file}: node '{node}' {property} uses '{value}', which is not in en.csv.");
            }
        }

        Assert.True(problems.Count == 0, string.Join('\n', problems));
    }

    [Fact]
    public void Code_assigns_no_literal_text_and_its_ui_keys_exist()
    {
        var keys = Keys();
        var problems = new List<string>();
        foreach (var (file, number, line) in CodeLines())
        {
            if (LiteralTextAssignment().IsMatch(line))
            {
                problems.Add($"{file}:{number}: a string literal is assigned to a control's text; use a translation key (Tr) or a node with auto-translate disabled for developer text.");
            }

            foreach (Match match in UiKeyLiteral().Matches(line))
            {
                var key = match.Groups["key"].Value;
                if (!keys.Contains(key))
                {
                    problems.Add($"{file}:{number}: '{key}' is not in en.csv.");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join('\n', problems));
    }

    [Fact]
    public void En_csv_has_no_unused_keys()
    {
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (_, _, _, value, _) in SceneTexts())
        {
            used.Add(value);
        }

        foreach (var (_, _, line) in CodeLines())
        {
            foreach (Match match in UiKeyLiteral().Matches(line))
            {
                used.Add(match.Groups["key"].Value);
            }
        }

        foreach (var file in RepoFiles.Matching(Root, "*.tres").Where(IsContent))
        {
            foreach (Match match in ContentId().Matches(File.ReadAllText(file)))
            {
                used.Add(match.Groups["id"].Value + ".name");
                used.Add(match.Groups["id"].Value + ".desc");
            }
        }

        var unused = ReadEnCsv().Select(entry => entry.Key).Where(key => !used.Contains(key)).ToList();
        Assert.True(unused.Count == 0, "en.csv keys used nowhere (no scene, code or content item): " + string.Join(", ", unused));
    }

    [Fact]
    public void The_checks_catch_display_text_in_a_scene_and_a_literal_in_code()
    {
        Assert.DoesNotMatch(KeyPattern(), "The Hub");
        Assert.Matches(KeyPattern(), "ui.pause.resume");
        Assert.Matches(LiteralTextAssignment(), "label.Text = \"Hello\";");
        Assert.Matches(LiteralTextAssignment(), "TooltipText = $\"{x}\"");
        Assert.DoesNotMatch(LiteralTextAssignment(), "label.Text = Tr(Keys.Title);");
    }

    private static bool IsContent(string path) =>
        path.Replace('\\', '/').Contains("/game/content/", StringComparison.Ordinal);

    private static HashSet<string> Keys() => new(ReadEnCsv().Select(entry => entry.Key), StringComparer.Ordinal);

    // Godot's CSV translation format: comma-separated, fields with commas or quotes in double quotes ("" escapes).
    private static IEnumerable<(string Key, string Value)> ReadEnCsv()
    {
        foreach (var line in File.ReadAllLines(Path.Combine(Root, "game", "localization", "en.csv")).Skip(1))
        {
            if (line.Length == 0)
            {
                continue;
            }

            var fields = SplitCsv(line);
            yield return (fields[0], fields.Count > 1 ? fields[1] : string.Empty);
        }
    }

    private static List<string> SplitCsv(string line)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    quoted = false;
                }
                else
                {
                    field.Append(c);
                }
            }
            else if (c == '"')
            {
                quoted = true;
            }
            else if (c == ',')
            {
                fields.Add(field.ToString());
                field.Clear();
            }
            else
            {
                field.Append(c);
            }
        }

        fields.Add(field.ToString());
        return fields;
    }

    // Each text property in each .tscn node, with whether the node translates it (auto_translate_mode = 2 is Disabled).
    private static IEnumerable<(string File, string Node, string Property, string Value, bool Translated)> SceneTexts()
    {
        foreach (var file in RepoFiles.Matching(Root, "*.tscn"))
        {
            var relative = Path.GetRelativePath(Root, file).Replace('\\', '/');
            string? node = null;
            var texts = new List<(string Property, string Value)>();
            var translated = true;
            foreach (var line in File.ReadLines(file).Append("[end]"))
            {
                if (line.StartsWith('['))
                {
                    if (node is not null)
                    {
                        foreach (var (property, value) in texts)
                        {
                            yield return (relative, node, property, value, translated);
                        }
                    }

                    var header = NodeHeader().Match(line);
                    node = header.Success ? header.Groups["name"].Value : null;
                    texts.Clear();
                    translated = true;
                    continue;
                }

                if (line == "auto_translate_mode = 2")
                {
                    translated = false;
                }

                var match = StringProperty().Match(line);
                if (match.Success && SceneTextProperties.Contains(match.Groups["property"].Value, StringComparer.Ordinal))
                {
                    texts.Add((match.Groups["property"].Value, match.Groups["value"].Value));
                }
            }
        }
    }

    private static IEnumerable<(string File, int Number, string Line)> CodeLines()
    {
        foreach (var file in RepoFiles.Matching(Root, "*.cs"))
        {
            var relative = Path.GetRelativePath(Root, file).Replace('\\', '/');
            if (!relative.StartsWith("game/", StringComparison.Ordinal))
            {
                continue;
            }

            var number = 0;
            foreach (var line in File.ReadLines(file))
            {
                number++;
                var code = line.TrimStart();
                if (!code.StartsWith("//", StringComparison.Ordinal))
                {
                    yield return (relative, number, line);
                }
            }
        }
    }
}
