# How to add a stat

A stat is content: one `.tres` file per stat in `game/content/stats/`, with an ID (`stat.<name>`), a
default value and a min and max (decision 0005). `StatId` is a global alias for
`ContentId<StatDefinition>` (set in `Directory.Build.props`).

| Piece | Where |
|---|---|
| Domain record, `TryCreate` validation | `src/Game.Domain/Shared/Stats/StatDefinition.cs` |
| Resource class | `game/definitions/stats/StatResource.cs` |
| Content type registration | `game/definitions/ContentTypes.cs` |
| The data | `game/content/stats/<name>.tres` |
| Constants for stats the code reads | `src/Game.Domain/Shared/Stats/CoreStats.cs` |
| Tests | `tests/Game.Domain.Tests/Shared/Stats/` |

## Add a stat only content uses (no code)
1. In the Godot editor, create a new `StatResource` in `game/content/stats/`. The file name is the ID's
   name part in lowercase snake_case: `move_speed.tres` holds `stat.move_speed`.
2. Set `Id`, `DefaultValue`, `Min` and `Max`. Godot leaves out zero values, so a missing line means 0.
3. Run `dotnet test` (`StatResourceFileTests` checks every file) and
   `godot --headless --path game -- --validate-content`.

## Add a stat the code reads
1. Do the steps above.
2. Add a constant to `CoreStats` (`public static readonly StatId MoveSpeed = StatId.Parse("stat.move_speed");`)
   and list it in `CoreStats.All`. `ContentLoader` requires each one: loading fails when its file is
   missing or invalid, and the shipped-file test checks that the file exists.
3. Read it through a `StatSheet`; never copy its number into code.

## Rules
- Every stat declares a min and a max; `default` must lie between them. Values are finite.
- IDs are unique and the type prefix is `stat`. A stat references no other content.
- Design numbers live only in the `.tres`; tests check that files are valid, not what the numbers are.

## Remove or rename a stat
Delete the file (and the `CoreStats` constant and list entry) and fix every reader the build reports.
Renaming changes the ID: rename the file, change `Id`, update `CoreStats`, and migrate any saved or
referenced uses.
