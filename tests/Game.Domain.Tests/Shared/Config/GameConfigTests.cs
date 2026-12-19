using Game.Domain.Shared.Config;

namespace Game.Domain.Tests.Shared.Config;

public class GameConfigTests
{
    private static readonly GameConfig Valid = GameConfig.Defaults;

    [Fact]
    public void Defaults_are_valid() => Assert.Empty(GameConfig.Defaults.Validate());

    [Fact]
    public void Defaults_hold_the_design_numbers()
    {
        Assert.Equal(2, GameConfig.Defaults.SkillSlotCount);
        Assert.Equal(new PercentRange(-1, 10), GameConfig.Defaults.ModifierPercentRange);
    }

    public static TheoryData<string, GameConfig> InvalidConfigs => new()
    {
        { nameof(GameConfig.SkillSlotCount), Valid with { SkillSlotCount = 0 } },
        { nameof(GameConfig.SkillSlotCount), Valid with { SkillSlotCount = GameConfig.MaxSkillSlots + 1 } },
        { nameof(GameConfig.CheeseSlotCount), Valid with { CheeseSlotCount = -1 } },
        { nameof(GameConfig.MaxEventsPerDrain), Valid with { MaxEventsPerDrain = 0 } },
        { nameof(GameConfig.MaxTriggerDepth), Valid with { MaxTriggerDepth = 0 } },
        { nameof(GameConfig.MaxSaveBytes), Valid with { MaxSaveBytes = GameConfig.MinSaveBytes - 1 } },
        { nameof(GameConfig.ModifierPercentRange), Valid with { ModifierPercentRange = new(-1.5, 10) } },
        { nameof(GameConfig.ModifierPercentRange), Valid with { ModifierPercentRange = new(0.1, 10) } },
        { nameof(GameConfig.ModifierPercentRange), Valid with { ModifierPercentRange = new(-1, -0.5) } },
        { nameof(GameConfig.ModifierPercentRange), Valid with { ModifierPercentRange = new(double.NaN, 10) } },
        { nameof(GameConfig.ModifierPercentRange), Valid with { ModifierPercentRange = new(-1, double.PositiveInfinity) } },
    };

    [Theory]
    [MemberData(nameof(InvalidConfigs))]
    public void Out_of_range_values_are_reported_for_their_setting(string setting, GameConfig config)
    {
        var error = Assert.Single(config.Validate());

        Assert.Equal(setting, error.Setting);
        Assert.False(string.IsNullOrWhiteSpace(error.Message));
    }

    [Fact]
    public void Edge_values_are_valid()
    {
        var config = Valid with
        {
            SkillSlotCount = GameConfig.MaxSkillSlots,
            CheeseSlotCount = 0,
            MaxEventsPerDrain = 1,
            MaxTriggerDepth = 1,
            MaxSaveBytes = GameConfig.MinSaveBytes,
            ModifierPercentRange = new(0, 0),
        };

        Assert.Empty(config.Validate());
    }

    [Fact]
    public void Every_problem_is_reported_at_once()
    {
        var config = Valid with { SkillSlotCount = 0, MaxTriggerDepth = -3, ModifierPercentRange = new(-2, -1) };

        var settings = config.Validate().Select(error => error.Setting).ToList();

        Assert.Equal(
            [nameof(GameConfig.SkillSlotCount), nameof(GameConfig.MaxTriggerDepth), nameof(GameConfig.ModifierPercentRange), nameof(GameConfig.ModifierPercentRange)],
            settings);
    }

    [Fact]
    public void Messages_are_culture_invariant()
    {
        // The tests run under sv-SE, which would print U+2212 and a decimal comma.
        var errors = (Valid with { MaxTriggerDepth = -3, ModifierPercentRange = new(-1.5, 10) }).Validate();

        Assert.Equal("Must be 1 or more, but is -3.", errors[0].Message);
        Assert.Equal("Min must be between -1 (-100%) and 0, but is -1.5.", errors[1].Message);
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(10, true)]
    [InlineData(0.25, true)]
    [InlineData(-1.01, false)]
    [InlineData(10.01, false)]
    [InlineData(double.NaN, false)]
    public void PercentRange_contains_is_inclusive(double value, bool expected) =>
        Assert.Equal(expected, GameConfig.Defaults.ModifierPercentRange.Contains(value));
}
