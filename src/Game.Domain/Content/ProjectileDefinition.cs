using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Game.Domain.Combat.Effects;
using Game.Domain.Shared;
using Game.Domain.Shared.Config;

namespace Game.Domain.Content;

/// <summary>
/// A projectile: flies straight on the ground plane at a fixed speed until its lifetime ends, it has hit
/// <see cref="MaxHits"/> targets, or (if <see cref="StopsAtWalls"/>) it touches a wall. On each hit it runs
/// <see cref="OnHit"/>. It hits only those the shooter's team may hit (the encounter's team rules), and passes
/// through dodging or invulnerable targets. Content in <c>game/content/projectiles/</c>; see
/// <c>docs/recipes/how-to-add-a-projectile.md</c>.
/// </summary>
public sealed record ProjectileDefinition : IContentDefinition<ProjectileDefinition>, IConfigCheckedContent
{
    /// <summary>
    /// Physics frames per second (decision 0012). Overlaps are checked once per frame with no sweep, so a projectile
    /// may move at most its own diameter per frame, or it could skip thin walls and small targets.
    /// </summary>
    public const float PhysicsFramesPerSecond = 60f;

    private ProjectileDefinition(
        ContentId<ProjectileDefinition> id,
        float speed,
        float lifetimeSeconds,
        float radius,
        int maxHits,
        bool stopsAtWalls,
        EffectList onHit)
    {
        Id = id;
        Speed = speed;
        LifetimeSeconds = lifetimeSeconds;
        Radius = radius;
        MaxHits = maxHits;
        StopsAtWalls = stopsAtWalls;
        OnHit = onHit;
    }

    /// <summary>The ID type prefix (<c>projectile</c>).</summary>
    public static string TypePrefix => "projectile";

    /// <summary>This projectile's ID.</summary>
    public ContentId<ProjectileDefinition> Id { get; }

    /// <inheritdoc />
    public ContentKey Key => Id.Key;

    /// <summary>Flight speed in m/s; positive.</summary>
    public float Speed { get; }

    /// <summary>How long it flies before it is gone; positive. Its range is speed times lifetime.</summary>
    public float LifetimeSeconds { get; }

    /// <summary>Its collision radius in metres; positive.</summary>
    public float Radius { get; }

    /// <summary>How many targets it hits before it is gone; 1 or more (more than 1 pierces).</summary>
    public int MaxHits { get; }

    /// <summary>Whether a wall stops it (else it flies through walls).</summary>
    public bool StopsAtWalls { get; }

    /// <summary>What it does to each target it hits; at least one effect.</summary>
    public EffectList OnHit { get; }

    /// <summary>Validates and creates a definition without throwing; see <see cref="WeaponDefinition.TryCreate"/>.</summary>
    /// <param name="id">The ID text (<c>projectile.&lt;name&gt;</c>).</param>
    /// <param name="speed">See <see cref="Speed"/>.</param>
    /// <param name="lifetimeSeconds">See <see cref="LifetimeSeconds"/>.</param>
    /// <param name="radius">See <see cref="Radius"/>.</param>
    /// <param name="maxHits">See <see cref="MaxHits"/>.</param>
    /// <param name="stopsAtWalls">See <see cref="StopsAtWalls"/>.</param>
    /// <param name="onHit">The on-hit effects; a null entry is an empty slot in the file.</param>
    /// <param name="definition">The definition, when valid.</param>
    /// <param name="problems">Every problem found, each a full sentence.</param>
    public static bool TryCreate(
        string? id,
        float speed,
        float lifetimeSeconds,
        float radius,
        int maxHits,
        bool stopsAtWalls,
        IReadOnlyList<EffectDefinition?> onHit,
        [NotNullWhen(true)] out ProjectileDefinition? definition,
        out IReadOnlyList<string> problems)
    {
        ArgumentNullException.ThrowIfNull(onHit);
        var found = new List<string>();
        if (!ContentId<ProjectileDefinition>.TryParse(id, out var projectileId))
        {
            found.Add(Invariant($"The ID '{id}' must be a projectile ID (projectile.<name>, lowercase snake_case)."));
        }

        RequirePositive(speed, "speed", found);
        RequirePositive(lifetimeSeconds, "lifetime", found);
        RequirePositive(radius, "radius", found);
        if (float.IsFinite(speed) && float.IsFinite(radius) && radius > 0f && speed / PhysicsFramesPerSecond > radius * 2f)
        {
            found.Add(Invariant($"The speed ({speed} m/s) moves it more than its diameter ({radius * 2f} m) per physics frame, so it could pass through thin walls and small targets: at most {radius * 2f * PhysicsFramesPerSecond} m/s for this radius."));
        }

        if (maxHits < 1)
        {
            found.Add(Invariant($"The max hits ({maxHits}) must be 1 or more."));
        }

        if (onHit.Count == 0)
        {
            found.Add("A projectile needs at least one on-hit effect.");
        }

        EffectList.TryCreate(onHit, "On-hit", out var effects, out var effectProblems);
        found.AddRange(effectProblems);

        problems = found;
        definition = found.Count == 0
            ? new ProjectileDefinition(projectileId, speed, lifetimeSeconds, radius, maxHits, stopsAtWalls, effects!)
            : null;
        return definition is not null;
    }

    /// <inheritdoc />
    /// <remarks>The content its effects name (modifier stats, what they spawn).</remarks>
    public void CollectReferences(ICollection<ContentKey> references) => OnHit.CollectReferences(references);

    /// <inheritdoc />
    public void CheckConfig(GameConfig config, ICollection<string> problems) => OnHit.CheckConfig(config, "On-hit", problems);

    private static void RequirePositive(float value, string name, List<string> problems)
    {
        if (!(float.IsFinite(value) && value > 0f))
        {
            problems.Add(Invariant($"The {name} ({value}) must be greater than 0."));
        }
    }

    private static string Invariant(FormattableString message) => message.ToString(CultureInfo.InvariantCulture);
}
