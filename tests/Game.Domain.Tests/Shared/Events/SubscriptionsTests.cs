using Game.Domain.Shared.Events;
using Game.Domain.Tests.Fakes;

namespace Game.Domain.Tests.Shared.Events;

public class SubscriptionsTests
{
    [Fact]
    public void Dispose_unsubscribes_everything_and_empties_the_collection()
    {
        var bus = new EventBus(new EventBusOptions { IsDebug = true }, new RecordingGameLog());
        var received = 0;
        var subscriptions = new Subscriptions();
        subscriptions.Add(bus.Subscribe<Pinged>(_ => received++));
        subscriptions.Add(bus.Subscribe<Ponged>(_ => received++));

        subscriptions.Dispose();
        bus.Publish(new Pinged("a"));
        bus.Publish(new Ponged("b"));

        Assert.Equal(0, received);
        Assert.Equal(0, bus.SubscriberCount);
        Assert.Equal(0, subscriptions.Count);
    }

    [Fact]
    public void Can_be_reused_after_dispose_like_a_node_reentering_the_tree()
    {
        var bus = new EventBus(new EventBusOptions { IsDebug = true }, new RecordingGameLog());
        var received = 0;
        var subscriptions = new Subscriptions();

        subscriptions.Add(bus.Subscribe<Pinged>(_ => received++));
        subscriptions.Dispose();
        subscriptions.Add(bus.Subscribe<Pinged>(_ => received++));
        bus.Publish(new Pinged("a"));

        Assert.Equal(1, received);
        Assert.Equal(1, subscriptions.Count);
    }

    [Fact]
    public void Disposes_newest_first()
    {
        var order = new List<string>();
        var subscriptions = new Subscriptions();
        subscriptions.Add(new Probe("first", order));
        subscriptions.Add(new Probe("second", order));

        subscriptions.Dispose();

        Assert.Equal(["second", "first"], order);
    }

    private sealed class Probe(string name, List<string> order) : IDisposable
    {
        public void Dispose() => order.Add(name);
    }
}
