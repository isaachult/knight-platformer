using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Game.Definitions.Effects;
using Game.Domain.Combat.Effects;
using Game.Domain.Content;
using Game.Domain.Shared;
using Godot;

namespace Game.Definitions.Projectiles;

/// <summary>
/// Editor-side form of <see cref="ProjectileDefinition"/>: one file per projectile in <c>res://content/projectiles/</c>.
/// All validation is in <see cref="ProjectileDefinition.TryCreate"/>. Numbers are left at C# defaults; the .tres decides.
/// </summary>
[GlobalClass]
public partial class ProjectileResource : Resource, IContentResource
{
    /// <summary>The projectile's ID (<c>projectile.&lt;name&gt;</c>); the file name is the part after the dot.</summary>
    [Export]
    public string Id { get; set; } = string.Empty;

    /// <summary>Flight speed; at most 120 × radius (its diameter per physics frame).</summary>
    [Export(PropertyHint.Range, "0.5,40,0.5,suffix:m/s")]
    public float Speed { get; set; }

    /// <summary>How long it flies; its range is speed times lifetime.</summary>
    [Export(PropertyHint.Range, "0.05,10,0.05,suffix:s")]
    public float LifetimeSeconds { get; set; }

    /// <summary>Collision radius; below the spawner's flight height (0.5 m), or it touches the floor.</summary>
    [Export(PropertyHint.Range, "0.05,0.45,0.05,suffix:m")]
    public float Radius { get; set; }

    /// <summary>How many targets it hits before it is gone (more than 1 pierces).</summary>
    [Export(PropertyHint.Range, "1,20,1")]
    public int MaxHits { get; set; } = 1;

    /// <summary>Whether a wall stops it.</summary>
    [Export]
    public bool StopsAtWalls { get; set; } = true;

    /// <summary>What it does to each target it hits, in order.</summary>
    [Export]
    public Godot.Collections.Array<EffectResource> OnHit { get; set; } = [];

    /// <inheritdoc />
    public bool TryToDefinition([NotNullWhen(true)] out IContentDefinition? definition, out IReadOnlyList<string> problems)
    {
        var effects = new List<EffectDefinition?>();
        foreach (var effect in OnHit)
        {
            effects.Add(effect?.ToDefinition());
        }

        var ok = ProjectileDefinition.TryCreate(Id, Speed, LifetimeSeconds, Radius, MaxHits, StopsAtWalls, effects, out var projectile, out problems);
        definition = projectile;
        return ok;
    }
}
