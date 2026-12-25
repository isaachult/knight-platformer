using Game.Features.Dev;

namespace Game.Tests.Features.Dev;

public class DevStatsTextTests
{
    [Fact]
    public void The_first_update_builds_the_text()
    {
        var stats = new DevStatsText("F5", "F7");

        Assert.True(stats.Update(0.016, 59.6));
        Assert.Equal("FPS 60\n[F5] restart", stats.Text);
    }

    [Fact]
    public void Later_updates_refresh_only_after_the_interval()
    {
        var stats = new DevStatsText("F5", "F7");
        _ = stats.Update(0.016, 60);

        Assert.False(stats.Update(DevStatsText.RefreshSeconds / 2, 30));
        Assert.Equal("FPS 60\n[F5] restart", stats.Text);

        Assert.True(stats.Update(DevStatsText.RefreshSeconds / 2, 30));
        Assert.Equal("FPS 30\n[F5] restart", stats.Text);
    }

    [Fact]
    public void A_camera_preset_adds_a_camera_line()
    {
        var stats = new DevStatsText("F5", "F7") { CameraPreset = "orthographic" };

        Assert.True(stats.Update(0.016, 60));
        Assert.Equal("FPS 60\n[F5] restart\n[F7] camera: orthographic", stats.Text);
    }

    [Fact]
    public void The_player_line_shows_health_stamina_and_state()
    {
        var stats = new DevStatsText("F5", "F7");
        stats.SetPlayer(90, 100, 74.6f, 100f, dodging: true, invulnerable: true);

        Assert.True(stats.Update(0.016, 60));
        Assert.Equal("FPS 60\n[F5] restart\nHP 90/100  stamina 75/100  dodging  invulnerable", stats.Text);
    }

    [Fact]
    public void A_player_at_zero_health_shows_as_defeated()
    {
        var stats = new DevStatsText("F5", "F7");
        stats.SetPlayer(0, 100, 100f, 100f, dodging: false, invulnerable: true);

        Assert.True(stats.Update(0.016, 60));
        Assert.EndsWith("HP 0/100  stamina 100/100  defeated", stats.Text, System.StringComparison.Ordinal);
    }
}
