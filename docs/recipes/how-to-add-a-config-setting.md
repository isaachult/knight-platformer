# How to add a config setting

Global tunables (design numbers that don't belong to one weapon, enemy or room) live in **one**
resource: `game/content/config/game_config.tres`. Per-content numbers go in that content instead.
There is no ID or folder of many files here: config is a single required item.

| Piece | Where |
|---|---|
| Domain record (immutable, validated) | `src/Game.Domain/Shared/Config/GameConfig.cs` |
| Resource class with `ToDefinition()` | `game/definitions/config/GameConfigResource.cs` |
| The data | `game/content/config/game_config.tres` |
| Tests | `tests/Game.Domain.Tests/Shared/Config/` |

## Change a value (content only)
1. Open `game/content/config/game_config.tres` in the Godot editor and edit the field in the inspector.
2. If the new value is also the right value for tests, update `GameConfig.Defaults` to match;
   `GameConfigResourceFileTests` fails until the file and `Defaults` agree.
3. Run `dotnet test` and play the game. (Once #19 lands, also run
   `godot --headless --path game -- --validate-content`.)

## Add one (code)
1. **Domain:** add a `required` `init` property to `GameConfig` with an XML comment saying what it
   does, its unit and its bounds. Add the value to `GameConfig.Defaults`.
2. **Validation:** add a bounds check to `GameConfig.Validate()` (`RequireAtLeast`/`RequireInRange`
   or a custom check). It adds a `ConfigError`; it never throws. Build any message with invariant
   formatting.
3. **Resource:** add an `[Export]` property to `GameConfigResource` with a `PropertyHint.Range` that
   matches the bounds, and map it in `ToDefinition()`. Leave the property at its C# default (no
   initializer), so Godot always writes the value into the `.tres`.
4. **Data:** build (`dotnet build`), open `game_config.tres` in the editor, set the new field, save.
5. **Tests:** add the field to `GameConfigResourceFileTests`' expected values and an out-of-range case
   to `GameConfigTests.InvalidConfigs`.
6. **Use it:** read it from the `GameConfig` in `Services` (wired by `GameRoot`, see
   [0007](../decisions/0007-composition-root.md)); never copy the number into code.

## Fields
| Field | Meaning | Default |
|---|---|---|
| `SkillSlotCount` | Skills/spells equipped in the loadout. 1 to 8. | 2 |
| `CheeseSlotCount` | Cheese wedges carried into a run before upgrades. 0 or more. | 3 |
| `MaxEventsPerDrain` | Event-loop guard for the bus ([0006](../decisions/0006-event-bus.md)). 1 or more. | 1000 |
| `MaxTriggerDepth` | Effect chain depth cap ([0005](../decisions/0005-modifiers-effects-triggers.md)). 1 or more. | 8 |
| `ModifierPercentMin` / `ModifierPercentMax` | Allowed percent modifier values, as fractions (`GameConfig.ModifierPercentRange`). Min in [-1, 0], max 0 or more. | -1 / 10 |
| `MaxSaveBytes` | Largest save document written or parsed ([0009](../decisions/0009-save-format-and-migrations.md)). 1024 or more. | 4194304 (4 MiB) |

## Remove one
Remove the property from `GameConfig`, `Defaults`, `Validate()`, `GameConfigResource` and the tests,
then open and save `game_config.tres` in the editor so Godot drops the field. Fix every reader the
build reports.

## Rename one
Rename it in all the places above. Godot doesn't rename stored fields: open the `.tres`, set the
value under the new name and save (the old line is dropped). Config isn't stored in saves, so no
migration is needed.

## Change the type itself (code)
- Move or rename `GameConfigResource` in the Godot editor, or `git mv` the `.cs` and `.cs.uid` together.
  The class name equals the file name.
- The content loader (#19) loads `res://content/config/game_config.tres`, calls `ToDefinition()` and
  `Validate()`; the config is required content, so a missing or invalid file stops a debug build and
  shows the error scene in release.
- Config isn't saved, so it needs no DTO or migration.
