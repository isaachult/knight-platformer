using System;
using Game.Features.Combat;

namespace Game.Tests.Features.Combat;

public class HitTrackerTests
{
    private const float Repeat = 1f;

    [Fact]
    public void A_target_that_enters_is_due()
    {
        var tracker = new HitTracker<int>();
        tracker.Enter(7);
        tracker.Enter(7);

        Assert.Equal(1, tracker.Count);
        Assert.Equal(7, tracker[0]);
        Assert.True(tracker.IsDue(0, Repeat));
    }

    [Fact]
    public void A_hit_that_does_not_land_leaves_the_target_due()
    {
        var tracker = new HitTracker<int>();
        tracker.Enter(7);

        tracker.Record(0, landed: false);

        Assert.True(tracker.IsDue(0, Repeat));
    }

    [Fact]
    public void After_a_landed_hit_the_target_is_due_again_after_the_repeat_time()
    {
        var tracker = new HitTracker<int>();
        tracker.Enter(7);
        tracker.Record(0, landed: true);

        tracker.Advance(0.6f);
        Assert.False(tracker.IsDue(0, Repeat));

        tracker.Advance(0.4f);
        Assert.True(tracker.IsDue(0, Repeat));
    }

    [Fact]
    public void Without_a_repeat_time_a_target_is_hit_once_per_entry()
    {
        var tracker = new HitTracker<int>();
        tracker.Enter(7);
        tracker.Record(0, landed: true);
        tracker.Advance(100f);
        Assert.False(tracker.IsDue(0, 0f));

        tracker.Exit(7);
        tracker.Enter(7);
        Assert.True(tracker.IsDue(0, 0f));
    }

    [Fact]
    public void Leaving_forgets_a_target()
    {
        var tracker = new HitTracker<int>();
        tracker.Enter(1);
        tracker.Enter(2);
        tracker.Exit(1);
        tracker.Exit(99);

        Assert.Equal(1, tracker.Count);
        Assert.Equal(2, tracker[0]);
    }

    [Fact]
    public void Resetting_hits_makes_everyone_inside_due_again_without_leaving()
    {
        var tracker = new HitTracker<int>();
        tracker.Enter(1);
        tracker.Record(0, landed: true);
        Assert.False(tracker.IsDue(0, 0f));

        tracker.ResetHits();

        Assert.Equal(1, tracker.Count);
        Assert.True(tracker.IsDue(0, 0f));
    }

    [Fact]
    public void A_whole_second_of_frames_reaches_a_one_second_repeat()
    {
        var tracker = new HitTracker<int>();
        tracker.Enter(1);
        tracker.Record(0, landed: true);

        for (var i = 0; i < 59; i++)
        {
            tracker.Advance(1f / 60f);
        }

        Assert.False(tracker.IsDue(0, Repeat));
        tracker.Advance(1f / 60f);
        Assert.True(tracker.IsDue(0, Repeat));
    }

    [Fact]
    public void Reference_targets_are_told_apart_by_identity()
    {
        var a = new object();
        var b = new object();
        var tracker = new HitTracker<object>();
        tracker.Enter(a);
        tracker.Enter(b);
        tracker.Enter(a);

        Assert.Equal(2, tracker.Count);
        tracker.Exit(a);
        Assert.Same(b, tracker[0]);
    }

    [Fact]
    public void Steady_state_tracking_allocates_nothing()
    {
        var tracker = new HitTracker<int>();
        tracker.Enter(1);
        tracker.Enter(2);
        Action step = () =>
        {
            tracker.Advance(1f / 60f);
            for (var i = 0; i < tracker.Count; i++)
            {
                if (tracker.IsDue(i, Repeat))
                {
                    tracker.Record(i, landed: true);
                }
            }

            tracker.Exit(2);
            tracker.Enter(2);
        };

        for (var i = 0; i < 3; i++)
        {
            step();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
        {
            step();
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
