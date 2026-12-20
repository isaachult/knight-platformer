namespace Game.Domain.Shared.Config;

/// <summary>One problem found by <see cref="GameConfig.Validate"/>.</summary>
/// <param name="Setting">The <see cref="GameConfig"/> property name, e.g. <c>SkillSlotCount</c>.</param>
/// <param name="Message">What is wrong, in English (a developer message, not player-facing text).</param>
public sealed record ConfigError(string Setting, string Message);
