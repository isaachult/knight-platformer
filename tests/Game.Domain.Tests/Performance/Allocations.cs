namespace Game.Domain.Tests.Performance;

/// <summary>
/// Measures how many bytes an action allocates on the calling thread (decision 0011).
/// </summary>
internal static class Allocations
{
    /// <summary>
    /// Runs <paramref name="action"/> <paramref name="warmup"/> times (so JIT and one-off lazy work
    /// don't count), then <paramref name="iterations"/> times, and returns the bytes allocated by the
    /// measured runs. Pass a delegate created once, outside this call: creating it here would be counted.
    /// The counter is per thread, so tests running in parallel don't disturb each other.
    /// </summary>
    public static long Measure(Action action, int warmup = 3, int iterations = 1000)
    {
        ArgumentNullException.ThrowIfNull(action);
        for (var i = 0; i < warmup; i++)
        {
            action();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < iterations; i++)
        {
            action();
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
