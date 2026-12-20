# knight-platformer

> **Claude:** if this session's working directory is this project (or anything under
> the workspace's `projects/` or `worktrees/`) rather than the workspace root, tell the
> user first: workspace settings and guardrail hooks are NOT loaded. Suggest restarting
> Claude from the workspace root.

A top-down, room-based action roguelite: a mouse knight fighting through a world ruled by cats.
Godot 4.8 (.NET build), C# on .NET 10. See `docs/design.md`.

## Versions (pinned)
- Godot **4.8 stable, .NET build** (`4.8.stable.mono.official`). `game/Game.csproj` uses
  `Godot.NET.Sdk/4.8.0`; keep the SDK version equal to the editor version.
- .NET SDK **10.0** (`global.json`: 10.0.100, `rollForward: latestFeature`). All projects target `net10.0`.
- NuGet: `nuget.config` allows only nuget.org (source mapping `*`). Every project has a committed
  `packages.lock.json`; after changing a package, run `dotnet restore` and commit the lock files.

## Commands
Run `dotnet` from the repo root and Godot against `game/`.
- Install: .NET 10 SDK (`dotnet --list-sdks` shows 10.0.x) and the Godot 4.8 .NET editor with
  `godot` on PATH. NuGet restore needs network access.
- Restore (CI-style, fails if lock files are stale): `dotnet restore --locked-mode`
- Build: `dotnet build` (builds `Game.sln`; zero warnings, warnings are errors).
  Release build: `dotnet build -c ExportRelease`. There is **no `Release` configuration**: the
  configurations are Godot's `Debug`, `ExportDebug`, `ExportRelease`.
- Run: `godot --path game` (or open `game/` in the Godot editor and press F5).
  Headless smoke run: `godot --headless --path game --quit-after 60`.
  Build from Godot: `godot --headless --path game --build-solutions --quit`.
- Test: `dotnet test` (xunit.v3 on Microsoft.Testing.Platform, opted in via `global.json`).
- Lint/format: TBD (#16)

## Structure
```
Game.sln, global.json, nuget.config, Directory.Build.props   repo root: dotnet entry points
game/                     Godot project: project.godot, Game.csproj (assembly "Game"), scenes/, scripts/
src/Game.Domain/          Game rules, plain C#, no Godot reference
tests/Game.Domain.Tests/  xUnit tests for Game.Domain (run without the engine)
docs/                     design, architecture, decision records
```
- Layout decided in `docs/decisions/0003-solution-layout.md`. The full target layout (`game/content/` data,
  `game/definitions/` Resource classes, `game/features/` scenes and nodes) is in
  [docs/architecture.md](docs/architecture.md#solution-layout-decided); details come with #15.
- Godot builds `game/Game.csproj` directly (not the solution), and `Game.Domain` inherits its
  configuration. `Directory.Build.props` therefore gives `ExportRelease` optimisation and
  `ExportDebug` the `DEBUG` symbol in every project. `game/project.godot` sets
  `dotnet/project/solution_directory` to the repo root so the editor finds `Game.sln`.
- Keep `<TargetFramework>` in `game/Game.csproj` itself: the editor rewrites the file (leaving a
  `.csproj.old` copy) if it can't find it there.
- Commit the `*.uid` files Godot creates and save scenes with the editor, so they keep Godot's format.

## Conventions
Follow [docs/architecture.md](docs/architecture.md) and the decision records in `docs/decisions/`.
Key rules: content is data with stable IDs, no design numbers in code, rules in `Game.Domain`,
one autoload (`GameRoot`). A new content type needs a recipe in `docs/recipes/` and tests.
Full conventions come with #15. Until then:
- Nullable reference types are on everywhere and warnings are errors. Fields that Godot fills in
  (`[Export]` properties, node references assigned in `_Ready`) are declared `= null!;`. Don't
  weaken nullability elsewhere.
- `Game.Domain` must never reference Godot. Two guards enforce it: the `ForbidGodotReferences`
  build target (error `DOMAIN001`) and a test that walks referenced assemblies.
- Build warnings fail the build, including known-vulnerable packages (NU1901-NU1904). Only NU1900
  (vulnerability data couldn't be fetched, e.g. offline) stays a warning.
- Text files are LF (`.gitattributes`); binary assets are marked binary.
- Code uses neutral role names, never story-setting words: `Hub` not Burrow, `HealCharge` not cheese,
  `Lure` not laser pointer. The mapping is in architecture.md ("Setting words and code names").

## Done means
Tests pass and lint is clean. TBD: anything project-specific.
