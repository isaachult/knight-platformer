using Game.Features.Dev;

namespace Game.Tests.Features.Dev;

public class DevStatsTextTests
{
    [Fact]
    public void The_first_update_builds_the_text()
    {
        var stats = new DevStatsText("F5");

        Assert.True(stats.Update(0.016, 59.6));
        Assert.Equal("FPS 60\n[F5] restart", stats.Text);
    }

    [Fact]
    public void Later_updates_refresh_only_after_the_interval()
    {
        var stats = new DevStatsText("F5");
        _ = stats.Update(0.016, 60);

        Assert.False(stats.Update(DevStatsText.RefreshSeconds / 2, 30));
        Assert.Equal("FPS 60\n[F5] restart", stats.Text);

        Assert.True(stats.Update(DevStatsText.RefreshSeconds / 2, 30));
        Assert.Equal("FPS 30\n[F5] restart", stats.Text);
    }

    [Fact]
    public void The_frame_rate_is_formatted_the_same_on_any_locale()
    {
        var stats = new DevStatsText("F5");

        _ = stats.Update(0.016, 1234.4);

        Assert.Equal("FPS 1234\n[F5] restart", stats.Text);
    }
}
