using System.Globalization;

namespace Game.Features.Dev;

/// <summary>
/// The dev overlay's text, refreshed a few times a second rather than every frame, so the debug label
/// doesn't build a string per frame. Plain C# (no engine objects), so it is unit-tested.
/// </summary>
/// <param name="restartKey">The key bound to <c>dev_restart</c>, as shown to the developer.</param>
public sealed class DevStatsText(string restartKey)
{
    /// <summary>Seconds between refreshes. A dev-tool setting, not game tuning.</summary>
    public const double RefreshSeconds = 0.5;

    private double _sinceRefresh = RefreshSeconds;

    /// <summary>The current text; empty until the first refresh.</summary>
    public string Text { get; private set; } = string.Empty;

    /// <summary>
    /// Advances the refresh timer. Returns true, with <see cref="Text"/> rebuilt, on the first call and then
    /// once every <see cref="RefreshSeconds"/>.
    /// </summary>
    /// <param name="deltaSeconds">Time since the last call.</param>
    /// <param name="framesPerSecond">The engine's measured frame rate.</param>
    public bool Update(double deltaSeconds, double framesPerSecond)
    {
        _sinceRefresh += deltaSeconds;
        if (_sinceRefresh < RefreshSeconds)
        {
            return false;
        }

        _sinceRefresh = 0;
        Text = string.Create(CultureInfo.InvariantCulture, $"FPS {framesPerSecond:0}\n[{restartKey}] restart");
        return true;
    }
}
