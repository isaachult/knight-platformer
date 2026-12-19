using System.Diagnostics.CodeAnalysis;

namespace Game.Domain.Shared.Events;

/// <summary>
/// Marker for domain events: immutable, past-tense <c>sealed record</c>s that carry IDs and plain
/// values (never Godot types or aggregates). Each lives in its context's <c>Contracts</c> namespace.
/// </summary>
[SuppressMessage(
    "Design",
    "CA1040:Avoid empty interfaces",
    Justification = "Deliberate marker: constrains what the event bus accepts (decision 0006).")]
public interface IDomainEvent;
