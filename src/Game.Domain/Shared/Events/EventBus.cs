using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Game.Domain.Shared.Logging;

namespace Game.Domain.Shared.Events;

/// <summary>
/// The one <see cref="IEventBus"/> implementation (decision 0006).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Events published during delivery are queued and delivered after the current one (FIFO).</item>
/// <item>Each event goes to a snapshot of its subscribers: a subscription disposed during delivery is
/// skipped; one added during delivery only receives later events.</item>
/// <item>A throwing handler is logged and doesn't stop the others. In debug mode the exceptions are
/// rethrown together as an <see cref="AggregateException"/> once the queue has drained.</item>
/// <item>More than <see cref="EventBusOptions.MaxEventsPerDrain"/> events in one drain: debug throws;
/// release logs once and discards the rest of that drain's queue.</item>
/// <item>Debug mode asserts that every call comes from the thread that created the bus.</item>
/// </list>
/// </remarks>
public sealed class EventBus : IEventBus
{
    private readonly Dictionary<Type, List<Subscription>> _subscribers = [];
    private readonly Queue<IDomainEvent> _queue = new();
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
    public IDisposable Subscribe<TEvent>(Action<TEvent> handler)
        where TEvent : IDomainEvent
    {
        ArgumentNullException.ThrowIfNull(handler);
        AssertOwnerThread();

        var type = typeof(TEvent);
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
                        throw new InvalidOperationException(message);
                    }

                    _log.Error(string.Create(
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

        foreach (var subscription in list.ToArray())
        {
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
                _log.Error(string.Create(CultureInfo.InvariantCulture, $"Handler for {domainEvent.GetType().Name} threw."), exception);
                if (_options.IsDebug)
                {
                    (handlerErrors ??= []).Add(exception);
                }
            }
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

            IsDisposed = true;
            bus.Remove(this);
        }
    }
}
