using System;
using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Game.Domain.Combat.Projectiles;
using Game.Domain.Content;
using Game.Domain.Shared;
using Game.Domain.Shared.Events;
using Godot;

namespace Game.Features.Projectiles;

/// <summary>
/// Fulfils <see cref="SpawnRequested"/> for projectiles: when an effect asks for a <c>projectile.*</c>, it builds a
/// <see cref="Projectile"/> as its own child. One node per projectile for now (pooling is #123). Other kinds of
/// spawn (areas) get their own spawner. Put one in a room scene and <see cref="Bind"/> it to the room's encounter.
/// </summary>
public partial class ProjectileSpawner : Node3D
{
    private Encounter? _encounter;
    private ContentRegistry? _content;
    private IDisposable? _subscription;

    /// <summary>
    /// The height projectiles fly at, in metres: above the floor (more than the largest projectile radius) and
    /// within the hurtboxes (they span 0 to 1 m).
    /// </summary>
    [Export(PropertyHint.Range, "0.1,2,0.05,suffix:m")]
    public float FlightHeight { get; set; } = 0.5f;

    /// <summary>Projectiles in flight (not counting those already freed this frame).</summary>
    public int InFlight
    {
        get
        {
            var count = 0;
            foreach (var child in GetChildren())
            {
                if (!child.IsQueuedForDeletion())
                {
                    count++;
                }
            }

            return count;
        }
    }

    /// <summary>Starts answering spawn requests for this encounter; call again for a new encounter (a restart).</summary>
    /// <param name="encounter">The room's encounter.</param>
    /// <param name="content">Where projectile definitions are looked up.</param>
    /// <param name="events">The bus the encounter publishes on.</param>
    public void Bind(Encounter encounter, ContentRegistry content, IEventBus events)
    {
        ArgumentNullException.ThrowIfNull(events);
        _subscription?.Dispose();
        _encounter = encounter;
        _content = content;
        _subscription = events.Subscribe<SpawnRequested>(OnSpawnRequested);
    }

    public override void _ExitTree()
    {
        _subscription?.Dispose();
        _subscription = null;
    }

    private void OnSpawnRequested(SpawnRequested request)
    {
        if (_encounter is null || _content is null || !ContentId<ProjectileDefinition>.TryFrom(request.What, out var id))
        {
            return;
        }

        if (!_content.TryGet(id, out var definition))
        {
            GD.PushError(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"ProjectileSpawner: no projectile '{request.What}'."));
            return;
        }

        // A spawn with no direction (or a bad origin) is logged and skipped, before any node exists.
        var direction = request.Direction;
        if (!(float.IsFinite(direction.X) && float.IsFinite(direction.Y) && direction.LengthSquared() > 1e-12f
            && float.IsFinite(request.Origin.X) && float.IsFinite(request.Origin.Y)))
        {
            GD.PushWarning(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"ProjectileSpawner: '{request.What}' has no direction or a bad origin; not spawned."));
            return;
        }

        var projectile = new Projectile();
        projectile.Launch(_encounter, definition, request, new ProjectileFlight(definition, request.Origin, request.Direction), FlightHeight);
        AddChild(projectile);
    }
}
