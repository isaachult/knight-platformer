using Godot;

namespace Game.Features.Camera;

/// <summary>
/// Screen shake as "trauma" between 0 and 1: events add to it, it decays at a steady rate, and the shake's
/// size grows with its square, so small knocks barely move the camera and big ones jolt it. The wobble is a
/// sum of sines (smooth and repeatable, no randomness). Plain C# (no engine objects), so it is unit-tested.
/// </summary>
public sealed class ScreenShake
{
    // Second sine per axis, at a frequency ratio that never lines up with the first, so the wobble doesn't
    // repeat visibly. Shape constants, not tuning: the size and speed come from the camera settings.
    private const float SecondRatio = 2.31f;
    private const float PhaseY = 1.7f;
    private const float PhaseSecond = 0.9f;

    private float _time;

    /// <summary>The current trauma, 0 to 1.</summary>
    public float Trauma { get; private set; }

    /// <summary>Adds <paramref name="amount"/> to the trauma (capped at 1). Negative or non-finite amounts are ignored.</summary>
    public void Add(float amount)
    {
        if (float.IsFinite(amount) && amount > 0f)
        {
            Trauma = Mathf.Min(1f, Trauma + amount);
        }
    }

    /// <summary>
    /// Advances time and decays the trauma by <paramref name="decayPerSecond"/> × dt, then returns the
    /// shake offset in the camera's screen plane (x right, y up), at most <paramref name="maxOffset"/> on each axis.
    /// </summary>
    public Vector2 Update(float deltaSeconds, float decayPerSecond, float maxOffset, float frequency)
    {
        if (deltaSeconds > 0f)
        {
            _time += deltaSeconds;
            Trauma = Mathf.Max(0f, Trauma - (decayPerSecond * deltaSeconds));
        }

        if (Trauma <= 0f)
        {
            // Restart the wobble's clock when the shake ends, so it never grows large enough to lose precision.
            _time = 0f;
            return Vector2.Zero;
        }

        var size = Trauma * Trauma * maxOffset;
        var t = _time * frequency * Mathf.Tau;
        var x = (Mathf.Sin(t) + Mathf.Sin((t * SecondRatio) + PhaseSecond)) * 0.5f;
        var y = (Mathf.Sin(t + PhaseY) + Mathf.Sin((t * SecondRatio) + PhaseY + PhaseSecond)) * 0.5f;
        return new Vector2(x, y) * size;
    }
}
