using System;

namespace Game.Features.Input;

/// <summary>
/// Tracks which device the player last used. Presses always count; motion only counts at or above
/// its threshold, so mouse jitter or stick drift doesn't flip the device. Pure logic.
/// </summary>
public sealed class InputDeviceTracker
{
    private readonly float _mouseMotionThreshold;
    private readonly float _stickThreshold;

    public InputDeviceTracker(float mouseMotionThreshold, float stickThreshold)
    {
        if (!float.IsFinite(mouseMotionThreshold) || mouseMotionThreshold < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(mouseMotionThreshold), mouseMotionThreshold, "Must be finite and not negative.");
        }

        if (!float.IsFinite(stickThreshold) || stickThreshold < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(stickThreshold), stickThreshold, "Must be finite and not negative.");
        }

        _mouseMotionThreshold = mouseMotionThreshold;
        _stickThreshold = stickThreshold;
    }

    /// <summary>Raised once each time <see cref="Current"/> changes.</summary>
    public event Action<InputDevice>? Changed;

    public InputDevice Current { get; private set; } = InputDevice.KeyboardMouse;

    /// <summary>A button or key press from <paramref name="device"/>: always counts. Returns true if <see cref="Current"/> changed.</summary>
    public bool ObservePress(InputDevice device) => Switch(device);

    /// <summary>
    /// Motion of size <paramref name="magnitude"/> from <paramref name="device"/>: counts only at or above
    /// that device's threshold. Returns true if <see cref="Current"/> changed.
    /// </summary>
    public bool Observe(InputDevice device, float magnitude)
    {
        var threshold = device == InputDevice.Controller ? _stickThreshold : _mouseMotionThreshold;
        return magnitude > 0f && magnitude >= threshold && Switch(device);
    }

    private bool Switch(InputDevice device)
    {
        if (device == Current)
        {
            return false;
        }

        Current = device;
        Changed?.Invoke(device);
        return true;
    }
}
