using System.Globalization;

namespace Game.Features.Dev;

/// <summary>
/// The dev overlay's text, refreshed a few times a second rather than every frame, so the debug label
/// doesn't build a string per frame. Plain C# (no engine objects), so it is unit-tested.
/// </summary>
/// <param name="restartKey">The key bound to <c>dev_restart</c>, as shown to the developer.</param>
/// <param name="cameraPresetKey">The key bound to <c>dev_camera_preset</c>.</param>
public sealed class DevStatsText(string restartKey, string cameraPresetKey)
{
    /// <summary>Seconds between refreshes: often enough to see a dodge. A dev-tool setting, not game tuning.</summary>
    public const double RefreshSeconds = 0.1;

    private double _sinceRefresh = RefreshSeconds;

    /// <summary>The current text; empty until the first refresh.</summary>
    public string Text { get; private set; } = string.Empty;

    /// <summary>The camera preset's name to show; empty hides the camera line. Shown from the next refresh.</summary>
    public string CameraPreset { get; set; } = string.Empty;

    private bool _hasPlayer;
    private int _health;
    private int _maxHealth;
    private float _stamina;
    private float _maxStamina;
    private bool _dodging;
    private bool _invulnerable;

    /// <summary>The player's state to show from the next refresh. Stores values only (called every frame).</summary>
    public void SetPlayer(int health, int maxHealth, float stamina, float maxStamina, bool dodging, bool invulnerable)
    {
        _hasPlayer = true;
        _health = health;
        _maxHealth = maxHealth;
        _stamina = stamina;
        _maxStamina = maxStamina;
        _dodging = dodging;
        _invulnerable = invulnerable;
    }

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
        var camera = CameraPreset.Length == 0
            ? string.Empty
            : string.Create(CultureInfo.InvariantCulture, $"\n[{cameraPresetKey}] camera: {CameraPreset}");
        var player = _hasPlayer ? PlayerLine() : string.Empty;
        Text = string.Create(CultureInfo.InvariantCulture, $"FPS {framesPerSecond:0}\n[{restartKey}] restart{camera}{player}");
        return true;
    }

    private string PlayerLine()
    {
        var state = _health == 0 ? "  defeated" : (_dodging ? "  dodging" : string.Empty) + (_invulnerable ? "  invulnerable" : string.Empty);
        return string.Create(CultureInfo.InvariantCulture, $"\nHP {_health}/{_maxHealth}  stamina {_stamina:0}/{_maxStamina:0}{state}");
    }
}
