using Game.Domain.Content;
using Game.Domain.Shared.Config;
using Game.Domain.Shared.Logging;

namespace Game.App;

/// <summary>What the game's composition root provides to the rest of the game.</summary>
/// <param name="Config">The validated global config.</param>
/// <param name="Content">All valid content.</param>
/// <param name="Log">The domain log port.</param>
public sealed record Services(GameConfig Config, ContentRegistry Content, IGameLog Log);
