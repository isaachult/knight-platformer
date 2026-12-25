using System;
using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Game.Domain.Content;
using Game.Features.Player;
using Godot;

namespace Game.Features.Combat;

/// <summary>
/// The scene side of one attacker's attacks: a <see cref="Hitbox"/> whose box is resized to each attack and
/// placed in front of the attacker along the swing's facing, a mesh showing the swing while the hitbox is out,
/// and optionally a telegraph mesh shown during the wind-up. The rules (timing, combos, behaviour) live in the
/// domain; whoever owns this calls <see cref="BeginSwing"/> when a new swing starts and <see cref="ShowPhase"/>
/// every physics frame.
/// </summary>
/// <remarks>Reach is measured from the attacker's centre. Each swing forgets who the last one hit.</remarks>
public partial class AttackArea : Node3D
{
    // Hitboxes are tall (from below the ground to above the head) so ground-plane overlap is what counts.
    // Geometry for the ground-plane rule, not design numbers.
    private const float HitboxHeight = 4f;
    private const float HitboxCenterY = 1f;

    private Encounter? _encounter;
    private CombatantId _attacker;
    private Team _team;
    private BoxShape3D? _shape;

    /// <summary>The hitbox; its box shape is resized for each attack.</summary>
    [Export]
    public Hitbox Hitbox { get; set; } = null!;

    /// <summary>The hitbox's collision shape.</summary>
    [Export]
    public CollisionShape3D HitboxShape { get; set; } = null!;

    /// <summary>A box mesh shown while the hitbox is out; optional.</summary>
    [Export]
    public MeshInstance3D? SwingMesh { get; set; }

    /// <summary>A box mesh shown during the wind-up, the size of the coming hit; optional.</summary>
    [Export]
    public MeshInstance3D? TelegraphMesh { get; set; }

    /// <summary>Where the current swing faces.</summary>
    public Vector2 SwingFacing { get; private set; } = PlayerFacing.Initial;

    /// <summary>Sets who attacks, on which team. Call once before the first swing.</summary>
    public void Arm(Encounter encounter, CombatantId attacker, Team team)
    {
        ArgumentNullException.ThrowIfNull(encounter);
        _encounter = encounter;
        _attacker = attacker;
        _team = team;
        Hitbox.Source = GetParent() as Node3D;

        // Own copies: a scene's sub-resources are shared by its instances, and each swing resizes these.
        _shape = HitboxShape.Shape?.Duplicate() as BoxShape3D ?? new BoxShape3D();
        HitboxShape.Shape = _shape;
        OwnMesh(SwingMesh);
        OwnMesh(TelegraphMesh);
        ShowPhase(telegraph: false, active: false);
    }

    /// <summary>Starts a new swing of <paramref name="attack"/> toward <paramref name="facing"/> (a unit vector on the plane).</summary>
    public void BeginSwing(AttackDefinition attack, Vector2 facing)
    {
        ArgumentNullException.ThrowIfNull(attack);
        if (_encounter is null || _shape is null)
        {
            return;
        }

        // Off first, so a swing straight after an active one still forgets who was hit.
        Hitbox.Active = false;
        Hitbox.Configure(_encounter, _attacker, new Hit(_team, attack.Damage, attack.Knockback), 0f);
        _shape.Size = new Vector3(attack.Width, HitboxHeight, attack.Reach);
        HitboxShape.Position = new Vector3(0f, HitboxCenterY, -attack.Reach / 2f);
        FitMesh(SwingMesh, attack);
        FitMesh(TelegraphMesh, attack);
        SwingFacing = facing;
        Rotation = new Vector3(0f, PlayerFacing.YawFor(facing), 0f);
    }

    /// <summary>Shows the telegraph during the wind-up and turns the hitbox on while the attack is active.</summary>
    public void ShowPhase(bool telegraph, bool active)
    {
        Hitbox.Active = active;
        if (SwingMesh is not null)
        {
            SwingMesh.Visible = active;
        }

        if (TelegraphMesh is not null)
        {
            TelegraphMesh.Visible = telegraph;
        }
    }

    private static void OwnMesh(MeshInstance3D? mesh)
    {
        if (mesh?.Mesh is BoxMesh box)
        {
            mesh.Mesh = (BoxMesh)box.Duplicate();
        }
    }

    private static void FitMesh(MeshInstance3D? mesh, AttackDefinition attack)
    {
        if (mesh?.Mesh is BoxMesh box)
        {
            box.Size = new Vector3(attack.Width, box.Size.Y, attack.Reach);
            mesh.Position = new Vector3(0f, mesh.Position.Y, -attack.Reach / 2f);
        }
    }
}
