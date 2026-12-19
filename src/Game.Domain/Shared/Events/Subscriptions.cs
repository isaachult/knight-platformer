using System.Diagnostics.CodeAnalysis;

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

    /// <summary>
    /// Disposes every held subscription (newest first) and empties the collection. Every item is
    /// attempted even if some throw; their exceptions are then rethrown as one
    /// <see cref="AggregateException"/>.
    /// </summary>
    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "One failing dispose must not leave the other subscriptions alive.")]
    [SuppressMessage(
        "Design",
        "CA1065:Do not raise exceptions in unexpected locations",
        Justification = "Only rethrows the held items' own dispose failures, after every item was attempted.")]
    public void Dispose()
    {
        var items = _items.ToArray();
        _items.Clear();
        List<Exception>? errors = null;
        for (var i = items.Length - 1; i >= 0; i--)
        {
            try
            {
                items[i].Dispose();
            }
            catch (Exception exception)
            {
                (errors ??= []).Add(exception);
            }
        }

        if (errors is not null)
        {
            throw new AggregateException("One or more subscriptions threw while being disposed.", errors);
        }
    }
}
