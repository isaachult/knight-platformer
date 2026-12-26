using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Game.Definitions.Stats;
using Game.Domain.Content;
using Game.Domain.Shared;
using Godot;

namespace Game.Definitions.Players;

/// <summary>
/// Editor-side form of <see cref="PlayerDefinition"/>: one file per playable character in
/// <c>res://content/players/</c>. All validation is in <see cref="PlayerDefinition.TryCreate"/>.
/// </summary>
[GlobalClass]
public partial class PlayerResource : Resource, IContentResource
{
    /// <summary>The player's ID (<c>player.default</c>); the file name is the part after the dot.</summary>
    [Export]
    public string Id { get; set; } = string.Empty;

    /// <summary>Base stats that differ from the stats' defaults.</summary>
    [Export]
    public Godot.Collections.Array<StatValueResource?> BaseStats { get; set; } = [];

    /// <summary>The tag of the enemies the lure pulls (an enemy tag, such as <c>cat</c>).</summary>
    [Export]
    public string LureTag { get; set; } = string.Empty;

    /// <inheritdoc />
    public bool TryToDefinition([NotNullWhen(true)] out IContentDefinition? definition, out IReadOnlyList<string> problems)
    {
        var baseStats = new List<(string? Stat, float Value)>();
        foreach (var entry in BaseStats)
        {
            baseStats.Add((entry?.Stat?.Id, entry?.Value ?? 0f));
        }

        var ok = PlayerDefinition.TryCreate(Id, baseStats, LureTag, out var player, out problems);
        definition = player;
        return ok;
    }
}
