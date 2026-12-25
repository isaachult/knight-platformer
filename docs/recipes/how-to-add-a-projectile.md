# How to add a projectile

A projectile flies straight on the ground plane and runs its on-hit effects on what it hits. Something spawns it
with a `SpawnEffectResource` whose `What` is the projectile's ID (a ranged enemy's shot, a skill); the scene's
`ProjectileSpawner` (`game/features/projectiles/`) builds the node.

## Add one (content only)
1. Create `game/content/projectiles/<name>.tres` as a `ProjectileResource` (in the editor: New Resource > ProjectileResource).
2. Fill in the fields below and add at least one effect to `OnHit` (see `how-to-add-an-effect.md`).
3. Run `godot --headless --path game -- --validate-content`.

Projectiles aren't shown to the player as items, so they need no translation keys.

## Fields
| Field | Meaning | Example |
|---|---|---|
| `Id` | `projectile.<name>`, matching the file name | `projectile.hairball` |
| `Speed` | Flight speed (m/s); at most its diameter per physics frame (120 × radius), since overlaps aren't swept. | 9 |
| `LifetimeSeconds` | How long it flies; its range is speed × lifetime (exact, whatever the frame rate). | 1.2 |
| `Radius` | Collision radius (m). Keep it below the spawner's `FlightHeight` (0.5 m), or it touches the floor. | 0.2 |
| `MaxHits` | Targets it hits before it is gone; more than 1 pierces. Each target is hit at most once in its life. | 1 |
| `StopsAtWalls` | Whether static geometry (walls, pillars) stops it. Characters never stop it; it hits them through their hurtboxes. | on |
| `OnHit` | The effects, in order, run on each target it hits. | `DealDamageEffectResource` 10 damage |

## Rules
- Speed, lifetime and radius are greater than 0; `MaxHits` is 1 or more; at least one on-hit effect, each valid. Its
  effects' references (modifier stats, spawned content) must exist and percents fit `ModifierPercentRange`.
- A wall touched in the same frame as a target still lets that target be hit first.
- Beware of spawn loops: an on-hit `SpawnEffect` that spawns the same projectile again isn't checked yet.
- It hits whom the shooter's team may hit (`Encounter.CheckHit`: not the shooter, not its team unless friendly fire, not
  the dead). A target that is invulnerable or dodging isn't hit yet; it is tried again each frame while they overlap,
  so a dodge lets it through only if it is gone (or has flown past) when the invulnerability ends.
- The effects' context: source = the shooter, source content = the projectile's ID, point = where it is,
  direction = its flight direction (so knockback pushes along the flight).

## Remove one
Delete the file, and every `SpawnEffectResource` that names it (loading reports those as dangling references).

## Change the type itself (code)
- Domain: `ProjectileDefinition` (`src/Game.Domain/Content/`) and `ProjectileFlight` (`src/Game.Domain/Combat/Projectiles/`).
- Editor: `ProjectileResource` (`game/definitions/projectiles/`).
- Scene: `Projectile` and `ProjectileSpawner` (`game/features/projectiles/`); one node per projectile for now
  (pooling is #123, the mass system #124).
- Tests: `tests/Game.Domain.Tests/Combat/Projectiles/`.
