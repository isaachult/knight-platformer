using Game.Domain.Shared.Events;
using Game.Domain.Tests.Fakes;

namespace Game.Domain.Tests.Shared.Events;

public class EventBusTests
{
    private readonly RecordingGameLog _log = new();

    private EventBus CreateBus(bool isDebug, int maxEventsPerDrain = EventBusOptions.DefaultMaxEventsPerDrain) =>
        new(new EventBusOptions { IsDebug = isDebug, MaxEventsPerDrain = maxEventsPerDrain }, _log);

    [Fact]
    public void Delivers_to_all_subscribers_of_the_event_type_in_subscription_order()
    {
        var bus = CreateBus(isDebug: true);
        var received = new List<string>();
        _ = bus.Subscribe<Pinged>(e => received.Add("first:" + e.Name));
        _ = bus.Subscribe<Pinged>(e => received.Add("second:" + e.Name));

        bus.Publish(new Pinged("a"));

        Assert.Equal(["first:a", "second:a"], received);
    }

    [Fact]
    public void Delivers_by_exact_runtime_type_only()
    {
        var bus = CreateBus(isDebug: true);
        var received = new List<string>();
        _ = bus.Subscribe<BaseHappened>(_ => received.Add("base"));
        _ = bus.Subscribe<DerivedHappened>(_ => received.Add("derived"));
        _ = bus.Subscribe<IDomainEvent>(_ => received.Add("interface"));
        _ = bus.Subscribe<Ponged>(_ => received.Add("other"));

        bus.Publish(new DerivedHappened());
        IDomainEvent asInterface = new DerivedHappened();
        bus.Publish(asInterface);

        Assert.Equal(["derived", "derived"], received);
    }

    [Fact]
    public void Events_published_during_delivery_are_queued_and_delivered_after_the_current_one()
    {
        var bus = CreateBus(isDebug: true);
        var log = new List<string>();
        _ = bus.Subscribe<Pinged>(e =>
        {
            log.Add("ping1:" + e.Name);
            bus.Publish(new Ponged(e.Name));
            log.Add("ping1-done:" + e.Name);
        });
        _ = bus.Subscribe<Pinged>(e => log.Add("ping2:" + e.Name));
        _ = bus.Subscribe<Ponged>(e =>
        {
            log.Add("pong:" + e.Name);
            if (e.Name == "a")
            {
                bus.Publish(new Pinged("b"));
            }
        });

        bus.Publish(new Pinged("a"));

        Assert.Equal(
            ["ping1:a", "ping1-done:a", "ping2:a", "pong:a", "ping1:b", "ping1-done:b", "ping2:b", "pong:b"],
            log);
    }

    [Fact]
    public void A_subscription_disposed_during_delivery_is_skipped_for_that_event()
    {
        var bus = CreateBus(isDebug: true);
        var received = new List<string>();
        IDisposable? second = null;
        _ = bus.Subscribe<Pinged>(_ =>
        {
            received.Add("first");
            second!.Dispose();
        });
        second = bus.Subscribe<Pinged>(_ => received.Add("second"));

        bus.Publish(new Pinged("a"));
        bus.Publish(new Pinged("b"));

        Assert.Equal(["first", "first"], received);
    }

    [Fact]
    public void A_subscription_added_during_delivery_only_receives_later_events()
    {
        var bus = CreateBus(isDebug: true);
        var received = new List<string>();
        var added = false;
        _ = bus.Subscribe<Pinged>(e =>
        {
            received.Add("first:" + e.Name);
            if (!added)
            {
                added = true;
                _ = bus.Subscribe<Pinged>(late => received.Add("late:" + late.Name));
            }
        });

        bus.Publish(new Pinged("a"));
        bus.Publish(new Pinged("b"));

        Assert.Equal(["first:a", "first:b", "late:b"], received);
    }

    [Fact]
    public void Disposing_a_subscription_stops_delivery_and_is_idempotent()
    {
        var bus = CreateBus(isDebug: true);
        var count = 0;
        var subscription = bus.Subscribe<Pinged>(_ => count++);

        bus.Publish(new Pinged("a"));
        subscription.Dispose();
        subscription.Dispose();
        bus.Publish(new Pinged("b"));

        Assert.Equal(1, count);
        Assert.Equal(0, bus.SubscriberCount);
    }

    [Fact]
    public void SubscriberCount_tracks_live_subscriptions()
    {
        var bus = CreateBus(isDebug: true);
        var a = bus.Subscribe<Pinged>(_ => { });
        _ = bus.Subscribe<Ponged>(_ => { });

        Assert.Equal(2, bus.SubscriberCount);
        a.Dispose();
        Assert.Equal(1, bus.SubscriberCount);
    }

    [Fact]
    public void Debug_collects_handler_exceptions_and_rethrows_them_after_the_queue_drains()
    {
        var bus = CreateBus(isDebug: true);
        var received = new List<string>();
        _ = bus.Subscribe<Pinged>(e =>
        {
            bus.Publish(new Ponged(e.Name));
            throw new InvalidOperationException("ping failed");
        });
        _ = bus.Subscribe<Pinged>(_ => received.Add("ping2"));
        _ = bus.Subscribe<Ponged>(_ => throw new ArgumentException("pong failed"));
        _ = bus.Subscribe<Ponged>(_ => received.Add("pong2"));

        var thrown = Assert.Throws<AggregateException>(() => bus.Publish(new Pinged("a")));

        Assert.Equal(["ping2", "pong2"], received);
        Assert.Collection(
            thrown.InnerExceptions,
            e => Assert.Equal("ping failed", Assert.IsType<InvalidOperationException>(e).Message),
            e => Assert.Equal("pong failed", Assert.IsType<ArgumentException>(e).Message));
        Assert.Equal(2, _log.Errors.Count);
    }

