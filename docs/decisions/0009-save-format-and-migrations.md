# 0009: Save format and migrations

- Status: proposed (architecture lead, 2026-12-19); pending owner review in PR #104
- Issue: #14

## Context

Character saves hold level, skill tree, materials, items, upgrades, achievements and story flags
([design.md](../design.md#saves-draft)). Content will be added, renamed and removed for the whole
life of the game, and the save shape will change. Old saves must keep loading.

## Decision

- **Format:** one JSON file per character slot in `user://saves/`, written with `System.Text.Json`
  in the domain. The Godot side only implements `ISaveStore` (read and write text, atomically:
  write a temp file, keep one `.bak`, then rename).
- **Shape:** `{ "schemaVersion": N, "slot": {...}, "progression": {...}, "achievements": {...},
  "burrow": {...}, "story": {...} }`. Each context owns its section and maps its aggregate to and from
  a DTO (a snapshot); aggregates are never serialised directly.
- **IDs only:** saves reference content by `ContentId`. On load, unknown IDs are skipped and logged
  (removed content doesn't break a save).
- **Migrations** work on the raw `JsonObject`, one step per version: `ISaveMigration { int FromVersion;
  void Migrate(JsonObject doc); }`. Loading runs every step from the file's version to the current one,
  then maps to DTOs. Migrations never use current DTO types, because those change.
- **Fixtures:** every schema version gets fixture files in `tests/Game.Domain.Tests/Persistence/Fixtures/vN/`.
  Old fixtures are never edited. A test loads every fixture and checks the migrated result.
- Content ID renames are migrations too (an ID map applied to the document).
- Settings (keybindings, audio, display) are a separate file owned by presentation, also versioned.

## Consequences

- Changing a context's state is safe: change the DTO, add a migration, add a fixture.
- Migrations on raw JSON are a bit more verbose than typed code, but they never break when DTOs change.
- Mid-run state isn't saved yet; see the open questions in [architecture.md](../architecture.md#open-questions-open).

## Rejected

- **Godot `ConfigFile` or binary Resources for saves:** ties saves to the engine and makes migrations harder.
- **Serialising aggregates directly:** couples the save format to the domain model's internals.
- **Typed migrations over old DTO classes:** old classes pile up forever.
