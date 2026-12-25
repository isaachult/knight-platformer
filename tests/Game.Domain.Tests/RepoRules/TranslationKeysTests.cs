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

    [GeneratedRegex(@" parent=""(?<parent>[^""]*)""")]
    private static partial Regex ParentAttribute();

    [GeneratedRegex(@"^(?<property>[a-z_]+) = ""(?<rest>.*)$")]
    private static partial Regex StringPropertyStart();

    [GeneratedRegex(@"^auto_translate_mode = (?<mode>\d)$")]
    private static partial Regex AutoTranslateMode();

    // A string literal assigned to a control's text. Known gaps (no data flow): `+=`, `?:`, string.Format, SetText.
    [GeneratedRegex(@"\b(?:Text|TooltipText|PlaceholderText)\s*=\s*(?<literal>(?<prefix>[$@]*)""(?<value>[^""]*)"")")]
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
            foreach (Match match in LiteralTextAssignment().Matches(line))
            {
                var value = match.Groups["value"].Value;
                if (match.Groups["prefix"].Length > 0 || (value.Length > 0 && !KeyPattern().IsMatch(value)))
                {
                    problems.Add($"{file}:{number}: display text is assigned to a control's text; assign a translation key (or Tr(key)), or use a node with auto-translate disabled for developer text.");
                }
                else if (value.Length > 0 && !keys.Contains(value))
                {
                    problems.Add($"{file}:{number}: '{value}' is not in en.csv.");
                }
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
        foreach (var (_, _, _, value, translated) in SceneTexts())
        {
            if (translated)
            {
                used.Add(value);
            }
        }

        foreach (var (_, _, line) in CodeLines())
        {
            foreach (Match match in UiKeyLiteral().Matches(line))
            {
                used.Add(match.Groups["key"].Value);
            }

            foreach (Match match in LiteralTextAssignment().Matches(line))
            {
                used.Add(match.Groups["value"].Value);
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
        Assert.Equal(string.Empty, LiteralTextAssignment().Match("label.Text = \"Hello\";").Groups["prefix"].Value);
        Assert.Equal("$", LiteralTextAssignment().Match("TooltipText = $\"{x}\"").Groups["prefix"].Value);
        Assert.DoesNotMatch(LiteralTextAssignment(), "label.Text = Tr(Keys.Title);");
    }

    [Fact]
    public void The_scene_parser_reads_multi_line_text_and_inherited_auto_translate()
    {
        string[] scene =
        [
            "[gd_scene format=3]",
            "",
            "[node name=\"Root\" type=\"Control\"]",
            "",
            "[node name=\"Dev\" type=\"VBoxContainer\" parent=\".\"]",
            "auto_translate_mode = 2",
            "",
            "[node name=\"Line\" type=\"Label\" parent=\"Dev\"]",
            "text = \"fps\"",
            "",
            "[node name=\"Title\" type=\"RichTextLabel\" parent=\".\"]",
            "text = \"Press a key",
            "[b]to start[/b] \\\"now\\\"\"",
            "tooltip_text = \"ui.title.hint\"",
        ];

        var texts = ParseScene("test.tscn", scene).ToList();

        Assert.Equal(3, texts.Count);
        Assert.Equal(("Line", "fps", false), (texts[0].Node, texts[0].Value, texts[0].Translated));
        Assert.Equal(("Title", "Press a key\n[b]to start[/b] \\\"now\\\"", true), (texts[1].Node, texts[1].Value, texts[1].Translated));
        Assert.Equal(("Title", "tooltip_text", "ui.title.hint"), (texts[2].Node, texts[2].Property, texts[2].Value));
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

    private static IEnumerable<(string File, string Node, string Property, string Value, bool Translated)> SceneTexts() =>
        RepoFiles.Matching(Root, "*.tscn")
            .SelectMany(file => ParseScene(Path.GetRelativePath(Root, file).Replace('\\', '/'), File.ReadAllLines(file)));

    // Each text property of each [node] in a .tscn, with whether it is translated. Strings may span lines (Godot
    // writes newlines as real line breaks inside the quotes), so a '[' inside one isn't a section header.
    // auto_translate_mode: 0 Inherit (the default; the root inherits "translated"), 1 Always, 2 Disabled. Nodes of
    // an instanced scene that this file doesn't define are taken as translated.
    internal static IEnumerable<(string File, string Node, string Property, string Value, bool Translated)> ParseScene(string file, string[] lines)
    {
        var translatedByPath = new Dictionary<string, bool>(StringComparer.Ordinal);
        string? node = null;
        string? path = null;
        string? parent = null;
        var mode = 0;
        var texts = new List<(string Property, string Value)>();
        for (var i = 0; i <= lines.Length; i++)
        {
            var line = i < lines.Length ? lines[i] : "[end]";
            if (line.StartsWith('['))
            {
                if (node is not null && path is not null)
                {
                    var translated = mode switch
                    {
                        1 => true,
                        2 => false,
                        _ => parent is null || translatedByPath.GetValueOrDefault(parent, true),
                    };
                    translatedByPath[path] = translated;
                    foreach (var (property, value) in texts)
                    {
                        yield return (file, node, property, value, translated);
                    }
                }

                var header = NodeHeader().Match(line);
                node = header.Success ? header.Groups["name"].Value : null;
                var parentMatch = ParentAttribute().Match(line);
                parent = parentMatch.Success ? parentMatch.Groups["parent"].Value : null;
                path = node is null ? null : parent is null ? "." : parent == "." ? node : parent + "/" + node;
                mode = 0;
                texts.Clear();
                continue;
            }

            var modeMatch = AutoTranslateMode().Match(line);
            if (modeMatch.Success)
            {
                mode = modeMatch.Groups["mode"].Value[0] - '0';
                continue;
            }

            var start = StringPropertyStart().Match(line);
            if (!start.Success)
            {
                continue;
            }

            var raw = start.Groups["rest"].Value;
            while (!EndsString(raw) && i + 1 < lines.Length)
            {
                raw += "\n" + lines[++i];
            }

            var propertyName = start.Groups["property"].Value;
            if (SceneTextProperties.Contains(propertyName, StringComparer.Ordinal) && EndsString(raw))
            {
                texts.Add((propertyName, raw[..^1]));
            }
        }
    }

    // Whether the text ends with the string's closing quote (one not escaped by an odd number of backslashes).
    private static bool EndsString(string text)
    {
        if (text.Length == 0 || text[^1] != '"')
        {
            return false;
        }

        var backslashes = 0;
        for (var i = text.Length - 2; i >= 0 && text[i] == '\\'; i--)
        {
            backslashes++;
        }

        return backslashes % 2 == 0;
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
