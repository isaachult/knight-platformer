using Game.Domain.Shared.Stats;
using Godot;

namespace Game.Definitions.Stats;

/// <summary>Editor-side form of a <see cref="Modifier"/>: a stat, an operation and a value. Percents are fractions (0.25 = +25 %).</summary>
[GlobalClass]
public partial class ModifierResource : Resource
{
    /// <summary>The stat; null is a content error.</summary>
    [Export]
    public StatResource? Stat { get; set; }

    [Export]
    public ModifierOp Op { get; set; } = ModifierOp.Flat;

    [Export]
    public float Value { get; set; }

    /// <summary>The domain form; an unset or malformed stat becomes <c>default</c>, which validation reports.</summary>
    public Modifier ToModifier() =>
        new(StatId.TryParse(Stat?.Id, out var stat) ? stat : default, Op, Value);
}
