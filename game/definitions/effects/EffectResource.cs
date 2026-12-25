using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Game.Domain.Combat.Effects;
using Godot;

namespace Game.Definitions.Effects;

/// <summary>
/// Editor-side form of an <see cref="EffectDefinition"/>, embedded in other content (a projectile's on-hit
/// effects, a skill). One subclass per effect kind; validation is in <see cref="EffectList.TryCreate"/>.
/// </summary>
[GlobalClass]
public abstract partial class EffectResource : Resource
{
    /// <summary>The domain form.</summary>
    public abstract EffectDefinition ToDefinition();

    /// <summary>Maps and validates a list of effect resources; a null entry is a content error.</summary>
    /// <param name="effects">The resources, in order; null means none.</param>
    /// <param name="name">What they belong to, for the problem lines.</param>
    /// <param name="list">The list, when valid.</param>
    /// <param name="problems">One line per problem.</param>
    public static bool TryCreateList(
        Godot.Collections.Array<EffectResource>? effects,
        string name,
        [NotNullWhen(true)] out EffectList? list,
        out IReadOnlyList<string> problems)
    {
        var definitions = new List<EffectDefinition?>();
        if (effects is not null)
        {
            foreach (var effect in effects)
            {
                definitions.Add(effect?.ToDefinition());
            }
        }

        return EffectList.TryCreate(definitions, name, out list, out problems);
    }
}
