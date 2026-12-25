using System;
using Godot;

namespace Game.Features.Input;

/// <summary>Controller aim assist tuning (from <c>input_settings.tres</c>).</summary>
/// <param name="Enabled">Whether aim assist is on.</param>
/// <param name="ConeDegrees">Half-angle of the cone around the aim in which a target pulls it.</param>
/// <param name="Range">How far a target can be and still pull, in metres.</param>
/// <param name="Strength">How much of the angle to the target the aim turns by (0 none, 1 straight at it).</param>
public readonly record struct AimAssistSettings(bool Enabled, float ConeDegrees, float Range, float Strength)
{
    /// <summary>No aim assist.</summary>
    public static AimAssistSettings Off => default;

    /// <summary>Whether the values are usable (finite): cone 0 to 90°, range 0 or more, strength 0 to 1.</summary>
    public bool IsValid =>
        float.IsFinite(ConeDegrees) && ConeDegrees is >= 0f and <= 90f
        && float.IsFinite(Range) && Range >= 0f
        && float.IsFinite(Strength) && Strength is >= 0f and <= 1f;
}

/// <summary>
/// Light controller aim assist: bends the aim toward the target closest to it in angle, among targets inside a
/// cone and range. Feed the candidates with <see cref="Consider"/>, then read <see cref="Result"/>. A struct, so
/// a frame's search allocates nothing. Plain C# with Godot value types, so it is unit-tested.
/// </summary>
public struct AimAssist
{
    private readonly Vector2 _aim;
    private readonly Vector2 _position;
    private readonly AimAssistSettings _settings;
    private readonly float _cone;
    private float _bestAngle;
    private Vector2 _bestDirection;

    /// <summary>
    /// Whether to assist this frame: on, on the controller (the mouse aims exactly at the cursor), and only while
    /// the stick or movement gives a direction. With no input the facing is last frame's, already assisted;
    /// assisting it again would pull it further every frame until it locks onto the target.
    /// </summary>
    public static bool Applies(InputDevice device, AimAssistSettings settings, Vector2 stick, Vector2 moveInput) =>
        settings.Enabled && device == InputDevice.Controller && (stick != Vector2.Zero || moveInput != Vector2.Zero);

    /// <summary>Starts a search around <paramref name="aim"/> (a unit vector) from <paramref name="position"/>.</summary>
    public AimAssist(Vector2 aim, Vector2 position, AimAssistSettings settings)
    {
        _aim = aim;
        _position = position;
        _settings = settings;
        _cone = Mathf.DegToRad(settings.ConeDegrees);
        _bestAngle = float.MaxValue;
        _bestDirection = Vector2.Zero;
    }

    /// <summary>Offers a target's position on the plane.</summary>
    public void Consider(Vector2 target)
    {
        if (!_settings.Enabled)
        {
            return;
        }

        var offset = target - _position;
        var distance = offset.Length();
        if (distance < 1e-4f || distance > _settings.Range)
        {
            return;
        }

        var direction = offset / distance;
        var angle = Math.Abs(_aim.AngleTo(direction));
        if (angle <= _cone && angle < _bestAngle)
        {
            _bestAngle = angle;
            _bestDirection = direction;
        }
    }

    /// <summary>The assisted aim: turned toward the best target by <see cref="AimAssistSettings.Strength"/>, or the aim unchanged.</summary>
    public readonly Vector2 Result()
    {
        if (_bestDirection == Vector2.Zero || _settings.Strength <= 0f)
        {
            return _aim;
        }

        return _aim.Rotated(_aim.AngleTo(_bestDirection) * _settings.Strength).Normalized();
    }
}
