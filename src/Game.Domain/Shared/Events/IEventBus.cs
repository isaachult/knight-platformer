namespace Game.Domain.Shared.Events;

/// <summary>
/// The in-process event bus (decision 0006). Synchronous, main thread only, FIFO, and delivery by
/// the event's exact runtime type: subscribing to a base type or interface receives nothing.
/// </summary>
public interface IEventBus
{
    /// <summary>
    /// Publishes an event. Outside delivery it is delivered immediately; during delivery it is
    /// queued and delivered after the current event.
    /// </summary>
    void Publish<TEvent>(TEvent domainEvent)
        where TEvent : IDomainEvent;

    /// <summary>
    /// Publishes several events in order, then delivers them in one drain (one use case's
    /// <see cref="IRecordsEvents.DequeueEvents"/> result). During delivery they are only queued.
    /// </summary>
    void PublishAll(IReadOnlyList<IDomainEvent> events);

    /// <summary>
    /// Subscribes to events of exactly <typeparamref name="TEvent"/>. Dispose the result to
    /// unsubscribe (nodes: subscribe in <c>_EnterTree</c>, dispose in <c>_ExitTree</c>).
    /// <typeparamref name="TEvent"/> must be a concrete type: interfaces and abstract types are
    /// rejected, because exact-type delivery would never reach them.
    /// </summary>
    IDisposable Subscribe<TEvent>(Action<TEvent> handler)
        where TEvent : IDomainEvent;
}
