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
  `ISeedSource`, `ISaveStore`, the use cases and the `IBonusSource` registrations. It holds them in an
  immutable `Services` record. If content loading fails, it shows an error scene.
- **Scene roots receive `Services` through `Bind(Services)`**: `RoomScene`, `MapScreen`, `HubScene`,
  `HudRoot`, menus. `GameRoot`'s `SceneRouter` calls it when it switches scenes; tests call it with fakes.
  Reading `GameRoot.Services` directly is only a fallback for a scene root started on its own in the editor.
- **Scene switching:** `SceneRouter` instantiates the `PackedScene`, calls `Bind(services)`, removes and
  frees the old scene, then `AddChild`s the new one and makes it the current scene. Never `ChangeSceneToFile`
  or `ChangeSceneToPacked` (they would add the scene before it is bound).
  *(Amended in #142: the old scene used to be freed after `AddChild`. Removing it first runs its `_ExitTree`
  before the new scene's `_EnterTree` and keeps a reloaded root's name; `CurrentScene` is null while the new
  scene enters. Several `GoTo` calls in one frame open only the last one.)*
- **Binding order:** binding cascades; each bound node binds its children in its own `_EnterTree`.
  - A scene root binds its children in its own `_EnterTree`, top-down, before the children's `_EnterTree` runs.
  - For children instanced at runtime, call `Bind(...)` before `AddChild`.
  - Children subscribe to events in `_EnterTree` and dispose in `_ExitTree` ([0006](0006-event-bus.md)),
    so re-adding or pooling a node works. Never subscribe in `_Ready`.
  - A component used before it is bound throws with a clear message.
- **Leaf components never touch `GameRoot`.** `HealthComponent`, `Hitbox`, AI behaviours and the like
  get their dependencies through `Bind(...)` or exported node references.
- Audio, music and scene switching are child nodes of `GameRoot`, not separate autoloads.
- A new autoload needs a decision record. A test parses the `[autoload]` section of `project.godot`
  and fails if it holds anything but `GameRoot`.
- No DI container. If the hand-written wiring gets long, split it into per-context
  `XxxModule.Register(builder)` static methods, still plain code.

## Consequences

- The whole object graph is in one file you can read top to bottom.
- `Bind(...)` is one more call per scene root and per instanced child; forgetting it fails fast.
- Scene tests build a small `Services` with fakes and bind it, without starting `GameRoot`.

## Rejected

- **Several autoloads (`EventBus`, `SaveManager`, `AudioManager`, `GameState`...):** the classic Godot
  god-autoload trap.
- **A DI container (Microsoft.Extensions.DependencyInjection):** works, but resolving from nodes turns
  into a service locator anyway, and adds startup cost and indirection.
- **Every node reading `GameRoot` (service locator everywhere):** hides dependencies and blocks
  isolated tests.
- **Binding and subscribing in `_Ready`:** `_Ready` runs bottom-up and only once per node, which breaks
  top-down binding and re-added nodes.
