# 0004: The domain / Godot boundary and content mapping

- Status: proposed (architecture lead, 2026-12-19); pending owner review in PR #104
- Issue: #14
- Amended by: [0011](0011-performance-guidelines.md) (mass projectiles don't use physics areas),
  [0012](0012-3d-on-a-ground-plane.md) (3D: `Area3D` instead of `Area2D`)

## Context

`Game.Domain` can't reference Godot ([0001](0001-csharp-instead-of-gdscript.md)), but content is
authored in the Godot editor as Resources so designers get inspectors, sub-resources and drag-and-drop
scenes and textures. We also need rules for what runs in the engine and what runs in the domain,
and for time, randomness and math types.

## Decision

**Content crosses the boundary once, at load time, through mapping.**

- Each content type has a domain record (`WeaponDefinition`) in `Game.Domain/Content` and a Godot
  Resource class (`WeaponResource : Resource`, `[GlobalClass]`) in `game/definitions/weapons/`.
- The mapping is a `ToDefinition()` method on the Resource class. A separate `IContentMapper` class is
  optional, for types where mapping is large. Mapping also registers presentation assets (scene,
  sprite, sounds) under the same ID in a Godot-side `PresentationCatalog`.
- Domain records hold only plain data and other content IDs, never Godot types.
- Every ID read from content, saves or settings goes through `ContentId<T>.TryParse` (or
  `ContentKey.TryParse` for mixed-type references). Failure makes the content item invalid (or the save
  entry an orphan, see [0009](0009-save-format-and-migrations.md)); it never throws.
  `default(ContentId<T>)` is invalid and rejected by the registry and by DTO mapping.
- Each Resource has an explicit `[Export] string Id` (for example `weapon.needle_sword`). The ID is
  not derived from the file name, so renaming a file never breaks a save.

**Loading** (`ContentLoader`, Godot side):

- Loads only from `res://content/`. It lists each folder with `ResourceLoader.ListDirectory` (which
  handles the `.remap` names in exported builds), skips entries ending in `/`, and sorts file names
  ordinally so load order never depends on the file system.
- Each `ToDefinition()` call is wrapped: an exception or a null `[Export]` reference marks that item
  invalid instead of crashing the load.

**Validation** (domain `ContentRegistry`, after loading):

- IDs match `^<type>\.[a-z0-9_]+$`, and the prefix matches the folder (`weapons/` → `weapon.`).
- File names are lowercase snake_case. A file name that differs from the ID's last segment is a
  **warning**; a difference only in letter case is an **error** (exported `.pck` files are case-sensitive).
- Duplicate IDs: both items are rejected.
- Dangling references, unknown stats and out-of-range values (see [0005](0005-modifiers-effects-triggers.md))
  invalidate the item. Skipping is **transitive**: validation repeats until stable, dropping items
  that reference dropped items.
- Missing translation keys: `ContentLoader` passes the known keys (from `TranslationServer`) into
  validation. *(Draft: a warning for now, an error once text work starts.)*
- **Debug builds** refuse to start on any error. **Release builds** log and skip invalid items, except
  **required content** (the config, the starting weapon, a map with a boss): if any is missing,
  `GameRoot` shows an error scene, never a black screen.
- Mods are not supported; supporting them needs a decision record.

**What stays in Godot:** movement, physics, collision and hit detection (`Area3D` hitboxes and hurtboxes since [0012](0012-3d-on-a-ground-plane.md);
mass projectiles use their own spatial grid on the Godot side instead, see [0011](0011-performance-guidelines.md)),
animation, input, camera, AI steering and perception (including enemies chasing the lure),
spawning, audio, UI. **What is domain:** stats and modifiers, damage resolution, health, stamina,
status effects, cooldowns, effects and triggers, map generation, rewards, run effects, crafting,
upgrades, XP, achievements, story flags, saves. Real-time code asks the domain for decisions and
numbers; it doesn't hold rules. One physics frame is described in
[architecture.md](../architecture.md#one-physics-frame-decided).

**Time:** the domain never reads a clock. Time-based domain objects expose `Tick(float deltaSeconds)`,
driven once per physics frame. Wall-clock timestamps come through `IClock` as UTC `DateTimeOffset`.

**Randomness:** the domain owns seeded RNG streams ([0008](0008-seeded-rng-streams.md)). Gameplay
code never uses Godot's RNG or `System.Random`. Visual-only randomness goes through one
`CosmeticRandom` wrapper.

**Math:** the domain uses `System.Numerics.Vector2` when it needs vectors (knockback direction,
effect positions), on the ground plane ([0012](0012-3d-on-a-ground-plane.md)). Conversion extension methods (`ToGodot()`, `ToNumerics()`) live in `game/adapters/`.
Map generation uses integer grid coordinates.

## Consequences

- Domain tests build definitions directly in C# (test builders), with no `.tres` files.
- Every content type needs a record and a Resource class with `ToDefinition()`. The recipe makes
  this routine, and the mapping is the only place where editor field names meet domain names.
- Content validation needs the engine: for POC 1 to 3 it runs as
  `godot --headless --path game -- --validate-content`, which exits non-zero on errors.
- Physics stays in the engine, so combat feel is tuned in Godot without fighting a simulation in the domain.

## Rejected

- **Resource classes implementing domain interfaces** (domain reads Resources directly): mutable,
  engine-owned objects would leak into the domain, and tests would need the engine.
- **Content as JSON read by the domain:** no editor support for scenes, textures and nested effects.
- **Godot source generators producing domain records from Resources:** clever, but hard to debug and
  harder to change than a hand-written mapping.
- **IDs derived from file names:** renaming a file would silently break saves.
- **Simulating movement and collision in the domain:** duplicates the physics engine and hurts feel.
- **Godot `Vector2` in the domain:** would need a Godot reference.
