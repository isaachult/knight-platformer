using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Game.Definitions.Stats;
using Game.Definitions.Weapons;
using Game.Domain.Content;
using Game.Domain.Shared;
using Godot;

namespace Game.Definitions.Enemies;

/// <summary>
/// Editor-side form of <see cref="EnemyDefinition"/>: one file per enemy kind in <c>res://content/enemies/</c>.
/// All validation is in <see cref="EnemyDefinition.TryCreate"/>. Numbers are left at C# defaults; the .tres decides.
/// </summary>
[GlobalClass]
public partial class EnemyResource : Resource, IContentResource
{
    /// <summary>The enemy's ID (<c>enemy.&lt;name&gt;</c>); the file name is the part after the dot.</summary>
    [Export]
    public string Id { get; set; } = string.Empty;

    /// <summary>Stat values that override the stats' defaults.</summary>
    [Export]
    public Godot.Collections.Array<StatValueResource?> BaseStats { get; set; } = [];

    /// <summary>Body size as a multiple of the standard (player-sized) body.</summary>
    [Export(PropertyHint.Range, "0.25,5,0.05")]
    public float Size { get; set; }

    /// <summary>Its attack; reach is measured from the body's centre.</summary>
    [Export]
    public AttackResource? Attack { get; set; }

    /// <summary>How close the target must come before the enemy notices it.</summary>
    [Export(PropertyHint.Range, "0.5,50,0.5,suffix:m")]
    public float NoticeRange { get; set; }

    /// <summary>How close the enemy gets before it starts its attack.</summary>
    [Export(PropertyHint.Range, "0.1,20,0.1,suffix:m")]
    public float AttackRange { get; set; }

    /// <summary>How it fights: melee, ranged (keeps its distance) or pounce (leaps during the attack).</summary>
    [Export]
    public EnemyBehaviourKind Behaviour { get; set; } = EnemyBehaviourKind.Melee;

    /// <summary>Ranged only: closer than this, it backs away.</summary>
    [Export(PropertyHint.Range, "0,20,0.1,suffix:m")]
    public float KeepDistance { get; set; }

    /// <summary>Pounce only: how far it leaps during the attack's active phase.</summary>
    [Export(PropertyHint.Range, "0,20,0.1,suffix:m")]
    public float LeapDistance { get; set; }

    /// <summary>Ranged only: the projectile it shoots (<c>projectile.&lt;name&gt;</c>).</summary>
    [Export]
    public string Projectile { get; set; } = string.Empty;

    /// <summary>Content tags (lowercase snake_case), such as <c>cat</c>: what lures and other rules look for.</summary>
    [Export]
    public Godot.Collections.Array<string> Tags { get; set; } = [];

    /// <inheritdoc />
    public bool TryToDefinition([NotNullWhen(true)] out IContentDefinition? definition, out IReadOnlyList<string> problems)
    {
        var baseStats = new List<(string? Stat, float Value)>();
        foreach (var entry in BaseStats)
        {
            baseStats.Add((entry?.Stat?.Id, entry?.Value ?? 0f));
        }

        var tags = new List<string?>();
        foreach (var tag in Tags)
        {
            tags.Add(tag);
        }

        var ok = EnemyDefinition.TryCreate(
            Id,
            baseStats,
            Size,
            Attack?.ToDefinition(),
            NoticeRange,
            AttackRange,
            out var enemy,
            out problems,
            new EnemyBehaviour(Behaviour, KeepDistance, LeapDistance, ContentKey.TryParse(Projectile, out var projectile) ? projectile : default),
            tags);
        // A projectile ID that doesn't parse would read as "none"; say what was written instead.
        if (!string.IsNullOrEmpty(Projectile) && !ContentKey.TryParse(Projectile, out _))
        {
            problems = [.. problems, $"The projectile '{Projectile}' isn't a valid ID (projectile.<name>, lowercase snake_case)."];
            definition = null;
            return false;
        }

        definition = enemy;
        return ok;
    }
}
