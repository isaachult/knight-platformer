namespace Game.Domain.Shared.Events;

/// <summary>
/// Marker for domain events: immutable, past-tense <c>sealed record</c>s that carry IDs and plain
/// values (never Godot types or aggregates). Each lives in its context's <c>Contracts</c> namespace.
/// </summary>
public interface IDomainEvent;
