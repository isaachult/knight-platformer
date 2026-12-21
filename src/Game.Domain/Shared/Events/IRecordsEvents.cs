namespace Game.Domain.Shared.Events;

/// <summary>
/// Something that records domain events while it changes (an aggregate, usually through an
/// <see cref="EventRecorder"/>). The use case dequeues them and publishes them with
/// <see cref="IEventBus.PublishAll"/> once the change is complete (decision 0006).
/// </summary>
public interface IRecordsEvents
{
    /// <summary>Returns the recorded events in order and empties the list, so nothing is published twice.</summary>
    IReadOnlyList<IDomainEvent> DequeueEvents();
}
