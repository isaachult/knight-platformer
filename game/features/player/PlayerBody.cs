using Game.Adapters;
using Game.App;
using Game.Domain.Combat;
using Game.Domain.Shared.Stats;
using Game.Features.Camera;
using Game.Features.Combat;
using Game.Features.Input;
using Game.Domain.Combat.Contracts;
using Godot;

namespace Game.Features.Player;

/// <summary>
/// The player's body: moves on the ground plane with the movement actions, collides with walls, and turns
/// its <see cref="Visual"/> toward the aim (cursor or right stick). Speed, acceleration and deceleration are
/// read from the attached combatant's stats every physics frame, so modifiers apply. The dodge action starts a
/// dodge through the encounter (stamina, invulnerability) and moves the body at a constant speed for its
/// duration, toward the movement input or else the facing. With a <see cref="Weapon"/>, attacks slow the body
/// (the weapon's move factor) and lock its facing; a dodge can cancel an attack only during its recovery. A
/// dead player stops and lies down. Does nothing until <see cref="Attach"/> is called.
/// </summary>
public partial class PlayerBody : CharacterBody3D, ICameraTarget
{
    // A body lying down when its combatant is dead: a quarter turn about its own X axis.
    private const float DownPitch = Mathf.Pi / 2f;

    private Combatant? _combatant;
    private Encounter? _encounter;
    private InputDeviceTracker? _devices;
    private Vector2 _dodgeDirection;
    private bool _wasDodging;
    private readonly Knockback _knockback = new();
    private Vector2 _lastPush;

    /// <summary>The model that turns to face the aim; the collision shape doesn't turn.</summary>
    [Export]
    public Node3D Visual { get; set; } = null!;

    /// <summary>How fast knockback fades; set from the hit feedback settings.</summary>
    public float KnockbackHalfLife { get; set; }

    /// <summary>The player's weapon; optional (no attacks without it).</summary>
    [Export]
    public PlayerWeapon? Weapon { get; set; }

    /// <summary>Where the player can be hit; its combatant is set in <see cref="Attach"/>.</summary>
    [Export]
    public Hurtbox Hurtbox { get; set; } = null!;

    /// <summary>Which way the player faces on the plane (unit vector); attacks will go this way.</summary>
    public Vector2 Facing { get; private set; } = PlayerFacing.Initial;

    /// <inheritdoc />
    public Vector2 AimDirection => Facing;

    /// <inheritdoc />
    public bool AimsWithCursor => _devices?.Current == InputDevice.KeyboardMouse;

    /// <summary>
    /// Connects the body to its combatant, the encounter it is in (for dodges) and the device tracker, and makes
    /// the hurtbox hit that combatant. Call before the first physics frame.
    /// </summary>
    public void Attach(Combatant combatant, Encounter encounter, InputDeviceTracker devices)
    {
        _combatant = combatant;
        _encounter = encounter;
        _devices = devices;
        if (Hurtbox is not null)
        {
            Hurtbox.Combatant = combatant.Id;
            Hurtbox.HitTaken += OnHitTaken;
        }
    }

    public override void _Ready()
    {
        if (Visual is null || Hurtbox is null)
        {
            GD.PushError($"{Name}: {nameof(Visual)} and {nameof(Hurtbox)} must be set; the player is disabled.");
            SetPhysicsProcess(false);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_combatant is null || _encounter is null || _devices is null)
        {
            return;
        }

        if (_combatant.IsDead)
        {
            // The killing blow's push still slides the body.
            Weapon?.Stop();
            _knockback.Step((float)delta, KnockbackHalfLife);
            Velocity = _knockback.Velocity.FromPlane();
            MoveAndSlide();
            Visual.Rotation = new Vector3(DownPitch, Visual.Rotation.Y, 0f);
            return;
        }

        var stats = _combatant.Stats;
        var input = Godot.Input.GetVector(InputActionNames.MoveLeft, InputActionNames.MoveRight, InputActionNames.MoveUp, InputActionNames.MoveDown);
        var sequence = Weapon?.Sequence;
        var canDodge = sequence is null || !sequence.IsAttacking || sequence.CanCancel;
        if (canDodge && Godot.Input.IsActionJustPressed(InputActionNames.Dodge) && _encounter.TryStartDodge(_combatant.Id))
        {
            Weapon?.Stop();
            _dodgeDirection = PlayerDodge.Direction(input, Facing);
        }

        var dodging = _combatant.IsDodging;
        var attacking = sequence is not null && sequence.IsAttacking;
        var moveSpeed = stats.Value(CoreStats.MoveSpeed) * (attacking ? sequence!.Weapon.MoveFactorWhileAttacking : 1f);

        // Walking works on the body's own velocity, without last frame's knockback push. A finished dodge hands
        // over at no more than walking speed, so it covers dodge_distance, not more.
        var own = Velocity.ToPlane() - _lastPush;
        var current = _wasDodging && !dodging ? own.LimitLength(moveSpeed) : own;
        _wasDodging = dodging;
        var velocity = dodging
            ? _dodgeDirection * PlayerDodge.Speed(stats.Value(CoreStats.DodgeDistance), stats.Value(CoreStats.DodgeDuration))
            : PlayerMotion.Step(
                current,
                input,
                moveSpeed,
                stats.Value(CoreStats.MoveAcceleration),
                stats.Value(CoreStats.MoveDeceleration),
                (float)delta);
        _knockback.Step((float)delta, KnockbackHalfLife);
        _lastPush = _knockback.Velocity;
        Velocity = (velocity + _lastPush).FromPlane();
        MoveAndSlide();

        // In floating mode MoveAndSlide leaves the part of the velocity that pushed into a wall in Velocity;
        // keep only what the body actually moved, so backing off a wall responds at once.
        Velocity = GetRealVelocity().ToPlane().FromPlane();

        // Each swing takes the aim when it starts and keeps it; otherwise the body follows the aim.
        var aim = ResolveFacing(input);
        if (!dodging)
        {
            Weapon?.Step((float)delta, aim);
        }

        Facing = Weapon is { Sequence.IsAttacking: true } ? Weapon.SwingFacing : aim;

        Visual.Rotation = new Vector3(0f, PlayerFacing.YawFor(Facing), 0f);
    }

    private void OnHitTaken(HitResult result, Vector2 direction) => _knockback.Add(direction, result.Knockback);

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
