namespace Game.Domain.Shared.Events;

/// <summary>Settings for <see cref="EventBus"/>.</summary>
public sealed record EventBusOptions
{
    /// <summary>Default cap on events delivered in one drain.</summary>
    // GameRoot passes GameConfig.MaxEventsPerDrain; this default is for tests and other callers.
    public const int DefaultMaxEventsPerDrain = 1000;

    /// <summary>
    /// Debug behaviour: assert the main thread, rethrow handler exceptions as an
    /// <see cref="AggregateException"/> after the drain, and throw when the cap is exceeded.
    /// The Godot side passes <c>OS.IsDebugBuild()</c>; the domain never asks the engine.
    /// </summary>
    public bool IsDebug { get; init; }

    /// <summary>
    /// Most events delivered in one drain (one outer <see cref="IEventBus.Publish{TEvent}"/>
    /// including everything published by its handlers). Catches event loops.
    /// </summary>
    public int MaxEventsPerDrain { get; init; } = DefaultMaxEventsPerDrain;
}
