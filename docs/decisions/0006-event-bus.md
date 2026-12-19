# 0006: Domain events and the event bus

- Status: proposed (architecture lead, 2026-12-19); pending owner review in PR #104
- Issue: #14

## Context

Achievements, story flags, the HUD and audio all react to things happening elsewhere (an enemy
killed, a room cleared, a boss beaten). Direct calls would tie every context to them. Godot
signals are engine types and belong to nodes, so the domain can't use them. In Godot, nodes are
freed often, so subscriptions that outlive their node cause errors and leaks.

## Decision

- Domain events are immutable `sealed record`s implementing `IDomainEvent`, named in the past tense
  (`EnemyKilled`, `RoomCleared`, `RunEnded`, `AchievementUnlocked`). They carry IDs and plain
  values, never Godot types or aggregates. Each lives in its context's `Contracts` namespace.
- **Aggregates record events; they don't publish.** An aggregate adds events to an internal list.
  The use case (application service) that changed it calls `DequeueEvents()` and publishes them after
  the change is complete. Aggregates stay free of bus dependencies and tests can assert on events.
- **One in-process bus, defined in the shared kernel** (`IEventBus`, implementation `EventBus`, plain C#):
  - `IDisposable Subscribe<T>(Action<T> handler) where T : IDomainEvent`
  - `void Publish(IDomainEvent e)`
  - Synchronous, main thread only. Events published while another is being handled are queued and
    delivered after it (FIFO), so handlers never see half-finished cascades.
  - A handler that throws is logged and doesn't stop other handlers (in debug builds it rethrows
    after delivery, so bugs are loud).
- **Presentation uses the same bus.** Nodes subscribe in `_EnterTree` (or `_Ready`), keep the
  returned `IDisposable`s in a `Subscriptions` helper and dispose them in `_ExitTree`. A GdUnit4 test
  checks that freeing common scenes leaves no subscribers.
- **Godot signals stay local**: inside a scene, from a child component to its owner (a `Hurtbox` telling
  its `CombatantNode` it was hit). Anything that crosses features or contexts goes through domain events.
- Events are for **reactions**. Changes that must land together and be saved go through an explicit
  use case ([0002](0002-bounded-contexts.md)), which may then publish events.

## Consequences

- Achievements and story beats subscribe to events, so most new ones are content (a condition over events).
- Event ordering is predictable (queue), but handlers must not depend on the order of other
  subscribers to the same event.
- There is one rule to remember for nodes: dispose subscriptions in `_ExitTree`.
- High-frequency events (every hit) are fine at this scale; if profiling says otherwise, the HUD can
  read state instead.

## Rejected

- **Aggregates publishing directly to a static bus:** hidden dependency, hard to test.
- **A separate Godot-side signal bus autoload:** two event systems, and the domain couldn't use it.
- **C# `event` fields on aggregates:** subscribers would need references to aggregates and would
  leak when nodes are freed.
- **A mediator/messaging library (MediatR and similar):** more machinery than one in-process bus needs.
