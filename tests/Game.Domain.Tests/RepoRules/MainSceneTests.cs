using Game.App;

namespace Game.Domain.Tests.RepoRules;

/// <summary>Architecture rule: the project starts in the boot scene; GameRoot's router opens the first real scene.</summary>
public class MainSceneTests
{
    [Fact]
    public void Main_scene_is_the_boot_scene()
    {
        var value = ProjectGodotFile.Unquoted(ProjectGodotFile.Section("application"), "run/main_scene");

        Assert.NotNull(value);
        // The editor may rewrite the path as the scene's uid; then it must be the uid in boot.tscn.
        if (value.StartsWith("uid://", StringComparison.Ordinal))
        {
            var bootFile = Path.Combine(RepoRoot.Find(), "game", Scenes.Boot["res://".Length..]);
            Assert.Contains($"uid=\"{value}\"", File.ReadLines(bootFile).First(), StringComparison.Ordinal);
        }
        else
        {
            Assert.Equal(Scenes.Boot, value);
        }
    }
}
