using Game.App;
using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Godot;

namespace Game.Features.Combat;

/// <summary>
/// Deals a <see cref="Hit"/> to the <see cref="Hurtbox"/>es it overlaps, through the encounter, which applies
/// teams, invulnerability and death. Each target is hit once per entry, or every <c>repeatSeconds</c> while
/// inside (see <see cref="HitTracker{TTarget}"/>). Does nothing until <see cref="Configure"/> is called.
/// </summary>
/// <remarks>Per-swing hit tracking for weapons comes with #30.</remarks>
public partial class Hitbox : Area3D
{
    private readonly HitTracker<CombatantId> _targets = new();
    private Encounter? _encounter;
    private CombatantId _attacker;
    private Hit _hit;
    private float _repeatSeconds;

    /// <summary>Whether the hitbox deals hits. Turning it off forgets who was hit.</summary>
    public bool Active { get; set; } = true;

    /// <summary>Sets what the hitbox deals and to which encounter.</summary>
    /// <param name="encounter">The encounter that resolves the hits.</param>
    /// <param name="attacker">Who gets the credit; <c>default</c> for a hazard.</param>
    /// <param name="hit">The hit, with the attacker's team.</param>
    /// <param name="repeatSeconds">Seconds between hits on a target that stays inside; 0 hits once per entry.</param>
    public void Configure(Encounter encounter, CombatantId attacker, Hit hit, float repeatSeconds)
    {
        _encounter = encounter;
        _attacker = attacker;
        _hit = hit;
        _repeatSeconds = repeatSeconds;
    }

    public override void _Ready()
    {
        CollisionLayer = PhysicsLayers.Hitboxes;
        CollisionMask = PhysicsLayers.Hurtboxes;
        Monitoring = true;
        Monitorable = false;
        AreaEntered += OnAreaEntered;
        AreaExited += OnAreaExited;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_encounter is null || !Active)
        {
            _targets.Clear();
            return;
        }

        _targets.Advance((float)delta);
        for (var i = 0; i < _targets.Count; i++)
        {
            if (_targets.IsDue(i, _repeatSeconds))
            {
                var result = _encounter.ResolveHit(_attacker, _targets[i], _hit);
                _targets.Record(i, result.Landed);
            }
        }
    }

    private void OnAreaEntered(Area3D area)
    {
        if (area is Hurtbox hurtbox && hurtbox.Combatant != default)
        {
            _targets.Enter(hurtbox.Combatant);
        }
    }

    private void OnAreaExited(Area3D area)
    {
        if (area is Hurtbox hurtbox)
        {
            _targets.Exit(hurtbox.Combatant);
        }
    }
}
