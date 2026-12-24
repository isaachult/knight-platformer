using Godot;

namespace Game.Features.Input;

/// <summary>Feeds raw input events to an <see cref="InputDeviceTracker"/>. No logic of its own.</summary>
public partial class InputDevices : Node
{
    private InputDeviceTracker? _tracker;

    public InputDevices()
    {
        // Pausable nodes get no _Input while the tree is paused; the device must still switch in a pause menu.
        ProcessMode = ProcessModeEnum.Always;
    }

    /// <summary>Set before the node enters the tree.</summary>
    public InputDeviceTracker Tracker
    {
        get => _tracker ?? throw new System.InvalidOperationException("Tracker is not set.");
        set => _tracker = value;
    }

    public override void _Input(InputEvent @event)
    {
        if (_tracker is null)
        {
            return;
        }

        switch (@event)
        {
            case InputEventKey { Pressed: true }:
            case InputEventMouseButton { Pressed: true }:
                _tracker.ObservePress(InputDevice.KeyboardMouse);
                break;
            case InputEventMouseMotion motion:
                _tracker.Observe(InputDevice.KeyboardMouse, motion.ScreenRelative.Length());
                break;
            case InputEventJoypadButton { Pressed: true }:
                _tracker.ObservePress(InputDevice.Controller);
                break;
            case InputEventJoypadMotion axis:
                _tracker.Observe(InputDevice.Controller, Mathf.Abs(axis.AxisValue));
                break;
        }
    }
}
