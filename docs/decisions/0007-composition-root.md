# 0007: One composition root, no DI framework

- Status: proposed (architecture lead, 2026-12-19); pending owner review in PR #104
- Issue: #14

## Context

Godot creates nodes from scenes, so nodes can't use constructor injection. The usual escape is many
autoloads (singletons), which turn into god objects that everything depends on. We want few
globals, dependencies that are visible, and nodes that are easy to test.

## Decision

- **One autoload: `GameRoot`** (`game/app/GameRoot.cs`). In `_EnterTree` it builds everything by hand,
  in one readable method: config, `ContentRegistry` (through `ContentLoader`), `EventBus`, `IClock`,
  `ISaveStore`, the use cases, and the `IModifierSource` registrations. It holds them in an immutable
  `Services` record.
- **Only scene-root nodes read `GameRoot.Services`**: `RoomScene`, `MapScreen`, `BurrowScene`, `HudRoot`,
  menus. They pass what their children need through explicit `Bind(...)` methods called before or
  right after the child enters the tree.
- **Leaf components never touch `GameRoot`.** `HealthComponent`, `Hitbox`, AI behaviours and the like
  get their dependencies through `Bind(...)` or exported node references. That keeps them reusable
  and testable in isolation.
- Audio, music and scene switching are child nodes of `GameRoot`, not separate autoloads.
- A new autoload needs a decision record.
- No DI container. If the hand-written wiring gets long, split it into per-context
  `XxxModule.Register(builder)` static methods, still plain code.

## Consequences

- The whole object graph is in one file you can read top to bottom.
- `Bind(...)` is one more call per scene root, and forgetting it is a runtime error; components fail
  fast with a clear message when unbound.
- Scene tests build a small `Services` with fakes and bind it, without starting `GameRoot`.

## Rejected

- **Several autoloads (`EventBus`, `SaveManager`, `AudioManager`, `GameState`...):** the classic Godot
  god-autoload trap.
- **A DI container (Microsoft.Extensions.DependencyInjection):** works, but resolving from nodes turns
  into a service locator anyway, and adds startup cost and indirection.
- **Every node reading `GameRoot` (service locator everywhere):** hides dependencies and blocks
  isolated tests.
