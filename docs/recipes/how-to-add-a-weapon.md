# How to add a weapon

A weapon is a light-attack combo (one or more steps, in order) plus a heavy attack. Type `weapon`, folder
`weapons/`, class `WeaponResource` (each attack an `AttackResource` inside it), e.g. ID `weapon.needle_sword`,
file `game/content/weapons/needle_sword.tres`.

## Add one (content only)
1. Duplicate `game/content/weapons/needle_sword.tres` (or create a new `WeaponResource` in the editor).
2. Set `Id` to `weapon.<snake_name>`; name the file `<snake_name>.tres` (lowercase).
3. Fill `ComboSteps` (one `AttackResource` per step, in order) and `Heavy`.
4. Add translation keys `<id>.name` and `<id>.desc` to `game/localization/en.csv` (startup and `--validate-content` report a missing one).
5. To try it, set `Weapon` in `game/content/sandbox/sandbox_settings.tres` to its ID. (Weapon choice and
   pickups come later.)
6. Run `dotnet test` and `godot --headless --path game -- --validate-content`. Playtest.

## Fields
| Field | Meaning | Example (needle sword) |
|---|---|---|
| `Id` | `weapon.<name>`, matching the file name | `weapon.needle_sword` |
| `ComboSteps` | The light combo in order. A light press during an attack is buffered and continues with the next step; after the last step it starts over. | 3 steps |
| `Heavy` | The heavy attack. It ends the combo. | |
| `ComboWindowSeconds` | After an attack's recovery, how long a light press still continues the combo. | 0.35 |
| `MoveFactorWhileAttacking` | Share of movement speed left from press to end of recovery (0 to 1). | 0.25 |

Each attack (`AttackResource`):

| Field | Meaning |
|---|---|
| `Damage`, `Knockback` | Per hit. Each swing hits a target once while it stays in the box. |
| `StaminaCost` | Spent when the attack starts; without enough stamina it doesn't start (a buffered press is dropped). |
| `WindupSeconds` | Press until the hitbox comes out: the readable part. |
| `ActiveSeconds` | The hitbox is out (more than 0; it is always out for at least one physics frame). |
| `RecoverySeconds` | After the hitbox. A dodge can cancel the attack only now. |
| `Reach`, `Width` | The hitbox on the ground: a box `Width` wide reaching `Reach` metres in front (more than 0). |

## Rules
- At least one combo step and a heavy attack; no empty step slots. Times, damage, knockback and cost are 0
  or more; active time, reach and width more than 0. Problems name the step ("Combo step 2: ...").
- Attacks commit: each attack takes the aim when it starts and keeps it to the end of its recovery, and only a dodge during recovery
  cancels (it also starts the combo over and drops a buffered press).
- Design numbers live only in the `.tres`; tests check rules, not the numbers.

## Remove one
Delete the file and its translation keys, and clear it from `sandbox_settings.tres` if it is set there.

## Rename an ID
Nothing saves weapon IDs yet. Once saves do, add an ID-rename step to the next save migration, with a fixture.

## Change the type itself (code)
- Domain: `src/Game.Domain/Content/WeaponDefinition.cs` and `AttackDefinition.cs` (validation in
  `TryCreate`); the timing rules (combo, buffer, window, cancel) in `src/Game.Domain/Combat/Weapons/AttackSequence.cs`.
- Resources: `game/definitions/weapons/WeaponResource.cs` and `AttackResource.cs`.
- Registration: `game/definitions/ContentTypes.cs` (`All`).
- Scene: `game/features/player/PlayerWeapon.cs` (reads the attack actions, sizes and shows the hitbox) and
  the `Weapon` node in `player.tscn`; `PlayerBody` slows, locks the facing and handles the dodge cancel.
- Tests: `tests/Game.Domain.Tests/Content/WeaponDefinitionTests.cs`,
  `tests/Game.Domain.Tests/Combat/Weapons/AttackSequenceTests.cs`, and the zero-allocation test in
  `Performance/AllocationTests.cs`.
