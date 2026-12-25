using Game.Adapters;
using Game.App;
using Game.Domain.Combat;
using Game.Domain.Shared.Stats;
using Game.Features.Camera;
using Game.Features.Input;
using Godot;

namespace Game.Features.Player;

/// <summary>
/// The player's body: moves on the ground plane with the movement actions, collides with walls, and turns
/// its <see cref="Visual"/> toward the aim (cursor or right stick). Speed, acceleration and deceleration are
/// read from the attached combatant's stats every physics frame, so modifiers apply. Does nothing until
/// <see cref="Attach"/> is called.
/// </summary>
public partial class PlayerBody : CharacterBody3D, ICameraTarget
{
    private Combatant? _combatant;
    private InputDeviceTracker? _devices;

    /// <summary>The model that turns to face the aim; the collision shape doesn't turn.</summary>
    [Export]
    public Node3D Visual { get; set; } = null!;

    /// <summary>Which way the player faces on the plane (unit vector); attacks will go this way.</summary>
    public Vector2 Facing { get; private set; } = PlayerFacing.Initial;

    /// <inheritdoc />
    public Vector2 AimDirection => Facing;

    /// <inheritdoc />
    public bool AimsWithCursor => _devices?.Current == InputDevice.KeyboardMouse;

    /// <summary>Connects the body to its combatant and to the device tracker. Call before the first physics frame.</summary>
    public void Attach(Combatant combatant, InputDeviceTracker devices)
    {
        _combatant = combatant;
        _devices = devices;
    }

    public override void _Ready()
    {
        if (Visual is null)
        {
            GD.PushError($"{Name}: {nameof(Visual)} is not set; the player is disabled.");
            SetPhysicsProcess(false);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_combatant is null || _devices is null)
        {
            return;
        }

        var stats = _combatant.Stats;
        var input = Godot.Input.GetVector(InputActionNames.MoveLeft, InputActionNames.MoveRight, InputActionNames.MoveUp, InputActionNames.MoveDown);
        var velocity = PlayerMotion.Step(
            Velocity.ToPlane(),
            input,
            stats.Value(CoreStats.MoveSpeed),
            stats.Value(CoreStats.MoveAcceleration),
            stats.Value(CoreStats.MoveDeceleration),
            (float)delta);
        Velocity = velocity.FromPlane();
        MoveAndSlide();

        // In floating mode MoveAndSlide leaves the part of the velocity that pushed into a wall in Velocity;
        // keep only what the body actually moved, so backing off a wall responds at once.
        Velocity = GetRealVelocity().ToPlane().FromPlane();

        Facing = ResolveFacing(input);
        Visual.Rotation = new Vector3(0f, PlayerFacing.YawFor(Facing), 0f);
    }

    private Vector2 ResolveFacing(Vector2 moveInput)
    {
        var cursorOnGround = false;
        var cursorPoint = Vector2.Zero;
        var camera = GetViewport().GetCamera3D();
        if (camera is not null && _devices!.Current == InputDevice.KeyboardMouse)
        {
            var mouse = GetViewport().GetMousePosition();
            cursorOnGround = AimMath.TryGroundPoint(camera.ProjectRayOrigin(mouse), camera.ProjectRayNormal(mouse), out var hit);
            cursorPoint = hit.ToPlane();
        }

        var stick = Godot.Input.GetVector(InputActionNames.AimLeft, InputActionNames.AimRight, InputActionNames.AimUp, InputActionNames.AimDown);
        return PlayerFacing.Resolve(_devices!.Current, cursorOnGround, cursorPoint, GlobalPosition.ToPlane(), stick, moveInput, Facing);
    }
}
