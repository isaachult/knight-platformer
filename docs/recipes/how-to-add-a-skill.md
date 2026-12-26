# How to add a skill

A skill is a list of effects used at once, then a cooldown. What it does is all in its effects: a projectile skill is
a `SpawnEffectResource` naming a projectile, a buff is an `AddModifiersEffectResource`, and so on (see
`how-to-add-an-effect.md`). The player has `GameConfig.SkillSlotCount` slots (two); `skill_1` and `skill_2` (Q/E, LB/RB)
use the first two. For now the sandbox equips them (`Skills` in `game/content/sandbox/sandbox_settings.tres`); the
loadout screen comes later.

## Add one (content only)
1. Create `game/content/skills/<name>.tres` as a `SkillResource` (in the editor: New Resource > SkillResource).
2. Fill in the fields below and add at least one effect to `Effects`.
3. Add `skill.<name>.name` and `skill.<name>.desc` to `game/localization/en.csv` (skills are shown to the player).
4. To try it, put its ID in the sandbox settings' `Skills`.
5. Run `dotnet test` and `godot --headless --path game -- --validate-content`. Playtest.

## Fields
| Field | Meaning | Example |
|---|---|---|
| `Id` | `skill.<name>`, matching the file name | `skill.needle_throw` |
| `CooldownSeconds` | Seconds after a use before it can be used again, times the user's `stat.skill_cooldown_factor` (1 by default; the skill tree can lower it). | 4 |
| `Targeting` | `Self`: effects aimed at the target land on the user (a buff). `Aim`: no target; effects start at the user and go along its aim (a projectile). | `Aim` |
| `Effects` | The effects, in order. | `SpawnEffectResource` `projectile.thrown_needle` |
| `Animation` | The animation the model plays on a use (the hook), lowercase snake_case, or empty. Nothing plays it yet: the models are placeholders. | `throw` |

## Rules
- An `Aim` skill has no target: its effects must be spawns or apply to `Self` (an `AddModifiersEffectResource`
  defaults to the target; set it to Self, or put it in a projectile's on-hit effects). A `Self` skill can't deal
  damage (its target is its user).
- A press while it can't be used (cooldown, a swing's wind-up or active phase, a dodge, a heal) is dropped, not buffered.
- Each use of a timed buff is its own grant: if the cooldown (after `stat.skill_cooldown_factor`) is shorter than the
  buff, uses stack.
- The cooldown is greater than 0; at least one effect, each valid. Its effects' references (modifier stats, spawned
  content) must exist and percents fit `ModifierPercentRange`.
- The effects' context: source = the user, source content = the skill's ID (so timed modifiers from it are one grant
  per use), point = the user's position, direction = the user's aim, target = the user (`Self`) or none (`Aim`).
- When the player can use one: not mid-swing (except to cancel recovery, like a dodge), not while dodging or healing,
  not when dead. A use ends the swing's recovery. Skills cost no stamina (design: cooldowns, not stamina).
- The cooldown is set when the skill is used, so a change to `stat.skill_cooldown_factor` affects the next use.

## Remove one
Delete the file and its translation keys, and take it out of the sandbox settings (an unknown skill there logs an
error and leaves its slot empty).

## Change the type itself (code)
- Domain: `SkillDefinition`, `SkillTargeting` (`src/Game.Domain/Content/`) and `SkillSlots` (`src/Game.Domain/Combat/`).
- Editor: `SkillResource` (`game/definitions/skills/`).
- Scene: `PlayerBody` (input) and `SandboxScene.EquipSkills`.
- Tests: `tests/Game.Domain.Tests/Combat/Skills/`, `tests/Game.Domain.Tests/Content/SkillDefinitionTests.cs`.
