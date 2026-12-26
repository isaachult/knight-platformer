using System;
using Game.Adapters;
using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Game.Domain.Combat.Effects;
using Game.Domain.Combat.Enemies;
using Game.Domain.Content;
using Game.Domain.Shared.Stats;
using Game.Features.Combat;
using Game.Features.Input;
using Game.Features.Player;
using Godot;

namespace Game.Features.Enemies;

/// <summary>
/// An enemy in the scene: a body that follows its <see cref="EnemyBrain"/> (approach, telegraphed attack,
/// recover), moves with its movement stats, and shows its attack through an <see cref="AttackArea"/>.
/// Sized by <see cref="EnemyDefinition.Size"/>. A dead enemy lies down and stops colliding with bodies.
/// Does nothing until <see cref="Spawn"/> is called.
/// </summary>
public partial class EnemyBody : CharacterBody3D, IAimTarget
{
    private const float DownPitch = Mathf.Pi / 2f;

    // "Blocked": moving at less than this share of the speed it tried to walk at (a detection threshold, not tuning).
    private const float BlockedSpeedShare = 0.25f;
    private static readonly NodePath HurtboxShapeName = "Shape";

    private Combatant? _combatant;
    private Combatant? _targetCombatant;
    private Node3D? _target;
    private EnemyBrain? _brain;
    private EnemyDefinition? _enemy;
    private int _configuredSwing;
    private int _firedShot;
    private Encounter? _encounter;
    private EffectList? _shot;
    private bool _laidDown;
    private readonly Knockback _knockback = new();
    private Vector2 _ownVelocity;
    private bool _blocked;
    private bool _wasLeaping;

    /// <summary>The model: scaled by size, turned toward the facing.</summary>
    [Export]
    public Node3D Visual { get; set; } = null!;

    /// <summary>The body's collision shape (a capsule at standard size).</summary>
    [Export]
    public CollisionShape3D Shape { get; set; } = null!;

    /// <summary>Where it can be hit (a cylinder at standard size).</summary>
    [Export]
    public Hurtbox Hurtbox { get; set; } = null!;

    /// <summary>Its attack's hitbox, swing and telegraph.</summary>
    [Export]
    public AttackArea Attack { get; set; } = null!;

    /// <summary>How fast knockback fades; set from the hit feedback settings.</summary>
    public float KnockbackHalfLife { get; set; }

    /// <inheritdoc />
    public Vector3 AimPoint => GlobalPosition;

    /// <inheritdoc />
    public bool CanBeAimedAt => _combatant is { IsDead: false } && IsInsideTree();

    /// <summary>The combatant, once spawned.</summary>
    public Combatant? Combatant => _combatant;

    /// <summary>Brings the enemy to life: who it is, what kind, and the encounter it fights in.</summary>
    public void Spawn(Combatant combatant, EnemyDefinition enemy, Encounter encounter)
    {
        ArgumentNullException.ThrowIfNull(combatant);
        ArgumentNullException.ThrowIfNull(enemy);
        ArgumentNullException.ThrowIfNull(encounter);
        if (Visual is null || Shape is null || Hurtbox is null || Attack is null)
        {
            return;
        }

        _combatant = combatant;
        _enemy = enemy;
        var id = combatant.Id;
        _brain = new EnemyBrain(enemy, cost => encounter.TrySpendStamina(id, cost));
        _encounter = encounter;
        _shot = null;
        if (enemy.Behaviour.Kind == EnemyBehaviourKind.Ranged
            && !EffectList.TryCreate([new SpawnEffect(enemy.Behaviour.Projectile)], enemy.Key.ToString(), out _shot, out _))
        {
            GD.PushError("EnemyBody: the ranged enemy's projectile isn't a valid ID.");
        }

        Hurtbox.Combatant = id;
        Hurtbox.HitTaken += OnHitTaken;
        Attack.Arm(encounter, id, Team.Enemy);
        ApplySize(enemy.Size);
    }

    /// <summary>Sets what it hunts: a body to chase and the combatant behind it (attacks stop when it dies).</summary>
    public void SetTarget(Node3D body, Combatant combatant)
    {
        _target = body;
        _targetCombatant = combatant;
    }

