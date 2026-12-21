using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Game.Domain.Shared;
using Game.Domain.Shared.Stats;
using Godot;

namespace Game.Definitions.Stats;

/// <summary>
/// Editor-side form of <see cref="StatDefinition"/>: one file per stat in <c>res://content/stats/</c>.
/// </summary>
/// <remarks>
/// Properties are left at C# defaults (empty, 0); Godot writes every non-default value into the .tres and
/// leaves out zero ones, so a missing line means 0. The file alone decides the numbers.
/// </remarks>
[GlobalClass]
public partial class StatResource : Resource, IContentResource
{
    /// <summary>The stat's ID (<c>stat.max_health</c>); the file name is the part after the dot.</summary>
    [Export]
    public string Id { get; set; } = string.Empty;

    /// <summary>Base value when the owner doesn't set its own.</summary>
    [Export]
    public float DefaultValue { get; set; }

    /// <summary>Lowest computed value.</summary>
    [Export]
    public float Min { get; set; }

    /// <summary>Highest computed value.</summary>
    [Export]
    public float Max { get; set; }

    /// <inheritdoc />
    public bool TryToDefinition([NotNullWhen(true)] out IContentDefinition? definition, out IReadOnlyList<string> problems)
    {
        if (!StatId.TryParse(Id, out var id))
        {
            definition = null;
            problems = [string.Create(CultureInfo.InvariantCulture, $"The ID '{Id}' must be a stat ID (stat.<name>, lowercase snake_case).")];
            return false;
        }

        var ok = StatDefinition.TryCreate(id, DefaultValue, Min, Max, out var stat, out problems);
        definition = stat;
        return ok;
    }
}
