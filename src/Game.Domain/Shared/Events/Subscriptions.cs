namespace Game.Domain.Shared.Events;

/// <summary>
/// Holds subscriptions so a node can drop them all at once: add them in <c>_EnterTree</c>, call
/// <see cref="Dispose"/> in <c>_ExitTree</c>. Reusable: after <see cref="Dispose"/> it is empty and
/// can collect new subscriptions when the node re-enters the tree.
/// </summary>
public sealed class Subscriptions : IDisposable
{
    private readonly List<IDisposable> _items = [];

    /// <summary>Number of subscriptions held.</summary>
    public int Count => _items.Count;

    /// <summary>Adds a subscription (typically the result of <see cref="IEventBus.Subscribe{TEvent}"/>).</summary>
    public void Add(IDisposable subscription)
    {
        ArgumentNullException.ThrowIfNull(subscription);
        _items.Add(subscription);
    }

    /// <summary>Disposes every held subscription (newest first) and empties the collection.</summary>
    public void Dispose()
    {
        var items = _items.ToArray();
        _items.Clear();
        for (var i = items.Length - 1; i >= 0; i--)
        {
            items[i].Dispose();
        }
    }
}
