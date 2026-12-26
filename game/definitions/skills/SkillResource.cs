using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Game.Definitions.Effects;
using Game.Domain.Combat.Effects;
using Game.Domain.Content;
using Game.Domain.Shared;
using Godot;

namespace Game.Definitions.Skills;

/// <summary>
/// Editor-side form of <see cref="SkillDefinition"/>: one file per skill in <c>res://content/skills/</c>. All validation
/// is in <see cref="SkillDefinition.TryCreate"/>. Numbers are left at C# defaults; the .tres decides.
/// </summary>
[GlobalClass]
public partial class SkillResource : Resource, IContentResource
{
    /// <summary>The skill's ID (<c>skill.&lt;name&gt;</c>); the file name is the part after the dot.</summary>
    [Export]
    public string Id { get; set; } = string.Empty;

    /// <summary>Seconds before it can be used again (before <c>stat.skill_cooldown_factor</c>).</summary>
    [Export(PropertyHint.Range, "0.1,120,0.1,suffix:s")]
    public float CooldownSeconds { get; set; }

    /// <summary>What its effects aim at: the user (Self) or along the user's aim (Aim).</summary>
    [Export]
    public SkillTargeting Targeting { get; set; } = SkillTargeting.Self;

    /// <summary>What it does, in order.</summary>
    [Export]
    public Godot.Collections.Array<EffectResource> Effects { get; set; } = [];

    /// <summary>The animation played on a use (lowercase snake_case), or empty. Nothing plays one yet.</summary>
    [Export]
    public string Animation { get; set; } = string.Empty;

    /// <inheritdoc />
    public bool TryToDefinition([NotNullWhen(true)] out IContentDefinition? definition, out IReadOnlyList<string> problems)
    {
        var effects = new List<EffectDefinition?>();
        foreach (var effect in Effects)
        {
            effects.Add(effect?.ToDefinition());
        }

        var ok = SkillDefinition.TryCreate(Id, CooldownSeconds, Targeting, effects, Animation, out var skill, out problems);
        definition = skill;
        return ok;
    }
}
