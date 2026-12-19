# 0004: The domain / Godot boundary and content mapping

- Status: proposed (architecture lead, 2026-12-19); pending owner review in PR #104
- Issue: #14

## Context

`Game.Domain` can't reference Godot ([0001](0001-csharp-instead-of-gdscript.md)), but content is
authored in the Godot editor as Resources so designers get inspectors, sub-resources and drag-and-drop
scenes and textures. We also need rules for what runs in the engine and what runs in the domain,
and for time, randomness and math types.

## Decision

**Content crosses the boundary once, at load time, through mappers.**

- Each content type has a domain record (`WeaponDefinition`) in `Game.Domain/Content` and a Godot
  Resource class (`WeaponResource : Resource`, `[GlobalClass]`) in `game/definitions/weapons/`.
- A mapper (`WeaponMapper : IContentMapper<WeaponResource>`) turns the Resource into the domain
  record, plus any presentation assets (scene, sprite, sounds) registered under the same ID in a
  Godot-side `PresentationCatalog`.
- `ContentLoader` (Godot side) lists `res://content/<type>/` with `ResourceLoader.ListDirectory`
  (which handles the `.remap` names in exported builds), loads each file, maps it and adds it to the
  domain `ContentRegistry`. After loading, the registry validates cross references (unknown IDs,
  duplicates, missing stats) and the game refuses to start on errors in debug builds.
- Each Resource has an explicit `[Export] string Id` (for example `weapon.needle_sword`). The ID is
  not derived from the file name, so renaming a file never breaks a save. The loader warns when the
  file name and the ID's last segment differ.
- Domain records hold only plain data and other `ContentId`s, never Godot types.

**What stays in Godot:** movement, physics, collision and hit detection (Area2D hitboxes and hurtboxes),
animation, input, camera, AI steering and perception (including cats chasing the laser dot),
spawning, audio, UI. **What is domain:** stats and modifiers, damage resolution, health, stamina,
status effects, cooldowns, effects and triggers, map generation, rewards, run effects, crafting,
upgrades, XP, achievements, story flags, saves. Real-time code asks the domain for decisions and
numbers; it doesn't hold rules.

**Time:** the domain never reads a clock. Time-based domain objects expose `Tick(float deltaSeconds)`,
called by their owning node from `_PhysicsProcess`. Wall-clock timestamps (save time, unlock time)
come through an `IClock` port.

**Randomness:** the domain owns seeded RNG streams ([0008](0008-seeded-rng-streams.md)). Gameplay
code never calls `GD.Randf` or `System.Random`. Purely cosmetic randomness (particles, sound pitch)
may use Godot's RNG.

**Math:** the domain uses `System.Numerics.Vector2` when it needs vectors (knockback direction,
effect positions). Conversion extension methods (`ToGodot()`, `ToNumerics()`) live in `game/adapters/`.
Map generation uses integer grid coordinates, not vectors.

## Consequences

- Domain tests build definitions directly in C# (test builders), with no `.tres` files.
- Every content type needs a record, a Resource class and a mapper: three small files. The recipe
  makes this routine, and the mapper is the only place where editor field names meet domain names.
- Content validation runs in the Godot project (a GdUnit4 test that loads all content), because the
  domain test project can't read `.tres` files.
- Physics stays in the engine, so combat feel is tuned in Godot without fighting a simulation in the domain.

## Rejected

- **Resource classes implementing domain interfaces** (domain reads Resources directly): mutable,
  engine-owned objects would leak into the domain, and tests would need the engine.
- **Content as JSON read by the domain:** no editor support for scenes, textures and nested effects.
- **Godot source generators producing domain records from Resources:** clever, but hard to debug and
  harder to change than a hand-written mapper.
- **Simulating movement and collision in the domain:** duplicates the physics engine and hurts feel.
- **Godot `Vector2` in the domain:** would need a Godot reference.
