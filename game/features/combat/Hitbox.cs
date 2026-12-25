using Game.Adapters;
using Game.App;
using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Godot;

namespace Game.Features.Combat;

/// <summary>
/// Deals a <see cref="Hit"/> to the <see cref="Hurtbox"/>es it overlaps, through the encounter, which applies
/// teams, invulnerability and death. Each target is hit once per entry, or every <c>repeatSeconds</c> while
/// inside (see <see cref="HitTracker{TTarget}"/>). Turning it off and on again starts a new swing: everyone
/// inside is due again. Does nothing until <see cref="Configure"/> is called.
/// </summary>
/// <remarks>
/// It tracks hurtbox nodes, not combatant IDs, and reads the ID only when it resolves a hit: Godot sends
/// <c>area_entered</c> once per overlap, so a hurtbox whose ID is set after it entered, or whose ID changes
/// while inside, is still handled.
/// </remarks>
public partial class Hitbox : Area3D
{
    private readonly HitTracker<Hurtbox> _targets = new();
    private Encounter? _encounter;
    private CombatantId _attacker;
    private Hit _hit;
    private float _repeatSeconds;
    private bool _active = true;

    /// <summary>
    /// Where knockback pushes away from: the attacker's body. Unset, the hitbox's own centre (a hazard pushes
    /// out of itself).
    /// </summary>
    public Node3D? Source { get; set; }

    /// <summary>Whether the hitbox deals hits. Turning it off forgets who was hit (the next swing hits everyone again).</summary>
    public bool Active
    {
        get => _active;
        set
        {
            if (_active && !value)
            {
                _targets.ResetHits();
            }

            _active = value;
        }
    }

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
        // Keep tracking overlaps while inactive or not configured: Godot won't report them again.
        if (_encounter is null || !_active)
        {
            return;
        }

        _targets.Advance((float)delta);
        for (var i = 0; i < _targets.Count; i++)
        {
            var target = _targets[i].Combatant;
            if (target == default || target == _attacker || !_targets.IsDue(i, _repeatSeconds))
            {
                continue;
            }

            // A dead or absent target never counts as landed, so it is tried each frame; that is cheap and
            // allocation-free, and it lands if the target comes back.
            var result = _encounter.ResolveHit(_attacker, target, _hit);
            _targets.Record(i, result.Landed);
            if (result.Landed)
            {
                var hurtbox = _targets[i];
                var from = (Source ?? this).GlobalPosition;
                hurtbox.TakeHit(result, (hurtbox.GlobalPosition - from).ToPlane());
            }
        }
    }

    private void OnAreaEntered(Area3D area)
    {
        if (area is Hurtbox hurtbox)
        {
            _targets.Enter(hurtbox);
        }
    }

    private void OnAreaExited(Area3D area)
    {
        if (area is Hurtbox hurtbox)
        {
            _targets.Exit(hurtbox);
        }
    }
}
