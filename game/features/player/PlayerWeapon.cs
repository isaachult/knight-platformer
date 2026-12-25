using System;
using Game.App;
using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Game.Domain.Combat.Weapons;
using Game.Domain.Content;
using Game.Features.Combat;
using Godot;

namespace Game.Features.Player;

/// <summary>
/// The player's weapon: turns the attack actions into an <see cref="AttackSequence"/>, and puts its
/// <see cref="Hitbox"/> in front of the player, sized to the current attack, while the attack is active.
/// Each swing hits a target once while it stays in the box. <see cref="PlayerBody"/> drives it every physics
/// frame, so the body can slow down, face the swing and cancel with a dodge.
/// </summary>
public partial class PlayerWeapon : Node3D
{
    // Hitboxes are tall (from below the ground to above the head) so ground-plane overlap is what counts.
    private const float HitboxHeight = 2f;
    private const float HitboxCenterY = 0.5f;

    private AttackSequence? _sequence;
    private Encounter? _encounter;
    private CombatantId _owner;
    private BoxShape3D? _shape;
    private int _configuredSwing;

    /// <summary>The weapon's hitbox, with a box collision shape and (optionally) a mesh showing the swing.</summary>
    [Export]
    public Hitbox Hitbox { get; set; } = null!;

    /// <summary>The hitbox's collision shape; its box is resized for each attack.</summary>
    [Export]
    public CollisionShape3D HitboxShape { get; set; } = null!;

    /// <summary>A mesh that shows the swing while the hitbox is out; optional.</summary>
    [Export]
    public MeshInstance3D? SwingMesh { get; set; }

    /// <summary>Where the current swing faces: the aim when it started.</summary>
    public Vector2 SwingFacing { get; private set; } = PlayerFacing.Initial;

    /// <summary>The attack timing; null without a weapon.</summary>
    public AttackSequence? Sequence => _sequence;

    /// <summary>Gives the player a weapon. Call before the first physics frame.</summary>
    public void Equip(WeaponDefinition weapon, Combatant owner, Encounter encounter)
    {
        ArgumentNullException.ThrowIfNull(weapon);
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(encounter);
        _encounter = encounter;
        _owner = owner.Id;
        var id = owner.Id;
        _sequence = new AttackSequence(weapon, cost => encounter.TrySpendStamina(id, cost));
        // Own copies: a scene's sub-resources are shared by its instances, and each swing resizes these.
        _shape = HitboxShape.Shape?.Duplicate() as BoxShape3D ?? new BoxShape3D();
        HitboxShape.Shape = _shape;
        if (SwingMesh?.Mesh is BoxMesh mesh)
        {
            SwingMesh.Mesh = (BoxMesh)mesh.Duplicate();
        }

        Hitbox.Active = false;
        _configuredSwing = 0;
        ShowSwing(false);
    }

    /// <summary>
    /// Reads the attack actions and advances the timing; a swing that starts faces <paramref name="aim"/>.
    /// Called by the body every physics frame while the player is alive and not dodging.
    /// </summary>
    public void Step(float deltaSeconds, Vector2 aim)
    {
        if (_sequence is null)
        {
            return;
        }

        // Both in one frame: the heavy attack wins.
        if (Godot.Input.IsActionJustPressed(InputActionNames.HeavyAttack))
        {
            _sequence.Press(AttackKind.Heavy);
        }
        else if (Godot.Input.IsActionJustPressed(InputActionNames.Attack))
        {
            _sequence.Press(AttackKind.Light);
        }

        _sequence.Tick(deltaSeconds);
        if (_sequence.Current is { } attack && _sequence.SwingNumber != _configuredSwing)
        {
            // Off first, so a swing straight after an active one still forgets who was hit.
            Hitbox.Active = false;
            ConfigureSwing(attack, aim);
        }

        var active = _sequence.IsHitboxActive;
        Hitbox.Active = active;
        ShowSwing(active);
    }

    /// <summary>Stops any attack at once (death, or a dodge during recovery).</summary>
    public void Stop()
    {
        if (_sequence is null || !_sequence.IsAttacking)
        {
            return;
        }

        _sequence.Cancel();
        Hitbox.Active = false;
        ShowSwing(false);
    }

    private void ConfigureSwing(AttackDefinition attack, Vector2 facing)
    {
        _configuredSwing = _sequence!.SwingNumber;
        Hitbox.Configure(_encounter!, _owner, new Hit(Team.Player, attack.Damage, attack.Knockback), 0f);

        // The box sits in front of the player along the facing: Width across, Reach forward.
        _shape!.Size = new Vector3(attack.Width, HitboxHeight, attack.Reach);
        HitboxShape.Position = new Vector3(0f, HitboxCenterY, -attack.Reach / 2f);
        if (SwingMesh is not null && SwingMesh.Mesh is BoxMesh box)
        {
            box.Size = new Vector3(attack.Width, box.Size.Y, attack.Reach);
            SwingMesh.Position = new Vector3(0f, SwingMesh.Position.Y, -attack.Reach / 2f);
        }

        SwingFacing = facing;
        Rotation = new Vector3(0f, PlayerFacing.YawFor(facing), 0f);
    }

    private void ShowSwing(bool visible)
    {
        if (SwingMesh is not null)
        {
            SwingMesh.Visible = visible;
        }
    }
}
