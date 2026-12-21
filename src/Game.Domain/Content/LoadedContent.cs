using Game.Domain.Shared.Config;

namespace Game.Domain.Content;

/// <summary>Everything the game needs from content: the global config and the registry.</summary>
/// <param name="Config">The validated global config.</param>
/// <param name="Registry">All valid content.</param>
public sealed record LoadedContent(GameConfig Config, ContentRegistry Registry);
