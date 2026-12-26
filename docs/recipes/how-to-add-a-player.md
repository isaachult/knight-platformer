# How to add a player

A player is a playable character's starting point: base stats that differ from the stats' defaults.
Every run uses `player.default` until there is a character choice; it is required content, so the game
refuses to start without a valid `game/content/players/default.tres`. Type `player`, folder `players/`,
class `PlayerResource`, e.g. ID `player.default`, file `game/content/players/default.tres`.

## Add one (content only)
1. Duplicate `game/content/players/default.tres` (or create a new `PlayerResource` in the editor).
2. Set `Id` to `player.<snake_name>`; name the file `<snake_name>.tres` (lowercase).
3. Under `BaseStats`, add a `StatValueResource` per stat to change: drag the stat's file from
   `game/content/stats/` onto `Stat` and set `Value`. Leave out stats that keep their default.
4. Add translation keys `<id>.name` and `<id>.desc` to `game/localization/en.csv` (startup and `--validate-content` report a missing one).
5. Nothing picks a player other than `player.default` yet; a character choice will list them.
6. Run `dotnet test` and `godot --headless --path game -- --validate-content`. Playtest.

## Fields
| Field | Meaning | Example |
|---|---|---|
| `Id` | `player.<name>`, matching the file name | `player.default` |
| `BaseStats` | Stat values that override the stats' defaults. Each stat at most once; values finite. | `stat.hit_invulnerability` = 0.5 (the player's longer hit window; the default is short, for enemies) |
| `LureTag` | The enemy tag the lure pulls (lowercase snake_case; required). The lure's numbers are the `stat.lure_*` stats. | `cat` |

## Rules
- A missing or non-snake_case `LureTag` is an error.
- A `BaseStats` entry with no stat, a duplicate stat or a non-finite value is an error.
- Every stat it sets must exist in `game/content/stats/`, and a rejected `player.default` stops the game:
  - a deleted or renamed stat file makes the player file fail to load (`LoadFailed`), and the message
    names the missing file;
  - a stat file that exists but isn't registered (outside `game/content/stats/`, or itself rejected)
    rejects the player with `DanglingReference` or `DependsOnInvalid`, naming the stat.
- A value outside the stat's min and max is allowed: computed values are clamped to the range.
- Design numbers live only in the `.tres`; tests check that files are valid, not what the numbers are.

## Remove one
Delete the file and its translation keys. `player.default` can't be removed (required content).

## Rename an ID
Nothing saves player IDs yet. Once saves do (a chosen character), add an ID-rename step to the next save
migration, with a fixture.

## Change the type itself (code)
- Domain record and its validation (`TryCreate`): `src/Game.Domain/Content/PlayerDefinition.cs`; the
  reusable `StatValue` is in `src/Game.Domain/Shared/Stats/`.
- Resource classes: `game/definitions/players/PlayerResource.cs` and the reusable
  `game/definitions/stats/StatValueResource.cs`. Mapping is in `TryCreate`, so the Resource only gathers fields.
- Registration and the required default: `game/definitions/ContentTypes.cs` (`All` and `Required`).
- Move or rename Resource classes in the Godot editor, or `git mv` the `.cs` and `.cs.uid` together.
  The class name equals the file name.
- Tests: `tests/Game.Domain.Tests/Content/PlayerDefinitionTests.cs` (mapping, references) and
  `PlayerResourceFileTests.cs` (shipped files).
- Not saved yet, so no DTO or migration.
