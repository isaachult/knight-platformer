# How to add an enemy

An enemy kind is base stats, a body size, one attack and a few behaviour numbers. Type `enemy`, folder
`enemies/`, class `EnemyResource`, e.g. ID `enemy.mad_catter`, file `game/content/enemies/mad_catter.tres`.
Every kind uses the same body scene (`game/features/enemies/enemy.tscn`), scaled by its size.

## Add one (content only)
1. Duplicate `game/content/enemies/mad_catter.tres` (or create a new `EnemyResource` in the editor).
2. Set `Id` to `enemy.<snake_name>`; name the file `<snake_name>.tres` (lowercase).
3. Set the fields below. Under `BaseStats`, add a `StatValueResource` per stat that differs from the stat's
   default (drag the stat file from `game/content/stats/` onto `Stat`).
4. Add translation keys `<id>.name` and `<id>.desc` to `game/localization/en.csv` (startup and `--validate-content` report a missing one).
5. To try it, add an `EnemySpawnResource` (enemy ID and ground position) to `Enemies` in
   `game/content/sandbox/sandbox_settings.tres`. In the sandbox, F6 (`dev_respawn`) spawns them again.
6. Run `dotnet test` and `godot --headless --path game -- --validate-content`. Playtest.

## Fields
| Field | Meaning | Example (`enemy.mad_catter`) |
|---|---|---|
| `Id` | `enemy.<name>`, matching the file name | `enemy.mad_catter` |
| `BaseStats` | Stat values over the stats' defaults: health, movement, invulnerability after a hit... | `max_health` 60, `move_speed` 3 |
| `Size` | Body size as a multiple of the player-sized body; scales the model, collision and hurtbox. | 2 |
| `Attack` | An `AttackResource`, the same as a weapon's (see `how-to-add-a-weapon.md`). Reach is from the body's centre, so a big enemy needs more. The wind-up is the telegraph: make it readable. | 20 damage, 0.6 s wind-up, 2.4 m reach |
| `NoticeRange` | How close the target must come before the enemy notices it (metres, centre to centre). | 9 |
| `AttackRange` | How close it gets before it starts the attack; at most `Attack.Reach`. Bodies collide, so a big enemy can't get closer than its radius plus the target's: keep the range above that. | 2 |

## Behaviour
`EnemyBrain` (`src/Game.Domain/Combat/Enemies/`) is a small state machine, the same for every melee enemy:

| State | Does | Next |
|---|---|---|
| Idle | Stands still. | Approach, when the target is within `NoticeRange`. |
| Approach | Moves toward the target (with its movement stats), facing it. | Windup, within `AttackRange` (if it can pay the attack's stamina; else it waits). Idle if the target dies. |
| Windup | Stands still, facing locked; the telegraph (a red box the size of the hit) shows. | Active. |
| Active | The hitbox is out (at least one physics frame). | Recovery. |
| Recovery | Stands still: the opening to punish. | Approach (Idle if the target died). |

Once noticed, a target is chased until it dies. A new behaviour (ranged, charging) gets its own brain class
next to `EnemyBrain` with its own tests, and a field that says which one an enemy uses.

## Rules
- Size, notice range and attack range must be greater than 0, and the attack range at most the reach; the attack follows the weapon attack rules;
  base stats follow the player rules (each stat once, finite values, the stat file must exist).
- Design numbers live only in the `.tres`.
- Dead enemies lie down and stop blocking bodies. Drops come in POC 3.

## Remove one
Delete the file and its translation keys, and remove its spawns from `sandbox_settings.tres`.

## Rename an ID
Nothing saves enemy IDs yet. Once saves do (bestiary, stats), add an ID-rename step to the next save
migration, with a fixture.

## Change the type itself (code)
- Domain: `src/Game.Domain/Content/EnemyDefinition.cs` (validation in `TryCreate`; base stats via
  `BaseStatList`), `CombatantFactory.CreateEnemy`, and the behaviour in `Combat/Enemies/EnemyBrain.cs`.
- Resources: `game/definitions/enemies/EnemyResource.cs` (the attack is a `weapons/AttackResource`);
  spawns: `game/definitions/sandbox/EnemySpawnResource.cs`.
- Registration: `game/definitions/ContentTypes.cs` (`All`).
- Scene: `game/features/enemies/EnemyBody.cs` and `enemy.tscn`; the attack's hitbox, swing and telegraph are
  an `AttackArea` (`features/combat/`), shared with the player's weapon.
- Tests: `tests/Game.Domain.Tests/Content/EnemyDefinitionTests.cs`, `Combat/Enemies/EnemyBrainTests.cs`,
  `Combat/CombatantFactoryTests.cs`, and the zero-allocation test in `Performance/AllocationTests.cs`.
