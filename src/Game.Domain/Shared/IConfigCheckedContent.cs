using Game.Domain.Shared.Config;

namespace Game.Domain.Shared;

/// <summary>
/// Content whose validity also depends on the game config (for example modifiers, whose percents must lie in
/// <see cref="GameConfig.ModifierPercentRange"/>). Content loading calls <see cref="CheckConfig"/> once the config
/// is valid; an item with problems is rejected like any invalid item, and so is content that references it.
/// </summary>
public interface IConfigCheckedContent
{
    /// <summary>Adds one line to <paramref name="problems"/> per value the config doesn't allow.</summary>
    void CheckConfig(GameConfig config, ICollection<string> problems);
}
