namespace Game.Domain.Shared.Events;

/// <summary>
/// Collects the events an aggregate records while it changes. Aggregates record; they don't
/// publish. The use case that changed the aggregate calls <see cref="DequeueEvents"/> and publishes
/// the result once the change is complete (decision 0006).
/// </summary>
public sealed class EventRecorder : IRecordsEvents
{
    private readonly List<IDomainEvent> _events = [];

    /// <summary>True if events are waiting to be dequeued.</summary>
    public bool HasEvents => _events.Count > 0;

    /// <summary>Records an event, in order.</summary>
    public void RecordEvent(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _events.Add(domainEvent);
    }

    /// <summary>Returns the recorded events in order and empties the recorder.</summary>
    public IReadOnlyList<IDomainEvent> DequeueEvents()
    {
        if (_events.Count == 0)
        {
            return [];
        }

        var events = _events.ToArray();
        _events.Clear();
        return events;
    }
}
