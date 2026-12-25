using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Game.Domain.Shared;
using Game.Domain.Shared.Config;
using Game.Domain.Shared.Stats;

namespace Game.Domain.Combat.Effects;

/// <summary>
/// A validated, immutable list of effects: what a definition (a projectile's on-hit, a skill) holds and
/// <see cref="Encounter.ApplyEffects"/> runs. Only <see cref="TryCreate"/> makes one, so its fields are valid.
/// Two checks need more than the list: the content it names must exist (<see cref="CollectReferences"/>) and
/// percents must fit the config (<see cref="CheckConfig"/>); the definition holding the list passes both on to
/// content loading.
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

    /// <summary>
    /// Adds the content the effects point at (modifier stats, what spawns) to <paramref name="references"/>.
    /// A definition that holds effects calls this from its <c>CollectReferences</c>, so loading rejects a list
    /// that names missing content instead of failing in a fight.
    /// </summary>
    public void CollectReferences(ICollection<ContentKey> references)
    {
        ArgumentNullException.ThrowIfNull(references);
        foreach (var effect in _effects)
        {
            switch (effect)
            {
                case AddModifiersEffect add:
                    foreach (var modifier in add.Modifiers)
                    {
                        references.Add(modifier.Stat.Key);
                    }

                    break;
                case SpawnEffect spawn:
                    references.Add(spawn.What);
                    break;
            }
        }
    }

    /// <summary>
    /// Adds a line per modifier percent outside <paramref name="config"/>'s range (percents are fractions).
    /// A definition that holds effects calls this from <see cref="IConfigCheckedContent.CheckConfig"/>.
    /// </summary>
    /// <param name="config">The game config.</param>
    /// <param name="name">What the effects belong to, for the problem lines.</param>
    /// <param name="problems">Where problems go.</param>
    public void CheckConfig(GameConfig config, string name, ICollection<string> problems)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(problems);
        var (min, max) = config.ModifierPercentRange;
        for (var i = 0; i < _effects.Length; i++)
        {
            if (_effects[i] is not AddModifiersEffect add)
            {
                continue;
            }

            foreach (var modifier in add.Modifiers)
            {
                if (modifier.Op != ModifierOp.Flat && !(modifier.Value >= min && modifier.Value <= max))
                {
                    problems.Add(string.Create(
                        CultureInfo.InvariantCulture,
                        $"{name} effect {i + 1}: {modifier.Stat} {modifier.Op} {modifier.Value} is outside the percent range [{min}, {max}] (percents are fractions: -0.5 is -50 %)."));
                }
            }
        }
    }

    /// <inheritdoc />
    public IEnumerator<EffectDefinition> GetEnumerator() => ((IEnumerable<EffectDefinition>)_effects).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
