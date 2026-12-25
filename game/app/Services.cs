using Game.Domain.Content;
using Game.Domain.Shared.Config;
using Game.Domain.Shared.Events;
using Game.Domain.Shared.Logging;
using Game.Features.Input;

namespace Game.App;

/// <summary>What the game's composition root provides to the rest of the game.</summary>
/// <param name="Config">The validated global config.</param>
/// <param name="Content">All valid content.</param>
/// <param name="Log">The domain log port.</param>
/// <param name="Events">The event bus.</param>
/// <param name="InputDevices">Which device (keyboard and mouse, or controller) was used last.</param>
/// <param name="AimAssist">Controller aim assist tuning.</param>
/// <param name="Scenes">Opens and reloads scenes (the <see cref="SceneRouter"/>).</param>
/// <param name="IsDebug">Whether this is a debug build (extra checks, logging and dev tools).</param>
public sealed record Services(
    GameConfig Config,
    ContentRegistry Content,
    IGameLog Log,
    IEventBus Events,
    InputDeviceTracker InputDevices,
    AimAssistSettings AimAssist,
    ISceneNavigator Scenes,
    bool IsDebug);
