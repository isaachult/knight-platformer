using System.Collections.Generic;
using Game.Adapters;
using Game.App;
using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Game.Domain.Combat.Weapons;
using Game.Domain.Shared.Stats;
using Game.Features.Camera;
using Game.Features.Combat;
using Game.Features.Input;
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
    private Vector2 _ownVelocity;
    private bool _cursorOnGround;
    private Vector2 _cursorPoint;
    private Vector2 _stick;
    private Vector2 _unassistedAim = PlayerFacing.Initial;
    private readonly LureDot _lureDot = new();
    private readonly RayCast3D _lureRay = new() { TopLevel = true, Enabled = false, CollisionMask = PhysicsLayers.World };

    /// <summary>The model that turns to face the aim; the collision shape doesn't turn.</summary>
    [Export]
    public Node3D Visual { get; set; } = null!;

    /// <summary>Controller aim assist tuning; off by default.</summary>
    public AimAssistSettings AimAssist { get; set; }

    /// <summary>What aim assist can pull toward (the enemies); empty by default.</summary>
    public IReadOnlyList<IAimTarget> AimTargets { get; set; } = [];

    /// <summary>How fast knockback fades; set from the hit feedback settings.</summary>
    public float KnockbackHalfLife { get; set; }

    /// <summary>The frame-by-frame sprite; optional (a model without one just turns with <see cref="Visual"/>).</summary>
    [Export]
    public PlayerSprite? Sprite { get; set; }

    /// <summary>The player's weapon; optional (no attacks without it).</summary>
    [Export]
    public PlayerWeapon? Weapon { get; set; }

    /// <summary>
    /// The player's heal charges (<c>use_heal_charge</c>): while one is in use the body moves at
    /// <c>stat.heal_move_factor</c> and can't attack; dodging or taking damage interrupts it. Null: no healing.
    /// </summary>
    public HealCharges? HealCharges { get; set; }

    /// <summary>
    /// The player's skill slots: <c>skill_1</c>, <c>skill_2</c> use the first two (slots past the bound actions can't be
    /// used yet). A skill is used along the aim, when the body could dodge (not mid-swing, except to cancel recovery),
    /// and not while dodging or healing. Null: no skills.
    /// </summary>
    public SkillSlots? Skills { get; set; }

    /// <summary>
    /// The player's lure (<c>lure</c>, held): its point follows the cursor's ground point, or the aim times its range on
    /// a stick. Enemies read it (<see cref="Lure.TryPull"/>) after this body moves. Null: no lure.
    /// </summary>
    public Lure? Lure { get; set; }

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
        AddChild(_lureDot);
        AddChild(_lureRay);
        if (Visual is null || Hurtbox is null)
        {
            GD.PushError($"{Name}: {nameof(Visual)} and {nameof(Hurtbox)} must be set; the player is disabled.");
            SetPhysicsProcess(false);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        // A zero step (hitstop at time scale 0) moves nothing; MoveAndSlide would divide by it.
        if (_combatant is null || _encounter is null || _devices is null || delta <= 0)
        {
            return;
        }

        if (_combatant.IsDead)
        {
            // The killing blow's push still slides the body.
            Weapon?.Stop();
            _knockback.Step((float)delta, KnockbackHalfLife);
            _ownVelocity = Vector2.Zero;
            Velocity = _knockback.Velocity.FromPlane();
            MoveAndSlide();
            BlockAtWalls();
            Visual.Rotation = new Vector3(DownPitch, Visual.Rotation.Y, 0f);
            Sprite?.Show(PlayerPose.Down, AttackPhase.Idle, Facing.X, 0f, 0f);
            StepLure((float)delta, Vector2.Zero);
            return;
        }

        var stats = _combatant.Stats;
        var input = Godot.Input.GetVector(InputActionNames.MoveLeft, InputActionNames.MoveRight, InputActionNames.MoveUp, InputActionNames.MoveDown);
        var sequence = Weapon?.Sequence;
        var canDodge = sequence is null || !sequence.IsAttacking || sequence.CanCancel;
        if (canDodge && Godot.Input.IsActionJustPressed(InputActionNames.Dodge) && _encounter.TryStartDodge(_combatant.Id))
        {
            Weapon?.Stop();
            _knockback.Clear();
            _dodgeDirection = PlayerDodge.Direction(input, Facing);
        }

        var attacking = sequence is not null && sequence.IsAttacking;
        if (HealCharges is { } charges)
        {
            // Not mid-swing; a dodge or damage interrupts the use (in the domain).
            if (!attacking && Godot.Input.IsActionJustPressed(InputActionNames.UseHealCharge))
            {
                charges.TryStart();
            }

            // Enemy hitboxes run after this body in the frame, so a hit in the frame a use finishes lands after
            // the heal; any earlier hit interrupts it here. Keep the player before the enemies in the scene.
            charges.Tick((float)delta);
        }

        var healing = HealCharges is { IsUsing: true };
        var dodging = _combatant.IsDodging;

        var moveSpeed = stats.Value(CoreStats.MoveSpeed)
            * (attacking ? sequence!.Weapon.MoveFactorWhileAttacking : 1f)
            * (healing ? stats.Value(CoreStats.HealMoveFactor) : 1f);

        // Walking works on the body's own velocity, kept apart from the knockback push. A finished dodge hands
        // over at no more than walking speed, so it covers dodge_distance, not more.
        var current = _wasDodging && !dodging ? _ownVelocity.LimitLength(moveSpeed) : _ownVelocity;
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
        Velocity = (velocity + _knockback.Velocity).FromPlane();
        MoveAndSlide();
        _ownVelocity = velocity;
        BlockAtWalls();

        // Each swing takes the aim when it starts and keeps it; otherwise the body follows the aim.
        var aim = ResolveFacing(input);
        if (Skills is { } skills)
        {
            // This frame's aim, not Facing: a swing locks Facing, and a skill may cancel its recovery.
            skills.Tick((float)delta);
            if (canDodge && !dodging && !healing)
            {
                UseSkills(skills, aim);
            }
        }

        // No attacks while using a heal charge (the combo window still runs out).
        if (!dodging)
        {
            Weapon?.Step((float)delta, aim, acceptInput: !healing);
        }

        Facing = Weapon is { Sequence.IsAttacking: true } ? Weapon.SwingFacing : aim;

        Visual.Rotation = new Vector3(0f, PlayerFacing.YawFor(Facing), 0f);
        if (Sprite is not null)
        {
            var swinging = Weapon is { Sequence.IsAttacking: true };
            var speed = _ownVelocity.Length();
            var pose = PlayerPoses.Choose(false, dodging, healing, swinging, speed, Sprite.RunThreshold);
            Sprite.Show(pose, Weapon?.Sequence?.Phase ?? AttackPhase.Idle, Facing.X, speed, moveSpeed);
        }
        // The lure follows the player's own aim: aim assist would snap the point onto enemies.
        StepLure((float)delta, _unassistedAim);
    }

    // The dead never shine (the domain says so); the step still runs so the battery and the dot keep up.
    // Mouse: the cursor's ground point. Stick: along the aim, as far as the stick is tilted (full tilt = full range;
    // released, full range). The domain pulls it in to the range; the walls stop it here (a point behind a wall would
    // pull enemies into the wall).
    private void StepLure(float delta, Vector2 aim)
    {
        if (Lure is null)
        {
            return;
        }

        var origin = GlobalPosition.ToPlane();
        var tilt = _stick == Vector2.Zero ? 1f : Mathf.Min(_stick.Length(), 1f);
        var aimPoint = _cursorOnGround && _devices!.Current == InputDevice.KeyboardMouse ? _cursorPoint : origin + (aim * Lure.Range * tilt);
        var held = Godot.Input.IsActionPressed(InputActionNames.Lure);
        if (held && !Lure.IsLocked)
        {
            aimPoint = StopAtWalls(origin, LureAimClamp(origin, aimPoint));
        }

        Lure.Step(delta, held, origin.ToNumerics(), aimPoint.ToNumerics());
        _lureDot.ShowAt(Lure.IsShining, Lure.Point);
    }

    private Vector2 LureAimClamp(Vector2 origin, Vector2 aimPoint) =>
        Game.Domain.Combat.LureAim.Point(origin.ToNumerics(), aimPoint.ToNumerics(), Lure!.Range).ToPlane();

    // The first static body (a wall) between the player and the point; bodies of enemies don't stop it. A short step
    // back off the wall keeps the point inside the room. Detection numbers, not tuning.
    private Vector2 StopAtWalls(Vector2 origin, Vector2 point)
    {
        const float RayHeight = 0.5f;
        const float WallMargin = 0.3f;
        const int MaxSkips = 8;
        var offset = point - origin;
        if (offset.LengthSquared() < 1e-6f)
        {
            return point;
        }

        _lureRay.GlobalPosition = origin.FromPlane() + (Vector3.Up * RayHeight);
        _lureRay.TargetPosition = offset.FromPlane();
        // Too many bodies in the way to see the wall: the player's own spot is safe.
        var result = origin;
        for (var i = 0; i < MaxSkips; i++)
        {
            _lureRay.ForceRaycastUpdate();
            if (!_lureRay.IsColliding())
            {
                result = point;
                break;
            }

            if (_lureRay.GetCollider() is StaticBody3D)
            {
                var hit = _lureRay.GetCollisionPoint().ToPlane();
                var direction = offset.Normalized();
                result = origin + (direction * Mathf.Max(0f, origin.DistanceTo(hit) - WallMargin));
                break;
            }

            if (_lureRay.GetCollider() is CollisionObject3D other)
            {
                _lureRay.AddException(other);
            }
            else
            {
                break;
            }
        }

        _lureRay.ClearExceptions();
        return result;
    }

    private static readonly StringName[] SkillActions = [InputActionNames.Skill1, InputActionNames.Skill2];

    // The first skill whose action was pressed this frame, along this frame's aim.
    private void UseSkills(SkillSlots skills, Vector2 aim)
    {
        for (var i = 0; i < SkillActions.Length && i < skills.Count; i++)
        {
            if (Godot.Input.IsActionJustPressed(SkillActions[i])
                && skills.TryUse(i, GlobalPosition.ToNumerics(), aim.ToNumerics()))
            {
                // A skill ends the swing's recovery, like a dodge.
                Weapon?.Stop();
                return;
            }
        }
    }

    private void OnHitTaken(HitResult result, Vector2 direction) => _knockback.Add(direction, result.Knockback);

    // What a wall stopped is gone, from both the body's own velocity and the push (floating mode: every collision is a
    // wall). Otherwise backing off a wall would lag, and a push into a wall would come back as a bounce.
    private void BlockAtWalls()
    {
        if (IsOnWall())
        {
            var normal = GetWallNormal().ToPlane().Normalized();
            _ownVelocity = Knockback.WithoutInto(_ownVelocity, normal);
            _knockback.Block(normal);
        }

        Velocity = (_ownVelocity + _knockback.Velocity).FromPlane();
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

        _cursorOnGround = cursorOnGround;
        _cursorPoint = cursorPoint;
        var stick = Godot.Input.GetVector(InputActionNames.AimLeft, InputActionNames.AimRight, InputActionNames.AimUp, InputActionNames.AimDown);
        _stick = stick;
        var facing = PlayerFacing.Resolve(_devices!.Current, cursorOnGround, cursorPoint, GlobalPosition.ToPlane(), stick, moveInput, Facing);
        _unassistedAim = facing;
        if (!Input.AimAssist.Applies(_devices.Current, AimAssist, stick, moveInput))
        {
            return facing;
        }

        var assist = new AimAssist(facing, GlobalPosition.ToPlane(), AimAssist);
        for (var i = 0; i < AimTargets.Count; i++)
        {
            var target = AimTargets[i];
            if (target.CanBeAimedAt)
            {
                assist.Consider(target.AimPoint.ToPlane());
            }
        }

        return assist.Result();
    }
}