    [Fact]
    public void Release_logs_a_throwing_handler_and_keeps_delivering()
    {
        var bus = CreateBus(isDebug: false);
        var received = new List<string>();
        var failure = new InvalidOperationException("boom");
        _ = bus.Subscribe<Pinged>(_ => throw failure);
        _ = bus.Subscribe<Pinged>(e => received.Add(e.Name));

        bus.Publish(new Pinged("a"));
        bus.Publish(new Pinged("b"));

        Assert.Equal(["a", "b"], received);
        Assert.Equal(2, _log.Errors.Count);
        Assert.Same(failure, _log.Errors[0].Exception);
    }

    [Fact]
    public void The_bus_is_usable_again_after_a_handler_threw()
    {
        var bus = CreateBus(isDebug: true);
        var throwNext = true;
        var received = new List<string>();
        _ = bus.Subscribe<Pinged>(e =>
        {
            if (throwNext)
            {
                throwNext = false;
                throw new InvalidOperationException("once");
            }

            received.Add(e.Name);
        });

        _ = Assert.Throws<AggregateException>(() => bus.Publish(new Pinged("a")));
        bus.Publish(new Pinged("b"));

        // "b" was delivered immediately: the dispatching flag was reset, nothing stayed queued.
        Assert.Equal(["b"], received);
    }

    [Fact]
    public void The_bus_is_usable_again_after_the_debug_cap_threw()
    {
        var bus = CreateBus(isDebug: true, maxEventsPerDrain: 3);
        var loop = true;
        var pings = 0;
        _ = bus.Subscribe<Pinged>(e =>
        {
            pings++;
            if (loop)
            {
                bus.Publish(e);
            }
        });

        _ = Assert.Throws<InvalidOperationException>(() => bus.Publish(new Pinged("loop")));
        loop = false;
        pings = 0;
        bus.Publish(new Pinged("after"));

        Assert.Equal(1, pings);
    }

    [Fact]
    public void Debug_throws_when_a_drain_exceeds_the_cap()
    {
        var bus = CreateBus(isDebug: true, maxEventsPerDrain: 5);
        var delivered = 0;
        _ = bus.Subscribe<Pinged>(e =>
        {
            delivered++;
            bus.Publish(e);
        });

        var thrown = Assert.Throws<InvalidOperationException>(() => bus.Publish(new Pinged("loop")));

        Assert.Equal(5, delivered);
        Assert.Contains("more than 5 events", thrown.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Release_logs_once_discards_the_rest_of_the_drain_and_keeps_working_when_the_cap_is_exceeded()
    {
        var bus = CreateBus(isDebug: false, maxEventsPerDrain: 5);
        var loop = true;
        var delivered = 0;
        _ = bus.Subscribe<Pinged>(e =>
        {
            delivered++;
            if (loop)
            {
                // Two new events per event: the queue grows, so the cap must discard the rest.
                bus.Publish(e);
                bus.Publish(e);
            }
        });

        bus.Publish(new Pinged("loop"));

        Assert.Equal(5, delivered);
        var error = Assert.Single(_log.Errors);
        Assert.Contains("more than 5 events", error.Message, StringComparison.Ordinal);

        loop = false;
        delivered = 0;
        bus.Publish(new Pinged("after"));
        Assert.Equal(1, delivered);
        Assert.Single(_log.Errors);
    }

    [Fact]
    public void Events_up_to_the_cap_are_all_delivered()
    {
        var bus = CreateBus(isDebug: true, maxEventsPerDrain: 3);
        var delivered = 0;
        _ = bus.Subscribe<Pinged>(e =>
        {
            delivered++;
            if (delivered < 3)
            {
                bus.Publish(e);
            }
        });

        bus.Publish(new Pinged("a"));

        Assert.Equal(3, delivered);
    }

    [Fact]
    public async Task Debug_rejects_use_from_another_thread()
    {
        var bus = CreateBus(isDebug: true);

        var publishError = await RunOnNewThread(() => bus.Publish(new Pinged("a")));
        var subscribeError = await RunOnNewThread(() => bus.Subscribe<Pinged>(_ => { }));

        Assert.IsType<InvalidOperationException>(publishError);
        Assert.IsType<InvalidOperationException>(subscribeError);
    }

    [Fact]
    public async Task Release_does_not_check_the_thread()
    {
        var bus = CreateBus(isDebug: false);

        var publishError = await RunOnNewThread(() => bus.Publish(new Pinged("a")));

        Assert.Null(publishError);
    }

    [Fact]
    public void Rejects_invalid_arguments()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => CreateBus(isDebug: true, maxEventsPerDrain: 0));
        var bus = CreateBus(isDebug: true);
        _ = Assert.Throws<ArgumentNullException>(() => bus.Publish<Pinged>(null!));
        _ = Assert.Throws<ArgumentNullException>(() => bus.Subscribe<Pinged>(null!));
    }

    private static Task<Exception?> RunOnNewThread(Action action)
    {
        var completion = new TaskCompletionSource<Exception?>();
        var thread = new Thread(() =>
        {
            try
            {
                action();
                completion.SetResult(null);
            }
            catch (InvalidOperationException exception)
            {
                completion.SetResult(exception);
            }
        });
        thread.Start();
        return completion.Task;
    }
}
