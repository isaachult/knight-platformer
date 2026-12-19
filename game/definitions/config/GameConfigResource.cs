using Game.Domain.Shared.Config;
using Godot;

namespace Game.Definitions.Config;

/// <summary>
/// Editor-side form of <see cref="GameConfig"/>: the one instance is
/// <c>res://content/config/game_config.tres</c>. Edit numbers there, not in code.
/// </summary>
/// <remarks>
/// Properties start at C# defaults (0), not at <see cref="GameConfig.Defaults"/>, so Godot writes every
/// value into the .tres and the file alone decides the game's numbers. The range hints only guide the
/// inspector; <see cref="GameConfig.Validate"/> is the authority. Field documentation lives on
/// <see cref="GameConfig"/>.
/// </remarks>
[GlobalClass]
public partial class GameConfigResource : Resource
{
    [Export(PropertyHint.Range, "1,8,1")]
    public int SkillSlotCount { get; set; }

    [Export(PropertyHint.Range, "0,10,1,or_greater")]
    public int CheeseSlotCount { get; set; }

    [Export(PropertyHint.Range, "1,10000,1,or_greater")]
    public int MaxEventsPerDrain { get; set; }

    [Export(PropertyHint.Range, "1,32,1,or_greater")]
    public int MaxTriggerDepth { get; set; }

    /// <summary>Lowest percent modifier as a fraction (-1 = -100%).</summary>
    [Export(PropertyHint.Range, "-1,0,0.01")]
    public double ModifierPercentMin { get; set; }

    /// <summary>Highest percent modifier as a fraction (10 = +1000%).</summary>
    [Export(PropertyHint.Range, "0,100,0.01,or_greater")]
    public double ModifierPercentMax { get; set; }

    [Export(PropertyHint.Range, "1024,67108864,1024,or_greater,suffix:B")]
    public int MaxSaveBytes { get; set; }

    /// <summary>Maps to the domain record. Doesn't validate: the content loader (#19) calls <see cref="GameConfig.Validate"/>.</summary>
    public GameConfig ToDefinition() => new()
    {
        SkillSlotCount = SkillSlotCount,
        CheeseSlotCount = CheeseSlotCount,
        MaxEventsPerDrain = MaxEventsPerDrain,
        MaxTriggerDepth = MaxTriggerDepth,
        ModifierPercentRange = new PercentRange(ModifierPercentMin, ModifierPercentMax),
        MaxSaveBytes = MaxSaveBytes,
    };
}
