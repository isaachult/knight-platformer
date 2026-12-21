# 0005: One modifier pipeline; effects attached to triggers

- Status: proposed (architecture lead, 2026-12-19); pending owner review in PR #104
- Issue: #14

## Context

Bonuses come from many places: skill tree nodes, achievements, hub upgrades, items, run effects
and heal charges. Run effects also add behaviour ("fire damage on hit", "heal after each room"). If each
source has its own code path, adding or removing a source means editing combat code, and stacking
rules drift apart.

## Decision

### Stats and modifiers (shared kernel)

- `StatId` identifies a stat (`stat.max_health`). Stats the code reads directly have named constants in
  `CoreStats` (a `Stats` class would clash with the `Stats` namespace); the full list is content, and **every stat definition declares a min and a max**.
- `Modifier(StatId Stat, ModifierOp Op, float Value)` is the change as content defines it, with
  `ModifierOp` = `Flat`, `PercentAdd`, `PercentMult`. Content doesn't know the instance, so the
  sheet assigns the `ModifierSource` when granting; `AppliedModifier(Modifier, ModifierSource)` is the
  granted form. `SourceKind.None = 0` is invalid, and kind numbers are never renumbered (they define
  the summation order). Percents are fractions (`0.25` = +25%).
- Value = `clamp((base + ΣFlat) × max(0, 1 + ΣPercentAdd) × Π max(0, 1 + m), min, max)`.
- Sums run in a fixed order (kind, id, instance) so float results are reproducible.
- The mapping rejects percent values outside `GameConfig.ModifierPercentRange` (default [-1, 10]).
- Stats stay `float`. Integer quantities (damage dealt, material counts) round with
  `MidpointRounding.AwayFromZero`. Fractional count bonuses round probabilistically (2.4 materials = 2,
  plus 1 with 40% chance), drawing from their own stream `Rng.For(runSeed, "reward_rounding", nodeId)`,
  never the `reward` stream, so `stat.material_find` can't shift later reward draws ([0008](0008-seeded-rng-streams.md)).
- **Max HP changes:** a drop clamps current HP; a rise keeps current HP (no free heal).
- Chances are in [0, 1]; the mapping rejects anything else.

### Unique sources

- `ModifierSource(SourceKind Kind, ContentId Id, int Instance)`. `Instance` comes from a per-combatant
  counter; adding a grant returns a handle with it. Two copies of the same run effect are two instances.
- `RemoveBySource(source)` removes exactly that one instance and its **children**.
- Modifiers added by an effect (`AddModifier`) get their own instance, recorded as a child of the
  granting source. Removing the parent removes the children.
- Timed modifiers use `SourceKind.Timed` and are removed by `Tick` when they expire.

### Bonus sources

- Combat owns `IBonusSource { IEnumerable<Modifier> Modifiers(); IEnumerable<TriggeredEffect> TriggeredEffects(); }`.
- Progression (levels, skill tree, achievements) and Hub (upgrades, items) implement it.
  `StartRun` adds all of them to the new player combatant; no source is special-cased.
- Run effects and consumable buffs are added to `RunState.Player` the moment they are gained, and
  removed by source at run end.
- Run holds the player as `Combat.Contracts.ICombatant` (`Raise`, `Stats`, `AddGrant`, `RemoveBySource`,
  `DequeueEvents`). The `Combatant` class stays in Combat's model, and only Combat constructs it,
  through a `CombatantFactory` exposed in `Contracts`. `Trigger` also lives in `Combat.Contracts`.

### Effects and triggers (Combat)

- A `Trigger` names a moment: `OnHit`, `OnKill`, `OnDamaged`, `OnDodge`, `OnSkillUsed`,
  `OnRoomEntered`, `OnRoomCleared`, `OnHealChargeUsed`. Triggers are an enum, because each one needs code
  that raises it. Combat raises combat triggers; Run use cases raise run-level ones on the player
  (`ClearRoom` → `player.Raise(Trigger.OnRoomCleared)`).
- An effect is a small rule with data: `ApplyStatus`, `DealDamage`, `Heal`, `AddModifier`,
  `RestoreStamina`, `GrantMaterial`, `RequestSpawn`. Definitions are polymorphic records mapped from
  polymorphic Resources; behaviour lives in one `IEffectHandler` per kind.
- `TriggeredEffect(Trigger, Condition?, EffectDefinition, Chance?, CanTrigger = false)`.
- Effects never write other contexts' state. `GrantMaterial` emits `MaterialGranted`, and Run adds it
  to the haul. `RequestSpawn` emits `SpawnRequested`, and presentation spawns the scene.
- Status definitions declare a stacking policy: `Refresh`, `StackTo(N)` or `Ignore`.
- Status ticks (damage over time) are `HitOrigin.Effect` at depth 1. They don't raise `OnHit`, but a
  kill by a status tick **does raise `OnKill`** for the credited combatant, so "on kill" run effects count
  burn kills.
- Kill credit stores the applier's **ID**, never a reference. If the applier is still in the encounter,
  it gets the credit. If it died or left, nobody does, except statuses applied by the player (directly
  or through the player's effects), which always credit the player.

### Recursion guard

- Every hit and heal carries a `HitOrigin`: `Direct` (a weapon or skill) or `Effect` with a depth.
- Triggers fire only for `Direct` hits, unless the effect that caused the hit sets `CanTrigger`.
- Depth is capped by `GameConfig.MaxTriggerDepth`: past it, debug builds throw; release builds stop
  that chain and log once per chain.

### Examples, all pure content

"Fire on hit" = `TriggeredEffect(OnHit, ApplyStatus(status.burning))`. "HP per room" =
`TriggeredEffect(OnRoomCleared, Heal(amount))`, which runs inside `ClearRoom` before rewards.
"Faster stamina regen" is a `Modifier`.

## Consequences

- New bonuses and most new run effects are pure content.
- A new effect kind or trigger is code, and the recipe asks for a handler, a Resource subclass, a
  mapping case and tests.
- Required tests include: two copies of one source added and removed independently; a timed child
  modifier expiring while its parent stays; two combatants with mutual thorns terminating; factor
  flooring with large negative percents; max HP drop and rise.
- Stacking, rarity and "filtered to your loadout" rules live in one place (Run's `RunEffectPool`).

## Rejected

- **A class per bonus or per run effect** (`FireOnHitEffect : RunEffect`): every new effect is code.
- **Sources identified by content ID alone:** two copies of an effect collide and removing one removes both.
- **Triggers as strings:** typos fail silently at runtime and nothing raises unknown triggers anyway.
- **Unbounded trigger chains:** thorns-on-thorns loops forever.
- **A scripting language for effects:** too much power and tooling for the current scope; revisit if
  the effect kinds explode.
- **Modifiers applied directly to node properties:** no single source of truth and no clean removal.
