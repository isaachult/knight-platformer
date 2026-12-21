using System.Reflection;
using Game.App;

namespace Game.Domain.Tests.RepoRules;

/// <summary>Architecture rule: every path in <see cref="Scenes"/> is a res:// path to a file in the Godot project.</summary>
public class ScenesTests
{
    private static IEnumerable<(string Name, string Path)> AllScenes() =>
        typeof(Scenes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (field.Name, (string)field.GetRawConstantValue()!));

    [Fact]
    public void Scenes_lists_at_least_the_boot_and_sandbox_scenes()
    {
        var names = AllScenes().Select(scene => scene.Name).ToList();

        Assert.Contains("Boot", names);
        Assert.Contains("Sandbox", names);
    }

    [Fact]
    public void Every_scene_path_starts_with_res_and_exists()
    {
        foreach (var (name, path) in AllScenes())
        {
            Assert.StartsWith("res://", path, StringComparison.Ordinal);
            var file = Path.Combine(RepoRoot.Find(), "game", path["res://".Length..]);
            Assert.True(File.Exists(file), $"Scenes.{name} points to {path}, which does not exist under game/.");
        }
    }
}
