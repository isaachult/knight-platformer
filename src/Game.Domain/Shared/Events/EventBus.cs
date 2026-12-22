using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Game.Domain.Shared.Logging;

namespace Game.Domain.Shared.Events;

/// <summary>
/// The one <see cref="IEventBus"/> implementation (decision 0006).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Events published during delivery are queued and delivered after the current one (FIFO).
/// <see cref="PublishAll"/> enqueues a batch and drains once.</item>
/// <item>Each event goes to a snapshot of its subscribers: a subscription disposed during delivery is
/// skipped; one added during delivery only receives later events.</item>
/// <item>A throwing handler is logged and doesn't stop the others. In debug mode the exceptions are
/// rethrown together as an <see cref="AggregateException"/> once the queue has drained.</item>
/// <item>More than <see cref="EventBusOptions.MaxEventsPerDrain"/> events in one drain: debug throws an
/// <see cref="AggregateException"/> (the cap error first, then any handler errors); release logs once
/// and discards the rest of that drain's queue.</item>
/// <item>Debug mode asserts that every call (including disposing a subscription) comes from the thread
/// that created the bus. Release builds don't check threads; any cross-thread use is a bug.</item>
/// <item>A throwing <see cref="IGameLog"/> never breaks delivery: logging failures are swallowed.</item>
/// </list>
/// </remarks>
public sealed class EventBus : IEventBus
{
    private readonly Dictionary<Type, List<Subscription>> _subscribers = [];
    private readonly Queue<IDomainEvent> _queue = new();

    // Reused snapshot of one event's subscribers. Deliver is never re-entered (events published from a
    // handler are queued while _isDispatching is set), so one buffer is enough.
    private readonly List<Subscription> _snapshot = [];
    private readonly EventBusOptions _options;
    private readonly IGameLog _log;
    private readonly int _ownerThreadId;
    private bool _isDispatching;

    /// <summary>Creates a bus owned by the calling thread (the main thread).</summary>
    public EventBus(EventBusOptions options, IGameLog log)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.MaxEventsPerDrain);

        _options = options;
        _log = log;
        _ownerThreadId = Environment.CurrentManagedThreadId;
    }

    /// <summary>Number of live subscriptions. Debug builds log it at scene changes to spot leaks.</summary>
    public int SubscriberCount => _subscribers.Values.Sum(list => list.Count);

    /// <inheritdoc />
    public void Publish<TEvent>(TEvent domainEvent)
        where TEvent : IDomainEvent
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        AssertOwnerThread();

        _queue.Enqueue(domainEvent);
        if (!_isDispatching)
        {
            Drain();
        }
    }

    /// <inheritdoc />
    public void PublishAll(IReadOnlyList<IDomainEvent> events)
    {
        ArgumentNullException.ThrowIfNull(events);
        foreach (var domainEvent in events)
        {
            if (domainEvent is null)
            {
                throw new ArgumentException("Events must not contain null.", nameof(events));
            }
        }

        AssertOwnerThread();
        if (events.Count == 0)
        {
            return;
        }

        foreach (var domainEvent in events)
        {
            _queue.Enqueue(domainEvent);
        }

        if (!_isDispatching)
        {
            Drain();
        }
    }

    /// <inheritdoc />
    public IDisposable Subscribe<TEvent>(Action<TEvent> handler)
        where TEvent : IDomainEvent
    {
        ArgumentNullException.ThrowIfNull(handler);
        var type = typeof(TEvent);
        if (type.IsInterface || type.IsAbstract)
        {
            throw new ArgumentException(
                $"Cannot subscribe to {type.Name}: delivery is by exact event type, so an interface or abstract type would never receive anything.",
                nameof(handler));
        }

        AssertOwnerThread();

        if (!_subscribers.TryGetValue(type, out var list))
        {
            list = [];
            _subscribers.Add(type, list);
        }

        var subscription = new Subscription(this, type, e => handler((TEvent)e));
        list.Add(subscription);
        return subscription;
    }

    private void Drain()
    {
        _isDispatching = true;
        List<Exception>? handlerErrors = null;
        var delivered = 0;
        try
        {
            while (_queue.TryDequeue(out var domainEvent))
            {
                if (++delivered > _options.MaxEventsPerDrain)
                {
                    var message = string.Create(
                        CultureInfo.InvariantCulture,
                        $"Event bus delivered more than {_options.MaxEventsPerDrain} events in one drain (next: {domainEvent.GetType().Name}); likely an event loop.");
                    if (_options.IsDebug)
                    {
                        throw new AggregateException(
                            message,
                            [new InvalidOperationException(message), .. handlerErrors ?? []]);
                    }

                    LogError(string.Create(
                        CultureInfo.InvariantCulture,
                        $"{message} Discarding the remaining {_queue.Count + 1} queued events."));
                    break;
                }

                Deliver(domainEvent, ref handlerErrors);
            }
        }
        finally
        {
            _queue.Clear();
            _isDispatching = false;
        }

        if (handlerErrors is not null)
        {
            throw new AggregateException("One or more event handlers threw.", handlerErrors);
        }
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "A throwing handler must not stop delivery to the others (decision 0006).")]
    private void Deliver(IDomainEvent domainEvent, ref List<Exception>? handlerErrors)
    {
        if (!_subscribers.TryGetValue(domainEvent.GetType(), out var list) || list.Count == 0)
        {
            return;
        }

        _snapshot.Clear();
        _snapshot.AddRange(list);
        try
        {
            for (var i = 0; i < _snapshot.Count; i++)
            {
                var subscription = _snapshot[i];
                if (subscription.IsDisposed)
                {
                    continue;
                }

                try
                {
                    subscription.Handler(domainEvent);
                }
                catch (Exception exception)
                {
                    LogError(string.Create(CultureInfo.InvariantCulture, $"Handler for {domainEvent.GetType().Name} threw."), exception);
                    if (_options.IsDebug)
                    {
                        (handlerErrors ??= []).Add(exception);
                    }
                }
            }
        }
        finally
        {
            _snapshot.Clear();
        }
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "A failing log must not break delivery, and there is nowhere else to report it.")]
    private void LogError(string message, Exception? exception = null)
    {
        try
        {
            _log.Error(message, exception);
        }
        catch (Exception)
        {
            // Swallowed on purpose: see the justification above.
        }
    }

    private void AssertOwnerThread()
    {
        if (_options.IsDebug && Environment.CurrentManagedThreadId != _ownerThreadId)
        {
            throw new InvalidOperationException(
                "The event bus is main-thread only: it was used from a different thread than the one that created it.");
        }
    }

    private void Remove(Subscription subscription)
    {
        AssertOwnerThread();
        if (_subscribers.TryGetValue(subscription.EventType, out var list))
        {
            _ = list.Remove(subscription);
        }
    }

    private sealed class Subscription(EventBus bus, Type eventType, Action<IDomainEvent> handler) : IDisposable
    {
        public Type EventType { get; } = eventType;

        public Action<IDomainEvent> Handler { get; } = handler;

        public bool IsDisposed { get; private set; }

        public void Dispose()
        {
            if (IsDisposed)
            {
                return;
            }

            // Remove first: if it throws (wrong thread in debug), the subscription stays live and
            // consistent, and disposing again on the right thread works.
            bus.Remove(this);
            IsDisposed = true;
        }
    }
}
