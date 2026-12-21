using Game.Domain.Shared.Events;

namespace Game.Domain.Tests.Shared.Events;

public class EventRecorderTests
{
    [Fact]
    public void DequeueEvents_returns_recorded_events_in_order_and_empties_the_recorder()
    {
        var recorder = new EventRecorder();
        recorder.RecordEvent(new Pinged("a"));
        recorder.RecordEvent(new Ponged("b"));

        Assert.True(recorder.HasEvents);
        var events = recorder.DequeueEvents();

        Assert.Equal([new Pinged("a"), new Ponged("b")], events);
        Assert.False(recorder.HasEvents);
        Assert.Empty(recorder.DequeueEvents());
    }

    [Fact]
    public void Dequeued_list_is_not_affected_by_later_recording()
    {
        var recorder = new EventRecorder();
        recorder.RecordEvent(new Pinged("a"));
        var first = recorder.DequeueEvents();

        recorder.RecordEvent(new Pinged("b"));

        Assert.Equal([new Pinged("a")], first);
    }
}
