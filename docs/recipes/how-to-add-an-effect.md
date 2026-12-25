# How to add an effect

An effect is one small rule with data (decision 0005): deal damage, heal, restore stamina, grant timed stat
modifiers, spawn something. Content holds effects inside other definitions (a projectile's on-hit effects, a
skill's effects) as a list; `Encounter.ApplyEffects(list, context)` runs them in order.

## Use existing effects (content only)
Add effect resources to the list field of the content that holds them (for example a projectile's `OnHit`).

| Resource | Does | Fields |
|---|---|---|
| `DealDamageEffectResource` | Damage and knockback to whoever was hit, through the normal hit rules (teams, invulnerability, death). | `Damage`, `Knockback` (m/s) |
| `HealEffectResource` | Health back, up to the maximum; not for the dead. | `Amount`, `Subject` (Self or Target) |
| `RestoreStaminaEffectResource` | Stamina back, up to the maximum. | `Amount`, `Subject` |
| `AddModifiersEffectResource` | Timed stat modifiers (a slow, a haste) through the stat pipeline; each use is its own grant and expires on its own. | `Modifiers` (`ModifierResource`: stat, op, value; percents are fractions), `DurationSeconds`, `Subject` |
| `SpawnEffectResource` | Asks the scene to spawn something (a projectile) at the effect's point, going its direction. | `What` (content ID) |

`Subject` is who the effect applies to: the **Target** (whoever was hit) or **Self** (the one using it).
Validation runs when the holding content loads (`--validate-content` lists problems as `<id> effect N: ...`):
fields, then (through the holding definition) that modifier stats and spawned content exist and that percents lie in
`game_config.tres`'s `ModifierPercentRange` (percents are fractions: -0.5 is -50 %).

Put a list's whole damage in **one** `DealDamageEffectResource`: a landed hit usually makes the target briefly
invulnerable (`stat.hit_invulnerability`), so a second damage effect in the same list doesn't land.

**A content type that holds effects** (a projectile, a skill) calls `EffectList.CollectReferences` from its
`CollectReferences`, and implements `IConfigCheckedContent` by calling `EffectList.CheckConfig`, so loading rejects
bad lists instead of a fight throwing.

## Add a new kind of effect (code)
1. Domain: a `sealed record XxxEffect(...) : EffectDefinition(subject)` in `src/Game.Domain/Combat/Effects/EffectDefinition.cs`,
   with `ValidateFields` reporting every invalid field.
2. Domain: a case in `Encounter.ApplyEffects`. Effects never write other contexts' state: to reach presentation or
   another context, record an event (as `SpawnEffect` records `SpawnRequested`). Keep the case allocation-free when it
   changes nothing.
3. Editor: a `[GlobalClass] XxxEffectResource : EffectResource` in `game/definitions/effects/` with `[Export]` fields and
   `ToDefinition()`.
4. Tests: validation cases in `EffectListTests`, behaviour in `EncounterEffectTests`.
5. Add it to the table above.

## Not yet
Statuses (burn) and triggers (on hit, on kill, on dodge) come with #168.
