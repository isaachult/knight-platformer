# 0001: C# instead of GDScript

- Status: accepted by the owner, 2026-12-19
- Issue: #102

## Context

The project was planned with Godot 4.8 and GDScript. The owner knows C# and OOP/DDD well but isn't
familiar with GDScript. The architecture we want keeps game rules separate from the engine, built from
data-driven effects, triggers and modifiers.

## Decision

Write the game in **C#** using the Godot 4.8 **.NET build** on **.NET 10**. Split the code into:

- `Game.Domain`: plain C# with **no Godot reference**. It holds the game rules (stats and modifiers,
  damage, map generation, run effects, crafting, saves).
- The Godot project: scenes, nodes, presentation. It references `Game.Domain`.
- `Game.Domain.Tests`: unit tests run with `dotnet test`, no engine needed.

## Consequences

- The domain boundary is enforced by project references, not just by convention.
- Interfaces, generics, records and nullable reference types are available for the domain model.
- Tooling: `dotnet format`, Roslyn analyzers, mainstream IDEs. This replaces gdtoolkit and GUT.
- Content stays data: C# resource classes marked `[GlobalClass]` are edited in the Godot editor.
- Costs: fewer community examples in C#, a compile step, more limited hot reload, slightly larger
  exports. Web export limits for C# don't matter, because Windows is the target.

## Rejected

- **GDScript:** an unfamiliar language for the owner, and weaker typing for the domain model.
- **Rust or C++ through GDExtension:** more power than we need, and harder to work with.
- **Switching engines (Unity):** Godot is lighter for 2D pixel art, and the plan is built around it.
  *Since [0012](0012-3d-on-a-ground-plane.md) the game is 3D, so the pixel-art reason no longer applies;
  Godot's 3D is enough for a top-down game with a fixed camera, and the plan is still built around it.*
