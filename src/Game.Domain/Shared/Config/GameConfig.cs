using System.Globalization;

namespace Game.Domain.Shared.Config;

/// <summary>
/// Global tunables: design numbers that aren't part of any one piece of content (architecture
/// principle 14, "no design numbers in code"). The game reads them from
/// <c>game/content/config/game_config.tres</c> through <c>GameConfigResource.ToDefinition()</c>;
/// see <c>docs/recipes/how-to-add-a-config-setting.md</c>.
/// </summary>
/// <remarks>
/// Immutable. <see cref="Validate"/> reports out-of-range values as a list and never throws, so the
/// content validation (#19) can collect them with every other content error.
/// </remarks>
public sealed record GameConfig
{
    /// <summary>The smallest <see cref="MaxSaveBytes"/> that can hold a real save (1 KiB).</summary>
    public const int MinSaveBytes = 1024;

    /// <summary>Upper limit of <see cref="SkillSlotCount"/>, as far as the HUD and loadout screen can show.</summary>
    public const int MaxSkillSlots = 8;

    /// <summary>
    /// Values matching the shipped <c>game_config.tres</c> (a test keeps the two equal). For tests and
    /// test builders; the game itself always reads the resource.
    /// </summary>
    public static GameConfig Defaults { get; } = new()
    {
        SkillSlotCount = 2,
        CheeseSlotCount = 3,
        MaxEventsPerDrain = 1000,
        MaxTriggerDepth = 8,
        ModifierPercentRange = new PercentRange(-1, 10),
        MaxSaveBytes = 4 * 1024 * 1024,
    };

    /// <summary>Skills/spells the player equips in the loadout before a run (design: two). 1 to <see cref="MaxSkillSlots"/>.</summary>
    public required int SkillSlotCount { get; init; }

    /// <summary>Cheese wedges the player carries into a run, before cheesemonger upgrades. 0 or more (0 = a no-heal run).</summary>
    public required int CheeseSlotCount { get; init; }

    /// <summary>
    /// Events the bus delivers in one drain before it assumes an event loop (decision 0006): debug builds
    /// throw, release builds log once and drop the rest of that drain. 1 or more.
    /// </summary>
    public required int MaxEventsPerDrain { get; init; }

    /// <summary>
    /// How deep effects may trigger other effects (decision 0005); a status tick is depth 1. Past it,
    /// debug builds throw and release builds stop the chain. 1 or more.
    /// </summary>
    public required int MaxTriggerDepth { get; init; }

    /// <summary>
    /// Percent modifier values (fractions) that content may use (decision 0005); the mapping rejects
    /// values outside it. Min is -1 (-100%) or more and at most 0; max is at least 0; both finite.
    /// </summary>
    public required PercentRange ModifierPercentRange { get; init; }

    /// <summary>
    /// Largest save document, in bytes, that is written or parsed (decision 0009): bigger files are
    /// refused before parsing. At least <see cref="MinSaveBytes"/>.
    /// </summary>
    public required int MaxSaveBytes { get; init; }

    /// <summary>Checks every setting against its bounds. Returns an empty list when valid; never throws.</summary>
    public IReadOnlyList<ConfigError> Validate()
    {
        var errors = new List<ConfigError>();

        RequireInRange(errors, nameof(SkillSlotCount), SkillSlotCount, 1, MaxSkillSlots);
        RequireAtLeast(errors, nameof(CheeseSlotCount), CheeseSlotCount, 0);
        RequireAtLeast(errors, nameof(MaxEventsPerDrain), MaxEventsPerDrain, 1);
        RequireAtLeast(errors, nameof(MaxTriggerDepth), MaxTriggerDepth, 1);
        RequireAtLeast(errors, nameof(MaxSaveBytes), MaxSaveBytes, MinSaveBytes);

        var (min, max) = ModifierPercentRange;
        if (!double.IsFinite(min) || !double.IsFinite(max))
        {
            errors.Add(new(nameof(ModifierPercentRange), Invariant($"Min and max must be finite numbers, but are {min} and {max}.")));
        }
        else
        {
            if (min < -1 || min > 0)
            {
                errors.Add(new(nameof(ModifierPercentRange), Invariant($"Min must be between -1 (-100%) and 0, but is {min}.")));
            }

            if (max < 0)
            {
                errors.Add(new(nameof(ModifierPercentRange), Invariant($"Max must be 0 or more, but is {max}.")));
            }
        }

        return errors;
    }

    private static void RequireAtLeast(List<ConfigError> errors, string setting, int value, int min)
    {
        if (value < min)
        {
            errors.Add(new(setting, Invariant($"Must be {min} or more, but is {value}.")));
        }
    }

    private static void RequireInRange(List<ConfigError> errors, string setting, int value, int min, int max)
    {
        if (value < min || value > max)
        {
            errors.Add(new(setting, Invariant($"Must be between {min} and {max}, but is {value}.")));
        }
    }

    private static string Invariant(FormattableString message) => message.ToString(CultureInfo.InvariantCulture);
}
