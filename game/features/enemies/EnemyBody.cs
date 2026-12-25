using System;
using Game.Adapters;
using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Game.Domain.Combat.Enemies;
using Game.Domain.Content;
using Game.Domain.Shared.Stats;
using Game.Features.Combat;
using Game.Features.Player;
using Godot;

namespace Game.Features.Enemies;

/// <summary>
/// An enemy in the scene: a body that follows its <see cref="EnemyBrain"/> (approach, telegraphed attack,
/// recover), moves with its movement stats, and shows its attack through an <see cref="AttackArea"/>.
/// Sized by <see cref="EnemyDefinition.Size"/>. A dead enemy lies down and stops colliding with bodies.
/// Does nothing until <see cref="Spawn"/> is called.
/// </summary>
public partial class EnemyBody : CharacterBody3D
{
    private const float DownPitch = Mathf.Pi / 2f;

    private Combatant? _combatant;
    private Combatant? _targetCombatant;
    private Node3D? _target;
    private EnemyBrain? _brain;
    private EnemyDefinition? _enemy;
    private int _configuredSwing;
    private bool _laidDown;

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

    /// <summary>The combatant, once spawned.</summary>
    public Combatant? Combatant => _combatant;

    /// <summary>Brings the enemy to life: who it is, what kind, and the encounter it fights in.</summary>
    public void Spawn(Combatant combatant, EnemyDefinition enemy, Encounter encounter)
    {
        ArgumentNullException.ThrowIfNull(combatant);
        ArgumentNullException.ThrowIfNull(enemy);
        ArgumentNullException.ThrowIfNull(encounter);
        _combatant = combatant;
        _enemy = enemy;
        var id = combatant.Id;
        _brain = new EnemyBrain(enemy, cost => encounter.TrySpendStamina(id, cost));
        Hurtbox.Combatant = id;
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
        if (_combatant is null || _brain is null || _enemy is null)
        {
            return;
        }

        if (_combatant.IsDead)
        {
            LieDown();
            return;
        }

        var position = GlobalPosition.ToNumerics();
        System.Numerics.Vector2? target = _target is not null && _targetCombatant is { IsDead: false }
            ? _target.GlobalPosition.ToNumerics()
            : null;
        _brain.Step((float)delta, position, target);

        var stats = _combatant.Stats;
        var velocity = PlayerMotion.Step(
            Velocity.ToPlane(),
            _brain.MoveDirection.ToPlane(),
            stats.Value(CoreStats.MoveSpeed),
            stats.Value(CoreStats.MoveAcceleration),
            stats.Value(CoreStats.MoveDeceleration),
            (float)delta);
        Velocity = velocity.FromPlane();
        MoveAndSlide();
        Velocity = GetRealVelocity().ToPlane().FromPlane();

        var facing = _brain.Facing.ToPlane();
        if (_brain.SwingNumber != _configuredSwing)
        {
            _configuredSwing = _brain.SwingNumber;
            Attack.BeginSwing(_enemy.Attack, facing);
        }

        Attack.Show(_brain.IsTelegraphing, _brain.IsHitboxActive);
        Visual.Rotation = new Vector3(0f, PlayerFacing.YawFor(facing), 0f);
    }

    public override void _Ready()
    {
        if (Visual is null || Shape is null || Hurtbox is null || Attack is null)
        {
            GD.PushError("EnemyBody: Visual, Shape, Hurtbox and Attack must be set in the scene.");
            SetPhysicsProcess(false);
        }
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

        var hurtShape = Hurtbox.GetNodeOrNull<CollisionShape3D>("Shape");
        if (hurtShape?.Shape?.Duplicate() is CylinderShape3D cylinder)
        {
            cylinder.Radius *= size;
            cylinder.Height *= size;
            hurtShape.Shape = cylinder;
            hurtShape.Position *= size;
        }
    }

    private void LieDown()
    {
        if (_laidDown)
        {
            return;
        }

        _laidDown = true;
        Velocity = Vector3.Zero;
        Attack.Show(telegraph: false, active: false);
        Visual.Rotation = new Vector3(DownPitch, Visual.Rotation.Y, 0f);

        // Bodies walk over it; walls still hold it.
        CollisionLayer = 0;
    }
}
