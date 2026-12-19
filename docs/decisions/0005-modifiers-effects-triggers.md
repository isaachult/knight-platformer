# 0005: One modifier pipeline; effects attached to triggers

- Status: proposed (architecture lead, 2026-12-19); pending owner review in PR #104
- Issue: #14

## Context

Bonuses come from many places: skill tree nodes, achievements, Burrow upgrades, items, run effects
and cheese. Run effects also add behaviour ("fire damage on hit", "heal after each room"). If each
source has its own code path, adding or removing a source means editing combat code, and stacking
rules drift apart.

## Decision

**Stats and modifiers (shared kernel).**

- `StatId` is a strongly typed ID (`stat.max_health`, `stat.move_speed`). Stats the code reads
  directly have named constants in `Stats`; the full list of valid stats is content, validated at load.
- `Modifier(StatId Stat, ModifierOp Op, float Value, ModifierSource Source)`, with
  `ModifierOp` = `Flat`, `PercentAdd`, `PercentMult`.
- `StatSheet` holds base values and modifiers and computes
  `(base + ΣFlat) × (1 + ΣPercentAdd) × Π(1 + PercentMult)`, then clamps with min/max from the
  stat's definition. Values are cached and recomputed when modifiers change.
- `ModifierSource(SourceKind Kind, ContentId Id)` (for example `RunEffect / run_effect.ember_edge`).
  `RemoveBySource` drops everything a source added.
- Combat owns the `IModifierSource` port. Progression (levels, skill tree, achievements), Burrow
  (upgrades, items) and Run (run effects, cheese buffs) implement it. Building the player's
  `Combatant` collects modifiers from every registered source; no source is special-cased.

**Effects and triggers (Combat).**

- A `Trigger` names a moment: `OnHit`, `OnKill`, `OnDamaged`, `OnDodge`, `OnSkillUsed`,
  `OnRoomEntered`, `OnRoomCleared`, `OnCheeseEaten`. Triggers are an enum, because each one needs code
  that raises it; adding one is a deliberate code change with a test.
- An effect is a small rule with data: `ApplyStatus`, `DealDamage`, `Heal`, `AddModifier`,
  `RestoreStamina`, `GrantMaterial`, `RequestSpawn`. Definitions are polymorphic records
  (`EffectDefinition`) mapped from polymorphic Resources; behaviour lives in one `IEffectHandler`
  per effect kind.
- `TriggeredEffect(Trigger, Condition?, EffectDefinition, Chance?)` attaches an effect to a trigger.
  Run effects, items, skill tree nodes and weapons all carry lists of these.
- The `Combatant` holds active triggered effects (tagged with their `ModifierSource`, so they are
  removed the same way as modifiers). When combat code raises a trigger, matching effects run with
  an `EffectContext` (source, target, hit info, RNG stream).
- Effects that need the engine (a shockwave, a projectile) don't touch nodes: they emit a
  `SpawnRequested(ContentId, position, direction)` event that presentation fulfils.

"Fire on hit" is a run effect with `TriggeredEffect(OnHit, ApplyStatus(status.burning))`.
"HP per room" is `TriggeredEffect(OnRoomCleared, Heal(amount))`. "Faster stamina regen" is just a
`Modifier`. None needs new code.

## Consequences

- New bonuses and most new run effects are pure content.
- A new effect kind or trigger is code, and the recipe asks for a handler, a Resource subclass, a
  mapper case and tests.
- Stacking, rarity and "filtered to your loadout" rules live in one place (Run's effect pool), not
  in each effect.
- `PercentMult` makes very strong stacking possible; the config caps and the playtests decide how
  much of it content uses.

## Rejected

- **A class per bonus or per run effect** (`FireOnHitEffect : RunEffect`): every new effect is code.
- **Triggers as strings:** typos fail silently at runtime and nothing raises unknown triggers anyway.
- **A scripting language for effects:** too much power and tooling for the current scope; revisit if
  the effect kinds explode.
- **Modifiers applied directly to node properties:** no single source of truth and no clean removal.
