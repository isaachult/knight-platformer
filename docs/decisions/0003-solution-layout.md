# 0003: Solution and folder layout

- Status: proposed (architecture lead, 2026-12-19); pending owner review in PR #104
- Issue: #14

## Context

[0001](0001-csharp-instead-of-gdscript.md) splits the code into `Game.Domain`, the Godot project and
`Game.Domain.Tests`. Godot scans every folder under `project.godot` and needs its `.csproj` next to
it. Content (data files) and code should be easy to tell apart, and features should be found in
one place. Moving folders later breaks scene and resource paths, so this is costly to change.

## Decision

- The repo root holds the solution, shared build settings and docs.
- The **Godot project lives in `game/`** (`game/project.godot`, `game/Game.csproj`, assembly `Game`; not `Game.Godot`, which would hide the `Godot` namespace).
  Godot never sees `src/`, `tests/` or `docs/`. Throughout the docs, `res://` means `game/`.
- `game/project.godot` sets `dotnet/project/assembly_name="Game"` and
  `dotnet/project/solution_directory="res://.."` (the latter only for the editor's solution and IDE
  integration). On Play or export, Godot builds `game/Game.csproj`, which builds `Game.Domain`
  through its project reference.
- The solution is `Game.sln` at the repo root, the only solution file. .NET 10 defaults to `.slnx`, so
  if it is ever recreated, use `dotnet new sln --format sln`.
- `game/.godot/` (editor cache) is ignored by the root `.gitignore` (`.godot/`).
- `src/Game.Domain/` is plain C#; folders follow the bounded contexts ([0002](0002-bounded-contexts.md)).
- `tests/Game.Domain.Tests/` mirrors the domain folders.
- Inside `game/`:
  - `content/<folder>/` holds **only data** (`.tres`), one folder per content type.
  - `definitions/<folder>/` holds the `[GlobalClass]` Resource classes and their mappers, in the same
    folder names as `content/`.
  - Folders are added with the feature that introduces the content type, not up front.
  - All file and folder names are lowercase snake_case (exported `.pck` files are case-sensitive),
    except C# files, where the class name equals the file name.
  - `features/<area>/` holds scenes, node scripts and area-specific assets (combat, player,
    enemies, rooms, map_screen, burrow, hud, menus...).
  - `app/` holds the composition root; `adapters/` holds boundary code (content loader, save store,
    vector conversions).
- Build settings (nullable, analyzers, warnings as errors) live in one `Directory.Build.props`.

The full tree is in [architecture.md](../architecture.md#solution-layout-decided).

## Consequences

- Godot import is faster and never trips over test or doc files.
- Adding content never touches code folders; adding a content type touches `definitions/` and
  the domain, by a fixed recipe.
- Commands run from `game/` for Godot and from the root for `dotnet`.

## Rejected

- **Godot project at the repo root:** Godot would import `src/` and `tests/` (or need `.gdignore`
  files everywhere), and data and code would mix.
- **Layer folders (`scripts/`, `scenes/`, `resources/`):** a feature ends up spread over three trees.
- **Resource classes inside each feature folder:** content types are shared by several features
  (the map screen and rooms both use rooms); one `definitions/` folder makes the list of types obvious.
