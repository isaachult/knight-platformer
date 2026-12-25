using System.Collections.Generic;
using Game.Domain.Shared.Config;
using Godot;

namespace Game.Definitions.Config;

/// <summary>
/// Editor-side form of <see cref="GameConfig"/>: the one instance is
/// <c>res://content/config/game_config.tres</c>. Edit numbers there, not in code.
/// </summary>
/// <remarks>
/// Properties are left at C# defaults (0, false). Godot writes every non-zero value into the .tres and leaves
/// out zero ones, so a missing line means 0. The file alone decides the game's numbers. The range hints
/// only guide the inspector; <see cref="GameConfig.Validate"/> is the authority. Field documentation lives on
/// <see cref="GameConfig"/>.
/// </remarks>
[GlobalClass]
public partial class GameConfigResource : Resource
{
    [Export(PropertyHint.Range, "1,8,1")]
    public int SkillSlotCount { get; set; }

    [Export(PropertyHint.Range, "0,99,1")]
    public int HealChargeCount { get; set; }

    [Export(PropertyHint.Range, "1,1000000,1")]
    public int MaxEventsPerDrain { get; set; }

    [Export(PropertyHint.Range, "1,64,1")]
    public int MaxTriggerDepth { get; set; }

    /// <summary>Lowest percent modifier as a fraction (-1 = -100%).</summary>
    [Export(PropertyHint.Range, "-1,0,0.01")]
    public float ModifierPercentMin { get; set; }

    /// <summary>Highest percent modifier as a fraction (10 = +1000%).</summary>
    [Export(PropertyHint.Range, "0,100,0.01,or_greater")]
    public float ModifierPercentMax { get; set; }

    [Export(PropertyHint.Range, "1024,67108864,1024,suffix:B")]
    public int MaxSaveBytes { get; set; }

    [Export]
    public bool FriendlyFire { get; set; }

    /// <summary>
    /// Maps to the domain record and validates it. <paramref name="config"/> is null when
    /// <paramref name="errors"/> is not empty, so the game only ever gets a valid config.
    /// </summary>
    public bool TryToDefinition(out GameConfig? config, out IReadOnlyList<ConfigError> errors)
    {
        var candidate = new GameConfig
        {
            SkillSlotCount = SkillSlotCount,
            HealChargeCount = HealChargeCount,
            MaxEventsPerDrain = MaxEventsPerDrain,
            MaxTriggerDepth = MaxTriggerDepth,
            ModifierPercentRange = new PercentRange(ModifierPercentMin, ModifierPercentMax),
            MaxSaveBytes = MaxSaveBytes,
            FriendlyFire = FriendlyFire,
        };
        errors = candidate.Validate();
        config = errors.Count == 0 ? candidate : null;
        return config is not null;
    }
}
