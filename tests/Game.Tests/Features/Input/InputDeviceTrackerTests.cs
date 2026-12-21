using System;
using Game.Features.Input;

namespace Game.Tests.Features.Input;

public class InputDeviceTrackerTests
{
    private static InputDeviceTracker Make() => new(mouseMotionThreshold: 4f, stickThreshold: 0.2f);

    [Fact]
    public void Starts_on_keyboard_and_mouse()
    {
        Assert.Equal(InputDevice.KeyboardMouse, Make().Current);
    }

    [Fact]
    public void Mouse_jitter_does_not_switch_back()
    {
        var tracker = Make();
        tracker.ObservePress(InputDevice.Controller);

        Assert.False(tracker.Observe(InputDevice.KeyboardMouse, 3.9f));
        Assert.Equal(InputDevice.Controller, tracker.Current);
    }

    [Fact]
    public void Large_mouse_motion_switches()
    {
        var tracker = Make();
        tracker.ObservePress(InputDevice.Controller);

        Assert.True(tracker.Observe(InputDevice.KeyboardMouse, 4f));
        Assert.Equal(InputDevice.KeyboardMouse, tracker.Current);
    }

    [Fact]
    public void Small_stick_motion_does_not_switch()
    {
        var tracker = Make();

        Assert.False(tracker.Observe(InputDevice.Controller, 0.1f));
        Assert.Equal(InputDevice.KeyboardMouse, tracker.Current);
    }

    [Fact]
    public void Stick_motion_at_the_threshold_switches()
    {
        var tracker = Make();

        Assert.True(tracker.Observe(InputDevice.Controller, 0.2f));
    }

    [Fact]
    public void A_press_always_switches()
    {
        var tracker = Make();

        Assert.True(tracker.ObservePress(InputDevice.Controller));
        Assert.True(tracker.ObservePress(InputDevice.KeyboardMouse));
    }

    [Fact]
    public void Same_device_is_not_a_change()
    {
        var tracker = Make();

        Assert.False(tracker.ObservePress(InputDevice.KeyboardMouse));
    }

    [Fact]
    public void Changed_is_raised_once_per_switch()
    {
        var tracker = Make();
        var seen = new System.Collections.Generic.List<InputDevice>();
        tracker.Changed += seen.Add;

        tracker.ObservePress(InputDevice.Controller);
        tracker.Observe(InputDevice.Controller, 0.9f);
        tracker.ObservePress(InputDevice.Controller);
        tracker.ObservePress(InputDevice.KeyboardMouse);

        Assert.Equal(new[] { InputDevice.Controller, InputDevice.KeyboardMouse }, seen);
    }

    [Theory]
    [InlineData(-1f, 0.2f)]
    [InlineData(4f, -0.1f)]
    [InlineData(float.NaN, 0.2f)]
    [InlineData(4f, float.PositiveInfinity)]
    public void Bad_thresholds_are_rejected(float mouse, float stick)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new InputDeviceTracker(mouse, stick));
    }
}
