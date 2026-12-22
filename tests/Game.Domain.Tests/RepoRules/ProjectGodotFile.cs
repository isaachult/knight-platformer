using System.Globalization;

namespace Game.Domain.Tests.RepoRules;

/// <summary>
/// Reads <c>game/project.godot</c>: sections of <c>key=value</c> lines, keys relative to their section.
/// A multi-line value (such as an <c>[input]</c> action) is read as its first line only: its
/// continuation lines hold no <c>=</c> before a quote or bracket start a key, so they never parse as keys.
/// </summary>
internal static class ProjectGodotFile
{
    /// <summary>The raw values of one section (empty if the section is absent), keyed by name.</summary>
    public static Dictionary<string, string> Section(string name)
    {
        var path = Path.Combine(RepoRoot.Find(), "game", "project.godot");
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        var current = string.Empty;

        foreach (var raw in File.ReadLines(path))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith(';'))
            {
                continue;
            }

            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                current = line[1..^1];
                continue;
            }

            var separator = line.IndexOf('=', StringComparison.Ordinal);
            if (separator > 0 && string.Equals(current, name, StringComparison.Ordinal))
            {
                result[line[..separator].Trim()] = line[(separator + 1)..].Trim();
            }
        }

        return result;
    }

    /// <summary>A section value without its quotes, or null when the key is absent.</summary>
    public static string? Unquoted(Dictionary<string, string> section, string key)
        => section.TryGetValue(key, out var value) ? value.Trim('"') : null;

    /// <summary>A numeric section value, or null when the key is absent.</summary>
    public static double? Number(Dictionary<string, string> section, string key)
        => section.TryGetValue(key, out var value) ? double.Parse(value, CultureInfo.InvariantCulture) : null;
}
