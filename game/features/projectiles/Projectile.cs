using Game.Adapters;
using Game.App;
using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Game.Domain.Combat.Effects;
using Game.Domain.Combat.Projectiles;
using Game.Domain.Content;
using Game.Features.Combat;
using Godot;

namespace Game.Features.Projectiles;

/// <summary>
/// One flying projectile: an <c>Area3D</c> on the hitbox layer that follows a <see cref="ProjectileFlight"/> at
/// <see cref="ProjectileSpawner.FlightHeight"/>. Each <see cref="Hurtbox"/> it overlaps is asked once through
/// <see cref="Encounter.CheckHit"/> (teams, death, invulnerability and dodges); when that says it lands, the
/// projectile runs its on-hit effects through <see cref="Encounter.ApplyEffects"/>. A target it can't hit yet
/// (dodging, invulnerable) is tried again each frame while it overlaps, like a melee hitbox, so a dodge only
/// lets it pass if the projectile is gone by the time the invulnerability ends. Built in code by
/// <see cref="ProjectileSpawner"/>; frees itself when the flight is done or a wall stops it.
/// </summary>
public partial class Projectile : Area3D
{
    private readonly HitTracker<Hurtbox> _targets = new();
    private Encounter _encounter = null!;
    private ProjectileDefinition _definition = null!;
    private ProjectileFlight _flight = null!;
    private SpawnRequested _launch = null!;
    private float _height;
    private CombatantId[] _hit = [];
    private bool _touchedWall;

    /// <summary>Sets up the flight; call before adding it to the tree.</summary>
    /// <param name="encounter">The encounter that resolves its hits.</param>
    /// <param name="definition">What it is.</param>
    /// <param name="launch">Who shot it.</param>
    /// <param name="flight">Its flight, already checked (origin and direction).</param>
    /// <param name="height">The height it flies at (between the floor and the top of the hurtboxes).</param>
    public void Launch(Encounter encounter, ProjectileDefinition definition, SpawnRequested launch, ProjectileFlight flight, float height)
    {
        _encounter = encounter;
        _definition = definition;
        _launch = launch;
        _height = height;
        _flight = flight;
        _hit = new CombatantId[definition.MaxHits];

        // Domain positions are global: don't inherit the spawner's transform.
        TopLevel = true;
        Position = FlightPosition();
        CollisionLayer = PhysicsLayers.Hitboxes;
        CollisionMask = PhysicsLayers.Hurtboxes | (definition.StopsAtWalls ? PhysicsLayers.World : 0u);
        Monitorable = false;
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = definition.Radius } });
        AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = definition.Radius, Height = definition.Radius * 2f },
            PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Inherit,
        });
        AreaEntered += OnAreaEntered;
        AreaExited += OnAreaExited;
        BodyEntered += OnBodyEntered;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_flight is null)
        {
            return;
        }

        _targets.Advance((float)delta);
        for (var i = 0; i < _targets.Count && !_flight.IsDone; i++)
        {
            var target = _targets[i].Combatant;
            if (target == default || !_targets.IsDue(i, 0f) || WasHit(target))
            {
                continue;
            }

            var reach = _encounter.CheckHit(_launch.Source, _launch.SourceTeam, target);
            _targets.Record(i, reach == HitOutcome.Landed);
            if (reach != HitOutcome.Landed)
            {
                continue;
            }

            var context = new EffectContext(_launch.Source, _launch.SourceTeam, _definition.Key, target, _flight.Position, _flight.Direction);
            var result = _encounter.ApplyEffects(_definition.OnHit, context);
            _hit[_flight.Hits] = target;
            _flight.RecordHit();
            if (result.Hit.Landed)
            {
                _targets[i].TakeHit(result.Hit, _flight.Direction.ToPlane());
            }
        }

        // A wall touched this frame stops it after the targets it reached in the same frame were hit.
        if (_touchedWall)
        {
            _flight.Stop();
        }

        _flight.Step((float)delta);
        Position = FlightPosition();
        if (_flight.IsDone)
        {
            QueueFree();
        }
    }

    // Each target is hit at most once in the projectile's life, even if it leaves and comes back (piercing).
    private bool WasHit(CombatantId target)
    {
        for (var i = 0; i < _flight.Hits; i++)
        {
            if (_hit[i] == target)
            {
                return true;
            }
        }

        return false;
    }

    private Vector3 FlightPosition() => _flight.Position.ToGodot() + (Vector3.Up * _height);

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

    private void OnBodyEntered(Node3D body)
    {
        // The world layer also holds the characters' bodies: only static geometry (walls, pillars) stops it; the
        // flight height keeps it clear of the floor. Characters are hit through their hurtboxes instead.
        if (body is not StaticBody3D)
        {
            return;
        }

        _touchedWall = true;
    }
}
