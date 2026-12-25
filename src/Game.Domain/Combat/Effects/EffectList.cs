using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace Game.Domain.Combat.Effects;

/// <summary>
/// A validated, immutable list of effects: what a definition (a projectile's on-hit, a skill) holds and
/// <see cref="Encounter.ApplyEffects"/> runs. Only <see cref="TryCreate"/> makes one, so a list is never invalid.
/// </summary>
public sealed class EffectList : IReadOnlyList<EffectDefinition>
{
    private readonly EffectDefinition[] _effects;

    private EffectList(EffectDefinition[] effects) => _effects = effects;

    /// <summary>No effects.</summary>
    public static EffectList Empty { get; } = new([]);

    /// <inheritdoc />
    public int Count => _effects.Length;

    /// <inheritdoc />
    public EffectDefinition this[int index] => _effects[index];

    /// <summary>Validates the effects; never throws for bad data.</summary>
    /// <param name="effects">The effects, in the order they run.</param>
    /// <param name="name">What they belong to, for the problem lines (for example the projectile's ID).</param>
    /// <param name="list">The list, when valid.</param>
    /// <param name="problems">One line per problem; empty when valid.</param>
    public static bool TryCreate(
        IReadOnlyList<EffectDefinition?> effects,
        string name,
        [NotNullWhen(true)] out EffectList? list,
        out IReadOnlyList<string> problems)
    {
        ArgumentNullException.ThrowIfNull(effects);
        var found = new List<string>();
        EffectDefinition.Validate(effects, name, found);
        problems = found;
        if (found.Count > 0)
        {
            list = null;
            return false;
        }

        var copy = new EffectDefinition[effects.Count];
        for (var i = 0; i < copy.Length; i++)
        {
            copy[i] = effects[i]!;
        }

        list = copy.Length == 0 ? Empty : new EffectList(copy);
        return true;
    }

    /// <inheritdoc />
    public IEnumerator<EffectDefinition> GetEnumerator() => ((IEnumerable<EffectDefinition>)_effects).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
