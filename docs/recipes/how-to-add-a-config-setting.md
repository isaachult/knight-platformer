# How to add a config setting

Global tunables (design numbers that don't belong to one weapon, enemy or room) live in **one**
resource: `game/content/config/game_config.tres`. Per-content numbers go in that content instead.
There is no ID or folder of many files here: config is a single required item.
Presentation-only tunables the domain never reads (the camera) are Godot-side resources, not
`GameConfig`; see `game/content/camera/camera_settings.tres`.

| Piece | Where |
|---|---|
| Domain record (immutable, validated) | `src/Game.Domain/Shared/Config/GameConfig.cs` |
| Resource class with `TryToDefinition(...)` | `game/definitions/config/GameConfigResource.cs` |
| The data | `game/content/config/game_config.tres` |
| Tests | `tests/Game.Domain.Tests/Shared/Config/` |

## Change a value (content only)
1. Open `game/content/config/game_config.tres` in the Godot editor and edit the field in the inspector.
   No code changes: `GameConfig.ForTests` is just test data and needn't match the file.
2. Run `dotnet test` (`Shipped_config_file_is_complete_and_valid` checks the file) and play the game.
   Also run `godot --headless --path game -- --validate-content` (exit code 1 on errors).
3. Godot leaves out zero values, so a missing line means 0. A hand-edited integer that overflows
   `int` fails to load; edit through the inspector.

## Add one (code)
1. **Domain:** add a `required` `init` property to `GameConfig` with an XML comment saying what it
   does, its unit and its bounds. Add it to `GameConfig.ForTests`.
2. **Validation:** add a bounds check to `GameConfig.Validate()` (`RequireInRange` or a custom
   check) with a documented upper limit constant ("limit, not tuning"). It adds a `ConfigError`; it never throws. Build any message with invariant
   formatting.
3. **Resource:** add an `[Export]` property to `GameConfigResource` with a `PropertyHint.Range` that
   matches the bounds, and map it in `TryToDefinition`. Leave the property at its C# default (no
   initializer); Godot writes every non-zero value into the `.tres`. Don't use `or_greater` in the hint.
4. **Data:** build (`dotnet build`), open `game_config.tres` in the editor, set the new field, save.
5. **Tests:** add the field to `GameConfigResourceFileTests.Build` (the key set comes from reflection)
   and out-of-range cases to `GameConfigTests.InvalidConfigs`.
6. **Use it:** read it from the `GameConfig` in `Services` (wired by `GameRoot`, see
   [0007](../decisions/0007-composition-root.md)); never copy the number into code.

## Fields
| Field | Meaning | Shipped |
|---|---|---|
| `SkillSlotCount` | Skills/spells equipped in the loadout. 1 to 8. | 2 |
| `HealChargeCount` | Heal charges carried into a run before upgrades. 0 to 99. | 3 |
| `MaxEventsPerDrain` | Event-loop guard for the bus ([0006](../decisions/0006-event-bus.md)). 1 to 1,000,000. | 1000 |
| `MaxTriggerDepth` | Effect chain depth cap ([0005](../decisions/0005-modifiers-effects-triggers.md)). 1 to 64. | 8 |
| `ModifierPercentMin` / `ModifierPercentMax` | Allowed percent modifier values, as fractions (`GameConfig.ModifierPercentRange`). Min in [-1, 0], max 0 or more. | -1 / 10 |
| `MaxSaveBytes` | Largest save document written or parsed ([0009](../decisions/0009-save-format-and-migrations.md)). 1 KiB to 64 MiB. | 4194304 (4 MiB) |
| `FriendlyFire` | Whether hits between combatants of one team land. | false (no line: Godot leaves out `false`) |

## Remove one
Remove the property from `GameConfig`, `ForTests`, `Validate()`, `GameConfigResource` and the tests,
then open and save `game_config.tres` in the editor so Godot drops the field. The file test catches a
stale line (unknown key). Fix every reader the build reports.

## Rename one
Rename it in all the places above. Godot doesn't rename stored fields: open the `.tres`, set the
value under the new name and save (the old line is dropped; the file test catches a stale or
renamed line). Config isn't stored in saves, so no
migration is needed.

## Change the type itself (code)
- Move or rename `GameConfigResource` in the Godot editor, or `git mv` the `.cs` and `.cs.uid` together.
  The class name equals the file name.
- `ContentLoader` (`game/adapters/`) loads `res://content/config/game_config.tres`, calls `TryToDefinition(out config, out errors)`
  (which maps and validates; `config` is null when there are errors, and the game only gets a valid
  config) and passes it to `ContentRegistryBuilder.SetConfig`. The config is required content: a missing
  or invalid file leaves `ContentLoadResult.Content` null and `GameRoot` quits (an error scene comes
  with #135).
- Config isn't saved, so it needs no DTO or migration.
