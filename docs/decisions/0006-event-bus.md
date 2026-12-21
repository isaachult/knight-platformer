# 0006: Domain events and the event bus

- Status: proposed (architecture lead, 2026-12-19); pending owner review in PR #104
- Issue: #14

## Context

Achievements, story flags, the HUD and audio all react to things happening elsewhere (an enemy
killed, a room cleared, a boss beaten). Direct calls would tie every context to them. Godot
signals are engine types and belong to nodes, so the domain can't use them. In Godot, nodes are
freed often, so subscriptions that outlive their node cause errors and leaks.

## Decision

### Events

- Immutable `sealed record`s implementing `IDomainEvent`, named in the past tense (`EnemyKilled`,
  `RoomCleared`, `RunEnded`). They carry IDs and plain values, never Godot types or aggregates. Each
  lives in its context's `Contracts` namespace.
- **Aggregates record events; they don't publish.** The use case that changed an aggregate calls
  `DequeueEvents()` and publishes after the change is complete. In combat, the room's `Encounter`
  drains all combatants once per physics frame ([architecture.md](../architecture.md#one-physics-frame-decided)).
- `DequeueEvents()` empties the list, so nothing is published twice.
- Use cases that change `RunState.Player` outside an encounter `Tick` (`StartRun`, `ClearRoom`,
  `TakeReward`, gaining a run effect, the rest-room heal) drain the player's events and publish them themselves.
- Before a room calls `EndRun` or `ClearRoom`, or is freed, it drains the encounter's events once more;
  the use case publishes those before its own events.
- Events are for **reactions**. The core flow (death ends the run, the last enemy clears the room) and
  changes that must be saved together go through explicit use cases ([0002](0002-bounded-contexts.md)).

### The bus

One in-process bus in the shared kernel: `IEventBus`, implemented by `EventBus` (plain C#).

- `IDisposable Subscribe<T>(Action<T> handler) where T : IDomainEvent`; `void Publish<T>(T e) where T : IDomainEvent` (delivery still goes by the runtime type, so publishing through an `IDomainEvent` variable reaches the same subscribers).
- Delivery is by **exact event type** (no base-type subscriptions).
- Synchronous and main-thread only; debug builds assert the thread.
- Events published while another is being delivered are queued and delivered after it (FIFO).
- Each event is delivered to a **snapshot** of subscribers: a handler disposed during delivery is skipped;
  a handler added during delivery only gets later events.
- The dispatching flag is reset in `finally`, so one exception never leaves the bus stuck.
- A handler that throws is logged and doesn't stop other handlers. Debug builds collect the
  exceptions and rethrow them as an `AggregateException` after the queue drains.
- A cap on events per drain (`GameConfig.MaxEventsPerDrain`) catches event loops. Debug builds throw.
  Release builds log once, discard the rest of that drain's queue and continue; a pending save still runs.
- "Debug build" means `OS.IsDebugBuild()`, passed into the domain as a flag in `Services` and config.
  The domain never asks the engine.

### Presentation

- Nodes use the same bus. They subscribe in `_EnterTree` and dispose in `_ExitTree`, through a
  `Subscriptions` helper. Never subscribe in `_Ready` (it runs once, so re-added or pooled nodes would
  lose their subscriptions). Binding order is in [0007](0007-composition-root.md).
- Leak check: debug builds log the bus's subscriber count at every scene change.
- **Godot signals stay local**: inside a scene, from a child component to its owner. Anything that
  crosses features or contexts goes through domain events.

## Consequences

- Achievements and story beats subscribe to events, so most new ones are content.
- Delivery order is predictable, but handlers must not depend on the order of other subscribers to
  the same event.
- One rule to remember for nodes: subscribe in `_EnterTree`, dispose in `_ExitTree`.
- Per-hit events are fine at this scale; confirm with profiling in POC 1.

## Rejected

- **Aggregates publishing directly to a static bus:** hidden dependency, hard to test.
- **A separate Godot-side signal bus autoload:** two event systems, and the domain couldn't use it.
- **C# `event` fields on aggregates:** subscribers would need references to aggregates and would
  leak when nodes are freed.
- **Polymorphic delivery (subscribe to a base type):** surprising fan-out and slower dispatch for little gain.
- **A mediator/messaging library (MediatR and similar):** more machinery than one in-process bus needs.
