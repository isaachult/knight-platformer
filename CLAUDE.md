# knight-platformer

> **Claude:** if this session's working directory is this project (or anything under
> the workspace's `projects/` or `worktrees/`) rather than the workspace root, tell the
> user first: workspace settings and guardrail hooks are NOT loaded. Suggest restarting
> Claude from the workspace root.

A top-down, room-based action roguelite: a mouse knight fighting through a world ruled by cats.
Godot 4.8 (.NET build), C# on .NET 10. See `docs/design.md`.

## Versions (pinned)
- Godot **4.8 stable, .NET build** (`4.8.stable.mono.official`). `Game.csproj` uses `Godot.NET.Sdk/4.8.0`;
  keep the SDK version equal to the editor version.
- .NET SDK **10.0** (`global.json`: 10.0.100, `rollForward: latestFeature`). All projects target `net10.0`.

## Commands
- Install: .NET 10 SDK (`dotnet --list-sdks` shows 10.0.x) and the Godot 4.8 .NET editor
  (local install: `~/.local/opt/godot-4.8-mono`, `godot` on PATH). NuGet restore needs network access.
- Build: `dotnet build` (the whole solution, `Game.sln`; zero warnings, warnings are errors).
- Run: `godot --path .` (or open the folder in the Godot editor and press F5).
  Headless smoke run: `godot --headless --path . --quit-after 60`.
- Test: `dotnet test`
- Lint/format: TBD (#16)

## Structure
```
project.godot, Game.csproj   Godot project (must sit at the repo root): scenes/, scripts/
Game.sln                     Solution with all three projects
src/Game.Domain/             Game rules, plain C#, no Godot reference
tests/Game.Domain.Tests/     xUnit tests for Game.Domain (run without the engine)
Directory.Build.props        Shared settings: nullable on, warnings as errors
```
- `Game.csproj` excludes `src/**` and `tests/**` from compilation; those folders have a `.gdignore`
  so the editor doesn't import them.
- Keep `<TargetFramework>` in `Game.csproj` itself: the editor rewrites the file (leaving a `.old`
  copy) if it can't find it there.
- Commit the `*.uid` files Godot creates next to scripts and resources.
- Solution configurations follow Godot: `Debug`, `ExportDebug`, `ExportRelease` (no `Release`).
- Architecture: see `docs/architecture.md` (#14).

## Conventions
TBD: style, patterns, things to avoid.

## Done means
Tests pass and lint is clean. TBD: anything project-specific.
