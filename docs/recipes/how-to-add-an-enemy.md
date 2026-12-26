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
| `AttackRange` | How close it gets before it starts the attack; at most `Attack.Reach` (melee) or reach plus `LeapDistance` (pounce); any distance for ranged. Bodies collide, so a big enemy can't get closer than its radius plus the target's: keep the range above that. | 2 |
| `Behaviour` | `Melee`, `Ranged` (keeps its distance and shoots its `Projectile`) or `Pounce` (leaps during the attack's active phase). | `Melee` |
| `Projectile` | Ranged only: the projectile it shoots (`projectile.<name>`, see `how-to-add-a-projectile.md`). | `projectile.hairball` |
| `KeepDistance` | Ranged only: closer than this it backs away, still facing the target. More than 0, less than `AttackRange`. | |
| `LeapDistance` | Pounce only: how far the leap goes during the active phase (it moves at distance / active time). | |
| `Tags` | Content tags, lowercase snake_case, such as `cat`. Rules ask for a tag from their own data (the lure's tag is the player's `LureTag`), never from code. | |

## Behaviour
`EnemyBrain` (`src/Game.Domain/Combat/Enemies/`) is a small state machine shared by every behaviour:

| State | Does | Next |
|---|---|---|
| Idle | Stands still. | Approach, when the target is within `NoticeRange`. |
| Approach | Moves toward the target (with its movement stats), facing it. | Windup, within `AttackRange` (if it can pay the attack's stamina; else it waits). Idle if the target dies. |
| Windup | Stands still, facing locked; the telegraph (a red box the size of the hit) shows. | Active. |
| Active | The hitbox is out (at least one physics frame). | Recovery. |
| Recovery | Stands still: the opening to punish. | Approach (Idle if the target died). |
| Lured | Walks to the lure point and ignores targets (only after a committed attack has finished). | Distracted when the pull stops. |
| Distracted | Stands confused for the lure's distract time. | Idle (or Lured again). |

Once noticed, a target is chased until it dies. Per behaviour:
- **Ranged:** in Approach it backs away from a target nearer than `KeepDistance` (unless a wall stops it, then it
  attacks where it stands) and holds between that and `AttackRange`, where it attacks. When the attack goes active it
  shoots its `Projectile` along the facing locked at the wind-up (`EnemyBrain.ShotNumber`; `EnemyBody` runs a
  `SpawnEffect`). No melee hitbox: the attack's damage is unused, and its `Reach`/`Width` size the telegraph, so set
  them to the shot's lane (reach = attack range, a narrow width). "Blocked" (it can't back off) means its body moved
  much less than it tried to.
- **Pounce:** the active phase is a leap along the locked facing at `LeapDistance / ActiveSeconds` (`LeapSpeed`), with
  the hitbox out; the body moves at exactly that speed and stops when the leap ends (recovery stands still).

The player's `Lure` (domain) decides which enemies are pulled (`Lure.TryPull`: shining, the player's `LureTag`, within `stat.lure_chase_radius` of the point); `EnemyBody` passes the pull to `Step` every frame.
A new behaviour kind is a value in `EnemyBehaviourKind`, its rules in `EnemyBrain` (or a helper beside it) and tests.

## Rules
- Size, notice range and attack range must be greater than 0. The attack range is at most the reach (melee) or reach
  plus `LeapDistance` (pounce); a ranged enemy may attack from any distance. The attack follows the weapon attack rules;
  base stats follow the player rules (each stat once, finite values, the stat file must exist).
- `KeepDistance` is set only for ranged (more than 0, less than `AttackRange`) and `LeapDistance` only for pounce (more
  than 0); the other must stay 0.
- Tags are lowercase snake_case, each once.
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