    public override void _PhysicsProcess(double delta)
    {
        // A zero step (hitstop at time scale 0) moves nothing; MoveAndSlide would divide by it.
        if (_combatant is null || _brain is null || _enemy is null || delta <= 0)
        {
            return;
        }

        _knockback.Step((float)delta, KnockbackHalfLife);
        if (_combatant.IsDead)
        {
            // The killing blow's push still slides the body.
            LieDown();
            _ownVelocity = Vector2.Zero;
            Velocity = _knockback.Velocity.FromPlane();
            MoveAndSlide();
            BlockAtWalls();
            return;
        }

        var position = GlobalPosition.ToNumerics();
        System.Numerics.Vector2? target = _target is not null && _targetCombatant is { IsDead: false }
            ? _target.GlobalPosition.ToNumerics()
            : null;
        LurePull? pull = Lure is { } lure && lure.TryPull(_enemy, position, out var lurePull) ? lurePull : null;
        _brain.Step((float)delta, position, target, pull, _blocked);

        var stats = _combatant.Stats;
        // Walking works on the body's own velocity, kept apart from the knockback push. A pounce's leap moves at
        // exactly its speed; the walk takes over again from there (decelerating) when the leap ends.
        var leap = _brain.LeapSpeed;
        if (leap <= 0f && _wasLeaping)
        {
            // The leap is over: recovery stands still, so the leap's speed doesn't carry into a slide.
            _ownVelocity = Vector2.Zero;
        }

        _wasLeaping = leap > 0f;
        var velocity = leap > 0f
            ? _brain.Facing.ToPlane() * leap
            : PlayerMotion.Step(
                _ownVelocity,
                _brain.MoveDirection.ToPlane(),
                stats.Value(CoreStats.MoveSpeed),
                stats.Value(CoreStats.MoveAcceleration),
                stats.Value(CoreStats.MoveDeceleration),
                (float)delta);
        Velocity = (velocity + _knockback.Velocity).FromPlane();
        MoveAndSlide();
        _ownVelocity = velocity;
        _blocked = IsBlocked(velocity);
        BlockAtWalls();

        var facing = _brain.Facing.ToPlane();
        if (_brain.SwingNumber != _configuredSwing)
        {
            _configuredSwing = _brain.SwingNumber;
            Attack.BeginSwing(_enemy.Attack, facing);
        }

        // A ranged enemy's shot is a projectile (below), not the melee hitbox: it only shows the telegraph, which content
        // sizes as the shot's lane (reach = range, a narrow width).
        var melee = _enemy.Behaviour.Kind != EnemyBehaviourKind.Ranged;
        Attack.ShowPhase(_brain.IsTelegraphing, melee && _brain.IsHitboxActive);

        // A ranged attack going active shoots its projectile along the facing locked at the wind-up (an effect, so
        // the room's projectile spawner builds it at the end of the frame).
        if (_brain.ShotNumber != _firedShot)
        {
            _firedShot = _brain.ShotNumber;
            if (_shot is not null && _encounter is not null)
            {
                _encounter.ApplyEffects(
                    _shot,
                    new EffectContext(_combatant.Id, Team.Enemy, _enemy.Key, default, GlobalPosition.ToNumerics(), _brain.Facing));
            }
        }
        Visual.Rotation = new Vector3(0f, PlayerFacing.YawFor(facing), 0f);
    }

    /// <summary>
    /// The lure that may pull this enemy (the player's), read every physics frame after the player has moved. Null:
    /// nothing pulls it.
    /// </summary>
    public Lure? Lure { get; set; }

    public override void _Ready()
    {
        if (Visual is null || Shape is null || Hurtbox is null || Attack is null)
        {
            GD.PushError("EnemyBody: Visual, Shape, Hurtbox and Attack must be set in the scene.");
            SetPhysicsProcess(false);
        }
    }

    private void OnHitTaken(HitResult result, Vector2 direction) => _knockback.Add(direction, result.Knockback);

    // What a wall stopped is gone, from both the body's own velocity and the push (see PlayerBody).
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

    // Blocked: it tried to walk but moved less than a quarter of that speed. Floating bodies count the floor as a wall,
    // so IsOnWall() can't tell; the real velocity can. No minimum speed: pressed into a wall, BlockAtWalls zeroes the
    // walk each frame, so the attempt never gets past the first frame's acceleration.
    private bool IsBlocked(Vector2 intended)
    {
        var speed = intended.Length();
        if (speed < 1e-3f)
        {
            return false;
        }

        var moved = GetRealVelocity().ToPlane().Dot(intended / speed);
        return moved < BlockedSpeedShare * speed;
    }

    private void ApplySize(float size)
    {
        Visual.Scale = Vector3.One * size;
        if (Shape.Shape?.Duplicate() is CapsuleShape3D capsule)
        {
            capsule.Radius *= size;
            capsule.Height *= size;
            Shape.Shape = capsule;
            Shape.Position *= size;
        }

        var hurtShape = Hurtbox.GetNodeOrNull<CollisionShape3D>(HurtboxShapeName);
        if (hurtShape is null)
        {
            GD.PushError("EnemyBody: the hurtbox has no 'Shape' child to scale.");
        }
        else if (hurtShape.Shape?.Duplicate() is CylinderShape3D cylinder)
        {
            cylinder.Radius *= size;
            cylinder.Height *= size;
            hurtShape.Shape = cylinder;
            hurtShape.Position *= size;
        }
    }

    /// <summary>Takes the enemy out at once, before it is freed: no more moving, hitting or blocking.</summary>
    public void Despawn()
    {
        if (Attack is not null)
        {
            Attack.ShowPhase(telegraph: false, active: false);
        }

        CollisionLayer = 0;
        ProcessMode = ProcessModeEnum.Disabled;
    }

    private void LieDown()
    {
        if (_laidDown)
        {
            return;
        }

        _laidDown = true;
        Attack.ShowPhase(telegraph: false, active: false);
        Visual.Rotation = new Vector3(DownPitch, Visual.Rotation.Y, 0f);

        // Bodies walk over it; walls still hold it.
        CollisionLayer = 0;
    }
}
