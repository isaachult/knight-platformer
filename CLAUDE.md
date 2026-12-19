# knight-platformer

> **Claude:** if this session's working directory is this project (or anything under
> the workspace's `projects/` or `worktrees/`) rather than the workspace root, tell the
> user first: workspace settings and guardrail hooks are NOT loaded. Suggest restarting
> Claude from the workspace root.

A 2D side-scrolling platformer where you play as a knight, built with Godot 4 (GDScript).

## Commands
- Install: TBD (Godot 4 version to pin)
- Run: TBD
- Test: TBD
- Lint/format: TBD

## Structure
See [docs/architecture.md](docs/architecture.md#solution-layout-decided) for the layout: `src/Game.Domain`
(plain C#, no Godot), `tests/Game.Domain.Tests`, and the Godot project in `game/` (`content/` data,
`definitions/` Resource classes, `features/` scenes and nodes). Details come with #15.

## Conventions
Follow [docs/architecture.md](docs/architecture.md) and the decision records in `docs/decisions/`.
Key rules: content is data with stable IDs, no design numbers in code, rules in `Game.Domain`,
one autoload (`GameRoot`). A new content type needs a recipe in `docs/recipes/` and tests.
Full conventions come with #15.

## Done means
Tests pass and lint is clean. TBD: anything project-specific.
