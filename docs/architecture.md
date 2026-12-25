# knight-platformer: architecture

> **Nothing here is set in stone either.** Sections are marked **Decided**, **Draft** or **Open**,
> like [design.md](design.md). Decided means "decided for now": changing it needs a decision record
> in [decisions/](decisions/) that replaces the old one.
>
> **Review status:** records 0002 to 0012 and the sections built on them are merged. Their `Status`
> lines in `decisions/` still read "proposed"; that is for the owner to update.

The goal is one thing above all: **adding, changing or removing content is cheap.** Weapons, skills,
enemies, rooms, maps, run effects, upgrades, achievements and story beats are data. Design numbers
live in data, never in code. Rules live in a plain C# domain that is tested without the engine.

Throughout this document, `res://` means the `game/` folder.

## Principles *(Decided)*

1. **Content is data.** Resource classes (`[GlobalClass]` C#) live in `game/definitions/`; the data
   (`.tres`) lives in `game/content/<folder>/`. A loader scans the folders: add a file to add content,
   delete it to remove it.
2. **Stable string IDs** (`weapon.needle_sword`). Saves and content reference IDs; unknown IDs in saves are
   kept aside, never fatal.
3. **One modifier pipeline** for every bonus: base value + `Modifier(stat, op, value)` granted under a `ModifierSource`,
   removed by source. ([0005](decisions/0005-modifiers-effects-triggers.md))
4. **Effects attached to triggers** (on hit, on kill, on dodge, on room cleared) build run effects,
   items and skill nodes. ([0005](decisions/0005-modifiers-effects-triggers.md))
5. **Composition over inheritance** for nodes: health, hitbox, hurtbox, stats, state machine and AI
   behaviours are components.
6. **Domain events** for cross-context reactions; **use cases** for the core flow. ([0006](decisions/0006-event-bus.md))
7. **One autoload.** ([0007](decisions/0007-composition-root.md))
8. **Rules in `Game.Domain`**, tested with `dotnet test`; nodes stay thin.
   ([0001](decisions/0001-csharp-instead-of-gdscript.md), [0004](decisions/0004-domain-godot-boundary.md))
9. **Feature folders**, not layer folders. ([0003](decisions/0003-solution-layout.md))
10. **Versioned saves with migrations**, tested with fixtures. ([0009](decisions/0009-save-format-and-migrations.md))
11. **All player-facing text goes through translation keys.**
12. **Static analysis on:** nullable reference types, analyzers, `dotnet format`, warnings as errors.
13. **Every content type has a "How to add X" recipe** and tests ([template below](#recipe-template-decided)).
14. **No design numbers in code.** Per-content numbers live in the content; global tunables live in
    one config resource (`content/config/game_config.tres`).
15. **Deterministic and culture-proof domain:** seeded streams, ordinal sorting, invariant formatting
    ([enforcement](#enforcement-decided)).
16. **Neutral code names.** Code, contexts, events, enums and config keys use role names (`Hub`,
    `HealCharge`, `Lure`), never story-setting words. The setting lives only in content, translations,
    assets and the design and story docs, so it can be replaced without touching code
    ([0010](decisions/0010-neutral-code-names.md), [setting words](#setting-words-and-code-names-decided)).
17. **Smooth under load, without a hard frame target.** Per-frame code doesn't allocate, garbage is
    collected at quiet moments, and mass projectiles skip nodes ([Performance](#performance-draft),
    [0011](decisions/0011-performance-guidelines.md)).

## Glossary (ubiquitous language) *(Draft)*

Use these words in code, docs and issues. Code names in `monospace`.

| Term | Meaning |
|---|---|
| **Content** | Any authored data item with an ID: weapon, skill, enemy, room template, map, run effect, upgrade, material, item, achievement, story beat, status effect, stat, skill tree node. |
| **Definition** | The immutable domain record for a content item (`WeaponDefinition`). Type Object for the runtime instance. |
| **Resource** | The Godot-side editor class and `.tres` file a definition is mapped from (`WeaponResource`). |
| **Content ID** | Stable string ID `<type>.<name>` in snake_case (`enemy.alley_cat`). In code a typed `ContentId<TDefinition>` (a `readonly record struct` over the string); the prefix is checked against the definition type on construction, so a weapon ID can't be passed where an enemy ID is expected. Created only through `TryParse` (never throws); `default` is invalid. |
| **Content key** | `ContentKey`: an untyped but validated ID string, for references that can point at any type (`ModifierSource.Id`, saves, events, orphans). `ContentId<T>` converts to it. |
| **Type / folder** | `<type>` is the singular ID prefix (`run_effect`); `<folder>` is the plural folder name (`run_effects/`). |
| **Registry** | `ContentRegistry`: all loaded definitions, sorted by ID (ordinal). The only place IDs are resolved. |
| **Stat** | A number an entity has (`stat.max_health`), with a declared min and max. `StatId`. |
| **Modifier** | A change to a stat: `Flat`, `PercentAdd` or `PercentMult` (percents as fractions). |
| **Modifier source** | Who granted a modifier or effect: kind, ID and instance. Removing a source removes that one grant and its children. |
| **Bonus source** | Anything that grants permanent modifiers and triggered effects to the player (`IBonusSource`). |
| **Stat sheet** | Base stats plus modifiers, with computed values. `StatSheet`. |
| **Combatant** | The domain side of a living entity in a fight: stats, health, stamina, statuses, triggered effects. Other contexts see it only as `ICombatant` (Combat.Contracts). |
| **Encounter** | One room's fight in the domain: all combatants, hit resolution, the per-frame tick. |
| **Hit origin** | `Direct` (weapon, skill) or `Effect` (caused by an effect, with a depth). Guards trigger chains. |
| **Trigger** | A moment effects can attach to (`OnHit`, `OnRoomCleared`...). |
| **Effect** | A small rule with data (`ApplyStatus`, `Heal`, `AddModifier`...). |
| **Triggered effect** | An effect attached to a trigger, with optional condition, chance and `CanTrigger`. |
| **Status effect** | A timed state on a combatant (burning, bleeding, slowed), with a stacking policy. Content. |
| **Loadout** | The weapon and two skills chosen before a run. Fixed during the run. |
| **Run** | One attempt from the hub to death or victory. `RunState`, which owns the player's combatant. |
| **Run seed** | The 64-bit seed a run's map and rewards derive from. Internal: hidden from players, logged as hex for tests and bug reports. |
| **Map** | Content: setting, room pool, generation rules, difficulty, boss. A **run map** (`RunMap`) is one generated instance. |
| **Map node** | One room slot on a run map, with a room kind and a reward type. `MapNode`, never "node" alone. |
| **Room kind** | Combat, elite, rest, trader, boss. |
| **Room template** | A hand-made room scene plus metadata, placed into map nodes. |
| **Reward type / reward** | What a map node shows (XP, HP, materials, run effect, item) / what is rolled on arrival. |
| **Run effect** | A temporary bonus earned in a run: modifiers and/or triggered effects. Lost when the run ends. |
| **Haul** | What a run brings home: XP, materials, items, boss kills. Settled when the run ends. |
| **Character** | One save slot: the per-context aggregates, keyed by slot ID. |
| **Character progress** | Level, XP, skill points, skill tree allocations. `CharacterProgress`. |
| **Stash** | Materials and items owned by the character. |
| **Workshop** | Upgrade levels for weapons, armor and heal charges, with milestone gates. |
| **Milestone gate** | An upgrade tier that needs a boss-specific material. |
| **Hub** | The safe place between runs: traders, stash, upgrades, the start-run door. |
| **Heal charge** | A limited healing consumable carried into a run; using one takes a moment and can be interrupted. Refilled at rest rooms. |
| **Lure** | A tool every player has that enemies with a lure behaviour are drawn to and chase. |
| **Trader** | A hub NPC that offers upgrades, crafting or services. Which traders exist is content. |
| **Story flag / beat** | A named fact in the save (`flag.met_scholar`) / content that sets flags and unlocks dialogue when its condition holds. |
| **Orphans** | Save entries whose content ID no longer exists; kept aside and restored if the content returns. |
| **Config** | `GameConfig`: global tunables (stamina costs, i-frame length, map size ranges, caps). |

## Bounded contexts *(Decided)*

Details and alternatives: [0002](decisions/0002-bounded-contexts.md). Rows marked *Draft* get settled
in their POCs (POC 4, #101, for progression and saves).

| Context | Owns | Aggregates / key types | Publishes (examples) |
|---|---|---|---|
| **Shared kernel** | IDs, stats, modifiers, RNG, event bus, config, `IClock`, `ISeedSource`, `IGameLog` | `ContentId<T>`, `StatId`, `Modifier`, `StatSheet`, `Rng`, `IEventBus` | none |
| **Content** | Definitions, registry, validation | `ContentRegistry`, `*Definition` | none |
| **Combat** | Damage, health, stamina, statuses, cooldowns, effects on triggers | `Combatant` (seen outside as `ICombatant`), `CombatantFactory`, `Encounter` | `DamageDealt`, `EnemyKilled`, `PlayerDied`, `StatusApplied`, `MaterialGranted`, `SpawnRequested` |
| **Run** | Map generation, position, rewards, run effects, heal charges, haul, the player's combatant | `RunState` (owns `Player : ICombatant`), `RunMap`, `MapGenerator`, `RewardRoller`, `RunEffectPool` | `RunStarted`, `RoomEntered`, `RoomCleared`, `RewardTaken`, `RunEffectGained`, `BossDefeated`, `RunEnded` |
| **Progression** *(Draft)* | XP, level, skill tree, achievements | `CharacterProgress`, `AchievementLedger` | `LevelGained`, `SkillNodeUnlocked`, `AchievementUnlocked` |
| **Hub** *(Draft)* | Materials, items, traders, crafting, upgrades, milestone gates | `Stash`, `Workshop` | `MaterialsBanked`, `UpgradePurchased`, `ItemCrafted` |
| **Story** *(Draft)* | Flags, beats, conditions | `StoryState` | `StoryFlagSet`, `StoryBeatReached` |
| **Persistence** *(Draft)* | Save documents, versions, migrations | `SaveDocument`, `ISaveMigration`, `ISaveStore` (port) | `CharacterSaved` |
| **Presentation** (Godot) | Scenes, nodes, input, physics, animation, UI, audio | not domain | none (Godot signals locally) |

### Context map

```mermaid
flowchart LR
    subgraph Domain["Game.Domain (no Godot)"]
        SK["Shared kernel<br/>IDs, stats, modifiers, RNG, bus"]
        CT["Content<br/>registry, definitions"]
        CB["Combat<br/>Combatant, Encounter"]
        RN["Run<br/>RunState owns Player"]
        PG["Progression<br/>+ achievements"]
        HB["Hub"]
        ST["Story"]
        PS["Persistence"]
    end
    PR["Presentation<br/>(Godot project)"]

    CT -->|definitions| CB
    CT -->|definitions| RN
    CT -->|definitions| PG
    CT -->|definitions| HB
    CT -->|definitions| ST

    RN -->|"holds player as ICombatant, raises run triggers"| CB
    PG -.->|"IBonusSource (port)"| CB
    HB -.->|"IBonusSource (port)"| CB

    CB ==>|"event: MaterialGranted"| RN
    RN ==>|"SettleRun use case"| PG
    RN ==>|"SettleRun use case"| HB
    RN ==>|"events: BossDefeated, RunEnded"| ST
    CB ==>|events| PG
    RN ==>|events| PG
    PG -.->|"IPayment (port, respec)"| HB

    PS -->|snapshots| PG
    PS -->|snapshots| HB
    PS -->|snapshots| ST

    PR -->|"use cases: StartRun, ClearRoom, EndRun<br/>Encounter.ResolveHit, Tick"| Domain
    Domain ==>|"events (HUD, audio, spawns)"| PR

    classDef draft stroke-dasharray: 5 5
    class PG,HB,ST,PS draft
```

Arrow styles: solid = depends on / calls; dotted = port implemented by the source and consumed by the
target; thick = domain events or an orchestrating use case. Dashed boxes are Draft. Every context also
depends on the shared kernel (not drawn).

### Crossing rules

- **Use cases** for the core flow: `RoomScene` calls `ClearRoom` when the encounter reports the last
  enemy dead, and `EndRun(Death)` when it reports the player dead. Never an event subscription.
- **Events** for reactions that may be added or removed freely: achievements, story, HUD, audio, spawns,
  and `MaterialGranted` (Combat → Run's haul).
- **Ports** (interface owned by the consumer, implemented by the provider): `IBonusSource` (Combat),
  `ISaveStore`, `IClock`, `ISeedSource`. *(Draft: `IPayment` for respec, owned by Progression,
  implemented by Hub's `Stash`.)*
- **Multi-context use cases** that must land together and be saved: `StartRun`, `SettleRun`,
  `PurchaseUpgrade`, `UnlockSkillNode`. *(Draft: `SettleRun` gives XP to Progression and materials and
  items to Hub; Story reacts to the events.)*
- A context references another only through its `Contracts` namespace (events, ports, interfaces such
  as `ICombatant`, factories such as `CombatantFactory`). NetArchTest fails if Run touches the
  `Combatant` class.

### The player's combatant

- `StartRun` asks Combat's `CombatantFactory` for the player's combatant, built from the loadout
  definitions, the player definition's base stats (`game/content/players/`) and every registered
  `IBonusSource` (skill tree, achievements, upgrades, items).
- Run holds it as `ICombatant` (`Raise`, `Stats`, `AddGrant`, `RemoveBySource`, `DequeueEvents`).
  `Trigger` lives in `Combat.Contracts`.
- `RunState.Player` owns it until `RunEnded`. HP, stamina and heal charges live only there. Rooms attach the
  player node to it; they never rebuild it.
- Gaining a run effect adds its modifiers and triggered effects to the player immediately. At run end
  they are removed by source.
- Run use cases raise run-level triggers on it: `ClearRoom` calls `player.Raise(Trigger.OnRoomCleared)`,
  so "heal after each room" runs inside `ClearRoom`, before rewards are rolled.
- `RewardRoller` reads `RunState.Player.Stats` (for example `stat.material_find`).
- Combat never writes Run state: `GrantMaterial` emits `MaterialGranted`, and Run adds it to the haul.
- Use cases that change the player outside an encounter `Tick` (`StartRun`, `ClearRoom`, `TakeReward`,
  gaining a run effect, the rest-room heal) drain the player's events and publish them themselves.
- Enemies are per-room combatants, built from `EnemyDefinition` plus map difficulty modifiers.

## The domain / Godot boundary *(Decided)*

Details and alternatives: [0004](decisions/0004-domain-godot-boundary.md).

### Responsibilities

| Godot (presentation) | Domain |
|---|---|
| Movement on the ground plane, physics, collision, hit detection (`Area3D`; mass projectiles use a grid, [0011](decisions/0011-performance-guidelines.md)) | Damage resolution, health, stamina, statuses |
| Animation, VFX, camera, audio | Stats, modifiers, effects, triggers, cooldowns |
| Input (keyboard+mouse, controller), aim assist | Map generation, rewards, run effects, heal charges |
| AI steering and perception, chasing the lure | XP, skill tree, achievements, upgrades, crafting |
| Spawning scenes, room scenes, UI screens | Story flags and beats, saves and migrations |
| Translation lookup (`Tr()`) | Translation **keys** only, never display text |

Movement speed, dodge length and similar values are read from the combatant's `StatSheet`, so
modifiers apply to them too. The player's body (`features/player/PlayerBody`, a `CharacterBody3D`) reads
`stat.move_speed`, `stat.move_acceleration` and `stat.move_deceleration` every physics frame; its
combatant comes from `CombatantFactory.CreatePlayer` (the player content's base stats over every stat's
default). Facing follows the cursor's point on the ground with keyboard and mouse, and the right stick
(else the movement direction) with a controller.

The game is drawn in 3D with gameplay on the ground plane ([0012](decisions/0012-3d-on-a-ground-plane.md)):
bodies move on X/Z with Y locked at 0, Y is up and 1 unit is 1 metre. The domain works in 2D on that
plane; adapters map domain (x, y) to Godot (x, 0, z).

### One physics frame *(Decided)*

- A room owns one `Encounter` (Combat application layer) holding all combatants: the attached player
  and the room's enemies.
- A `Hurtbox` overlap calls `encounter.ResolveHit(attackerId, targetId, hit)`. It returns a `HitResult`
  (damage, killed, knockback, statuses applied) for same-frame feedback (flash, knockback, death animation).
  Mass projectiles have no `Area3D`: the projectile system finds overlaps in its own spatial grid and
  calls the same `ResolveHit` ([Performance](#performance-draft)).
- `RoomScene._PhysicsProcess` calls `encounter.Tick(dt)` once per frame: statuses, cooldowns, regen,
  timed modifiers, and kill credit for damage over time. The result (`EncounterTickResult`) tells
  `RoomScene` whether the player or the enemies are defeated, and which fell first if both did; it calls
  the use case.
- At the end of `Tick`, the encounter drains the events recorded by all combatants and publishes them.
  Events from hits resolved during the physics step are published at the next `Tick`; anything that must
  react the same frame uses `HitResult`.
- Before `RoomScene` calls `EndRun` or `ClearRoom`, or is freed, it drains the encounter's events once
  more; the use case publishes them before its own events.
- Presentation handlers that add or remove physics nodes (spawns, despawns) use `CallDeferred`, because
  Godot forbids changing physics state while it flushes queries.

### Combat rules *(Draft)*

The core lives in `src/Game.Domain/Combat/` (`Combatant`, `Encounter`; IDs, hits and events in
`Combat/Contracts/`). Every number below is a stat in `game/content/stats/`, so modifiers change it.

- **Health** is a whole number. Damage rounds halves away from zero (from `int.MaxValue` up it counts as
  `int.MaxValue`); a hit that rounds to 0 still lands (knockback, `DamageDealt` with 0) but starts no
  invulnerability. Overkill is reported in full. Max health's minimum must be at least 1, so a max-health
  change never kills.
- **Invulnerability** is one timer, counted down by `Tick`: taking damage sets it to at least
  `stat.hit_invulnerability` (the hit window), a dodge to at least `stat.dodge_invulnerability`; the longer
  one wins. Hits during it are ignored. The hit window keeps one attack overlapping for several frames, or a
  crowd hitting at once, from landing many times.
  - The stat's default is short, for enemies: weapons track "already hit by this swing" themselves (#30),
    so combos aren't swallowed. The player's longer window comes from the player content (#143).
  - Damage over time (statuses, later) doesn't go through `ResolveHit`: it neither starts nor respects the
    hit window, so a burn can't make its target permanently invulnerable.
- **Dodge:** needs the combatant alive, not already dodging and with `stat.dodge_cost` stamina. It lasts
  `stat.dodge_duration`; presentation moves the body `stat.dodge_distance`.
- **Stamina** regenerates at `stat.stamina_regen` per second once `stat.stamina_regen_delay` has passed
  since stamina was last spent. Stamina within a small tolerance of a cost pays it
  (`Combatant.StaminaEpsilon`, growing with large values).
- **Teams:** a `Hit` carries its attacker's team, so a projectile still counts after its shooter is
  removed. Hits from the target's own team are ignored unless `GameConfig.FriendlyFire`; a combatant never
  hits itself; `Team.None` is a neutral hazard that hits everyone, with a `default` attacker. The attacker
  only gets the credit and needn't be in the encounter. A hit on a target that isn't in the encounter is
  ignored, not an error (physics can report a hit in the frame something was removed). Bad numbers
  (negative, NaN, an unknown team) are bugs and throw.
- **Knockback** is scaled by `1 - stat.knockback_resistance` (clamped to 0..1). The domain returns the
  strength; presentation applies the direction.
- **Death:** 0 health records `PlayerDied` (player team) or `EnemyKilled` (enemy team), with the killer.
  With friendly fire on, an enemy's killer can be another enemy, so reward and credit handlers check it.
  The dead take no hits, don't dodge, spend or regenerate.
- **Defeat:** `Tick` returns `EncounterTickResult`: a side is defeated when it has had a member and none
  present is alive, and `FirstDefeated` says which side fell first by kill order. A living newcomer (a
  new wave) undoes its side's defeat; waves themselves are the room's business.
- **Events** are recorded by the combatant they happen to and published together at the end of
  `Encounter.Tick`: removed combatants' events first (in removal order), then each present combatant's in the
  order they were added, each keeping its own order. Removing a combatant keeps its unpublished events.
  Event handlers must not call `Tick` (it throws).

### Content mapping

```
game/content/weapons/needle_sword.tres      (data, edited in Godot)
        │ ResourceLoader
        ▼
WeaponResource : Resource  [GlobalClass]    (game/definitions/weapons/)
        │ ToDefinition()
        ├──► WeaponDefinition (record)  ──► ContentRegistry (domain)
        └──► scene, model, sounds       ──► PresentationCatalog (Godot), same ContentId
```

- Mapping is `TryToDefinition(out definition, out problems)` on the Resource class, which implements
  `IContentResource`; a separate mapper class is optional. Definitions implement
  `IContentDefinition<TSelf>` (`Key`, `TypePrefix`, `CollectReferences`).
- `ContentLoader` (`game/adapters/`) loads the config and each folder from `res://content/`, skips folder
  entries, sorts file names ordinally, and wraps each mapping so one bad file doesn't crash the load.
  It feeds a domain `ContentRegistryBuilder` (`AddFolder`, `Add`, `AddFailure`, `SetConfig`, `Require`),
  whose `Build()` does all the validation and returns a `ContentLoadResult` (content or null, plus sorted
  `ContentIssue`s with kinds such as `DuplicateId`, `DanglingReference`, `DependsOnInvalid`, `RequiredMissing`).
- One table (`game/definitions/ContentTypes.cs`) lists each content type with
  `ContentType.Of<TResource, TDefinition>("folder")`: folder, ID prefix (from `TDefinition.TypePrefix`),
  Resource class. Single-item resources (`content/config`, `content/camera`, `content/input`, `content/sandbox`)
  are not in it.
- Polymorphic content (effects, conditions, generation rules) uses Resource subclasses mapped to
  polymorphic domain records.

### Content validation

- IDs match `^<type>\.[a-z0-9_]+$`, with the prefix matching the folder (`weapons/` → `weapon.`).
- File and folder names are lowercase snake_case. A file name that differs from the ID's last segment
  is a warning; a difference only in letter case is an error (exported `.pck` files are case-sensitive).
- IDs are read with `ContentId<T>.TryParse`; failure invalidates the item, never throws.
- Duplicate IDs: both are rejected. Dangling references, unknown stats, null `[Export]` references and
  out-of-range values invalidate the item. Exception: base stat values that override a stat's default
  (a player's `BaseStats`) may lie outside the stat's range; computed values are clamped to it. A file that
  can't load because a file it points at is gone is a `LoadFailed` that names the missing file. Skipping is transitive (repeat until stable).
- The registry builder does these checks; the result doesn't depend on load order.
- Debug builds refuse to start on errors. Release builds skip invalid items; missing **required content**
  (config, starting weapon, a map with a boss) shows an error screen instead of a black screen (`SceneRouter.ShowError`; debug builds also list the errors).
- For POC 1 to 3: `godot --headless --path game -- --validate-content` exits non-zero on errors.
- *(Draft)* Missing translation keys (known keys passed from `TranslationServer`): a warning now, an
  error once text work starts.
- Mods aren't supported; that would need a decision record.

### Time, randomness, math

- **Time:** domain objects expose `Tick(float deltaSeconds)`, driven once per physics frame. No clocks in
  the domain; `IClock` gives UTC `DateTimeOffset`, stored as ISO 8601.
- **Randomness:** seeded streams owned by the domain, keyed by purpose and map node
  ([0008](decisions/0008-seeded-rng-streams.md)). Visual-only randomness through `CosmeticRandom`.
- **Math:** `System.Numerics.Vector2` in the domain, on the ground plane; `ToGodot()` (to `Vector3` at
  y = 0) and `ToNumerics()` (drops y) in `game/adapters/`.
  Map generation uses integer grid coordinates.

## Modifiers, effects and triggers *(Decided)*

Details and the full rules: [0005](decisions/0005-modifiers-effects-triggers.md).

- Value = `clamp((base + ΣFlat) × max(0, 1 + ΣPercentAdd) × Π max(0, 1 + m), min, max)`; summed in
  (kind, id, instance) order. Every stat declares min and max.
- Percents are fractions; the mapping rejects values outside `GameConfig.ModifierPercentRange` (default [-1, 10]).
- Integer quantities round `AwayFromZero`; fractional count bonuses round probabilistically from their
  own `reward_rounding` stream (never the `reward` stream).
- Max HP drop clamps current HP; max HP rise keeps current HP.
- `ModifierSource(Kind, Id, Instance)`: each grant is unique; `RemoveBySource` removes one grant and its children.
- Timed modifiers (`SourceKind.Timed`) expire in `Tick`.
- Status definitions declare stacking: `Refresh`, `StackTo(N)` or `Ignore`.
- Triggers fire only for `HitOrigin.Direct`, unless the effect sets `CanTrigger`. Depth cap
  `GameConfig.MaxTriggerDepth`: throws in debug; in release stops the chain and logs once per chain.
- Status ticks are `HitOrigin.Effect` at depth 1: no `OnHit`, but a kill by a tick raises `OnKill`, so
  "on kill" effects count burn kills.
- Kill credit stores the applier's ID. Applier still in the encounter → it gets the credit; died or
  left → nobody, except player-applied statuses, which always credit the player.

| Run effect | Built from |
|---|---|
| Fire damage on hit | `OnHit → ApplyStatus(status.burning)` |
| Heal after each cleared room | `OnRoomCleared → Heal(amount)`, raised by `ClearRoom` |
| Faster stamina regen | `Modifier(stat.stamina_regen, PercentAdd, 0.25)` |
| More crafting materials | `Modifier(stat.material_find, PercentAdd, 0.2)`, read by `RewardRoller` |
| Shockwave on last combo hit | `OnHit [condition: combo_finisher] → RequestSpawn(effect.shockwave)` |

Rarity, stacking limits and "filtered to fit your loadout" are rules in Run's `RunEffectPool`,
driven by tags on the definitions.

## Domain events and the bus *(Decided)*

Details: [0006](decisions/0006-event-bus.md).

- Events are past-tense `sealed record`s with IDs and plain values, in each context's `Contracts`.
- Aggregates **record** events; use cases (and the `Encounter`, once per `Tick`) **publish** them.
- Synchronous, main thread (asserted in debug), FIFO, delivery by exact type.
- Each event goes to a snapshot of subscribers: disposed during delivery → skipped; added during delivery
  → later events only.
- Handler exceptions are logged; debug collects them and rethrows an `AggregateException` after the drain.
- `GameConfig.MaxEventsPerDrain` caps loops: debug throws; release logs once, discards the rest of that
  drain's queue and continues (a pending save still runs).
- `DequeueEvents()` empties the list, so nothing is published twice.
- "Debug" = `OS.IsDebugBuild()`, passed to the domain as a flag in `Services`.
- Nodes subscribe in `_EnterTree` and dispose in `_ExitTree` (`Subscriptions` helper); never in `_Ready`.
- Debug builds log the subscriber count at every scene change, to spot leaks.
- Godot signals only inside a scene (child component → owner).

## Wiring: the composition root *(Decided)*

Details: [0007](decisions/0007-composition-root.md).

- `GameRoot` is the **only autoload**. It builds config, registry, bus, clock, seed source, save store,
  use cases and bonus sources by hand into an immutable `Services` record.
- Scene roots get `Services` through `Bind(Services)`; tests call it with fakes. `GameRoot.Services` is
  only a fallback for a scene root run on its own.
- `SceneRouter` instantiates the `PackedScene`, calls `Bind(services)`, removes and frees the old scene,
  then `AddChild`s the new one (so the old scene's `_ExitTree` runs first and a reloaded root keeps its
  name). Never `ChangeSceneToFile`/`ChangeSceneToPacked`. Scenes reach it through `Services.Scenes`
  (`ISceneNavigator`: `GoTo`, `Reload`).
- Binding cascades: each bound node binds its children in its own `_EnterTree`, or before `AddChild`
  for instanced children. An unbound component throws.
- Leaf components never touch `GameRoot`. Audio, music and scene switching are children of `GameRoot`.

## Enforcement *(Decided)*

| Rule | Enforced by |
|---|---|
| Domain has no Godot reference | Project references, plus a build-time MSBuild guard (added in #103) |
| Banned APIs in the domain | `Microsoft.CodeAnalysis.BannedApiAnalyzers` with `BannedSymbols.txt`: `System.Random`, `DateTime.Now`/`UtcNow`, `DateTimeOffset.Now`, `Environment.TickCount*`, `Stopwatch`, `Guid.NewGuid`, `string.GetHashCode` overloads, `Task.Run`, `Parallel.*`. `System.HashCode` stays allowed (value objects need it for `GetHashCode` overrides). |
| No hash code as seed, stream key or ordering | Review only (calls through `object` can't be caught); stable hashing uses SplitMix64 or our own hash |
| No gameplay RNG outside the domain streams | Banned in the Godot project too: `GD.Randf`, `Randfn`, `Randi`, `RandRange`, `Randomize`, `Seed`, `RandFromSeed`, `RandomNumberGenerator`, `System.Random`, `Godot.Collections.Array.PickRandom`/`Shuffle`. `CosmeticRandom` is the one allowed exception, for visuals |
| Culture-proof code | CA1304, CA1305, CA1307, CA1309, CA1310, CA1311 as errors in **both** projects (`Directory.Build.props`) |
| Contexts cross only through `Contracts` | NetArchTest in `Game.Domain.Tests` |
| One autoload | A test that parses `[autoload]` in `game/project.godot` |
| Deterministic content order | Golden-seed test with a shuffled registry insertion order |
| Everything else (thin nodes, no design numbers, translation keys) | Convention and the review checklist |

Culture rules (the owner may run a Swedish locale: comma decimals, U+2212 minus):

- Non-display formatting and parsing use `CultureInfo.InvariantCulture`.
- **Interpolated strings aren't checked by CA1305.** Non-display strings (stream keys, IDs, log
  lines, debug commands) use `string.Create(CultureInfo.InvariantCulture, $"...")` or
  `FormattableString.Invariant($"...")`. The domain tests run under `sv-SE`, so a leak shows up.
- `GameRoot` sets `CultureInfo.DefaultThreadCurrentCulture` to invariant at startup as a backstop.
- ID comparisons and sorts use `StringComparer.Ordinal`.
- Display text and numbers go through the translation layer.

## Nodes and components *(Draft)*

- Entities are a thin scene root plus components: `CombatantNode` (attached to a domain `Combatant` in
  the room's `Encounter`), `Hitbox`, `Hurtbox`, `Mover`, `StateMachine`, `AiBrain` with pluggable
  behaviours, `LureTarget` (makes an enemy react to the lure).
- **State** pattern for player and enemy states: plain C# state classes owned by a `StateMachine`
  node (idle, move, attack, dodge, stagger, use heal charge). States read stats from the combatant.
- **Strategy** for AI behaviours (chase, keep distance, circle, follow the lure): `[GlobalClass]`
  Resources referenced by the enemy definition, so new enemies mix existing behaviours as data.
- No inheritance deeper than `Node3D → OurComponent`. Shared behaviour goes into a component, not a base class.

## Saves *(Draft until POC 4, #101)*

Details and the full rules: [0009](decisions/0009-save-format-and-migrations.md).

- One JSON file per slot in `user://saves/`; slot IDs generated by the game, `^[a-z0-9_]{1,32}$`.
- `System.Text.Json` with a source-generated context only; no type names from files; size cap before parsing.
- Take the slot lock **before** reading. Only a failed open counts as locked (a leftover `.lock` means
  nothing); retry briefly (antivirus). Locked elsewhere → read-only.
- Load: main → `.bak` → else the slot is **unloadable**: copied to `saves/corrupt/` once per file content,
  never auto-saved, and the UI offers only "show files" and an explicit "delete slot" (moves files to `corrupt/`).
- Newer `schemaVersion` or locked → **read-only**: viewable, but no run or hub transaction; the UI says why.
- Write: size check (over `MaxSaveBytes` → refuse, keep old files, report) → `.tmp` → flush to disk →
  `File.Replace` (or `File.Move`) → 3 retries → else keep old files and report. Only a file that loaded
  and validated this session becomes `.bak`. A slot's stray `.tmp` is deleted only under its lock.
- Migrations on a deep clone of the raw `JsonObject`; `<slot>.v<old>.bak` kept once; contiguous chain
  tested; fixtures per version, never edited.
- IDs read with `TryParse`; unparsable or unknown IDs go to `orphans`. Restored orphans go through the
  same validate-and-clamp; ID-rename migrations apply to orphans too; each section defines a merge rule
  for a restored ID with a live entry (counts add, flags OR, levels max).
- Never `ResourceLoader.Load`/`GD.Load` a path from user data.
- A save runs after the bus queue drains. Save points: after `SettleRun`, after each hub
  transaction, on quit.
- Settings are a separate versioned JSON file (no `ConfigFile`, no `str_to_var`).

## Performance *(Draft)*

Details: [0011](decisions/0011-performance-guidelines.md). There is **no hard frame target**; these are
guidelines, evaluated in POC 5 (#128).

- **Guidelines:** no full garbage collections during a fight; close to zero bytes allocated per frame in
  steady state; a stress room (starting load 150 enemies and 1,000 projectiles, kept in data) stays
  smooth on a mid-range PC.
- **Per-frame code** (`Encounter.Tick`, stat reads, enemy behaviour, projectiles, hit handling) doesn't
  allocate: no LINQ, capturing lambdas, `foreach` over interfaces, boxing, string building or new
  collections per tick. Reuse buffers. Godot side: store node references and `StringName`s; no
  `GetNode("path")`, `GetChildren()` or `Godot.Collections` per frame. Allocation tests
  (`tests/Game.Domain.Tests/Performance`, #119) guard the domain: stat reads, `StatSheet.Tick` with
  nothing expiring, and event publishing, with or without subscribers. `StatSheet.Tick` returns a
  reused list, valid until the next `Tick`; iterate it by index. Expiring a grant still allocates (a
  rare event, not steady state).
- **Garbage collection** only at quiet moments: one Godot-side service collects on room transitions,
  load screens and the hub, and sets `SustainedLowLatency` during fights (#122). Nothing else calls `GC`.
- **Stats** are cached per stat and invalidated by a version number (#118).
- **Short-lived nodes are pooled** (hit effects, damage numbers); pool sizes are data (#123).
- **Mass projectiles** are plain data in arrays, checked against combatants through a spatial grid and
  drawn with `MultiMeshInstance3D`; hits go through `encounter.ResolveHit` (#124). Melee, the player,
  enemies and special projectiles keep `Area3D`.
- **Crowds** of basic enemies share a direction field, push apart through the grid, and spread their
  decisions across frames (#125). Special enemies and bosses keep full physics.
- **3D costs:** GPU time (shadows, lights, effect overdraw) and animating crowds. Basic crowd enemies
  may use low bone counts or baked animation ([0012](decisions/0012-3d-on-a-ground-plane.md), #125).
- **Frame pacing:** physics at 60 ticks per second, 3D physics interpolation on, vsync on by default (#120).
- **Measuring:** a debug overlay (#121) and a stress room (#126).

## Text and localization *(Decided)*

- Domain and content hold translation **keys**, never display text. Default keys derive from the ID:
  `weapon.needle_sword.name`, `weapon.needle_sword.desc`. (Per-Resource key overrides aren't supported yet;
  the checks below assume the derived keys and change with them.)
- Translations in `game/localization/*.csv` (Godot's CSV translation import). English first.
- **Display names:** every content item's name is the key `<id>.name` (`enemy.alley_cat.name`), so
  the line to change is found from the ID alone. Renaming something is one line in `en.csv`; the ID,
  saves and code stay the same. Places and things with no content ID (the hub itself, the heal charge)
  get fixed keys like `hub.name` and `heal_charge.name`. Enforced by tests (#113).
- **UI keys:** `ui.<screen>.<thing>` (`ui.error.title`, `ui.error.quit`), all lowercase with dots.
  Content text is `<id>.name` and `<id>.desc`. Everything lives in `game/localization/en.csv`
  (header `keys,en`; quote values that contain commas). Scenes hold the key as the control's text and
  Godot translates it; code that builds text calls `Tr`/`TranslationServer.Translate`. Developer text
  (logs, content error lines) is not translated: set `AutoTranslateMode` to Disabled on such labels.
  Godot imports the CSV to `localization/en.en.translation` (gitignored); the csv's `.import` file is
  committed. `GameRoot` registers the translation with `TranslationServer` at startup; it is
  deliberately not listed under `[internationalization]` in `project.godot`, because a fresh checkout's first
  import reads that setting before the file exists and logs errors (failing the CI smoke run).
- **Enforced** (#113):
  - `TranslationKeysTests` (repo rules, `dotnet test`): every scene `text`, `tooltip_text` and `placeholder_text` is
    empty or an existing key, unless the node has auto-translate disabled (developer text); code never assigns a
    display-text literal (non-empty, not a key, or interpolated) to `Text`, `TooltipText` or `PlaceholderText` (a
    line-based check: `+=`, `?:` and `string.Format` aren't seen); every `"ui.…"` key literal in code exists;
    scene strings may span lines and auto-translate is inherited from parent nodes; `en.csv`
    keys are well formed, unique and non-empty, and none is unused (used means a scene, code or a content item's
    `<id>.name`/`<id>.desc`).
  - At startup and in `--validate-content`: every item of a shown content type (`ContentType.IsShown`: players,
    weapons, enemies; not stats) has `<id>.name` and `<id>.desc` in the English translation. A missing one is an
    error (debug builds refuse to start).

## Setting words and code names *(Decided)*

Details: [0010](decisions/0010-neutral-code-names.md). The design and story docs use the setting's
words; code uses the role name. Content IDs, translations and assets may use the setting's words.

| Setting word (design, story, content) | Code name |
|---|---|
| The Burrow | `Hub` (context, `HubScene`, `features/hub/`) |
| Cheese, cheese wedge | `HealCharge` (`HealCharges`, `HealChargeCount`, `stat.heal_charge_*`; later `Trigger.OnHealChargeUsed`) |
| Cheese buff | `SourceKind.Consumable` |
| Cheese pantry | rest room (`RoomKind.Rest`) |
| Laser pointer, laser dot | `Lure` (`Lure`, `LureAim`, `LurePull`, `stat.lure_*`, `LureTag`, `LureDot`) |
| Mouse knight | player |
| Cats | enemies; individual cats are content (`enemy.alley_cat`) |
| Cheesemonger, blacksmith, tailor, scholar | traders; which ones exist is content |
| Cat claws, cat fur | materials (content) |

## Solution layout *(Decided)*

Details: [0003](decisions/0003-solution-layout.md). Folders are added with the feature that introduces
them; the tree shows where things go, not what exists today.

- `game/project.godot` sets `dotnet/project/assembly_name="Game"` and
  `dotnet/project/solution_directory="res://.."` (editor and IDE integration only).
- Play and export build `game/Game.csproj`, which builds `Game.Domain` through its project reference.
- One solution file, `Game.sln` (never also a `.slnx`; if recreated, `dotnet new sln --format sln`,
  since .NET 10 defaults to `.slnx`). `game/.godot/` is git-ignored.
- File and folder names are lowercase snake_case, except C# files (class name = file name).

```
knight-platformer/
├── Game.sln
├── Directory.Build.props        # nullable, analyzers, warnings as errors, LangVersion
├── BannedSymbols.txt            # banned APIs (see Enforcement)
├── .editorconfig                # dotnet format rules
├── global.json                  # pins the .NET SDK
├── docs/
│   ├── design.md
│   ├── architecture.md
│   ├── recipes/                 # how-to-add-<type>.md, one per content type
│   └── decisions/
├── src/
│   └── Game.Domain/
│       ├── Shared/              # ContentId, StatId, Modifier, StatSheet, Random/, Events/, Config/
│       ├── Content/             # definitions, ContentRegistry, validation
│       ├── Combat/              # Contracts/, Application/ (Encounter), Effects/, Statuses/
│       ├── Run/                 # Contracts/, Application/, Map/, Rewards/, RunEffects/
│       ├── Progression/         # Contracts/, Application/, Leveling/, SkillTree/, Achievements/
│       ├── Hub/                 # Contracts/, Application/, Stash/, Workshop/, Crafting/
│       ├── Story/               # Contracts/, Application/
│       └── Persistence/         # SaveDocument, Migrations/
├── tests/
│   ├── Game.Domain.Tests/       # mirrors src/Game.Domain; Builders/ for test definitions
│   │   └── Persistence/Fixtures/v1/ ...
│   └── Game.Tests/              # Godot-side plain code, files linked in from game/
└── game/                        # Godot project root (res://)
    ├── project.godot
    ├── Game.csproj              # assembly "Game"; references src/Game.Domain
    ├── app/                     # GameRoot, Services, SceneRouter
    ├── adapters/                # ContentLoader, FileSaveStore, GodotClock, vector conversions
    ├── definitions/             # [GlobalClass] Resource classes, one folder per content type
    │   ├── ContentTypes.cs
    │   ├── weapons/  skills/  enemies/  rooms/  maps/  run_effects/  effects/  stats/
    │   └── statuses/  upgrades/  materials/  items/  achievements/  skill_tree/  story/  config/
    ├── content/                 # .tres data only, same folders as definitions/
    │   ├── config/game_config.tres
    │   ├── camera/camera_settings.tres
    │   ├── players/default.tres
    │   ├── weapons/needle_sword.tres
    │   ├── enemies/mad_catter.tres
    │   ├── combat/hit_feedback.tres
    │   ├── sandbox/sandbox_settings.tres   # what the POC test arena spawns (dev only)
    │   └── stats/*.tres
    ├── features/
    │   ├── camera/              # CameraRig (follow, aim lean, shake, presets), CameraRigMath, ScreenShake
    │   ├── combat/              # Hitbox, Hurtbox, HitTracker, AttackArea, Knockback, HitFeedback
    │   ├── player/              # PlayerBody (moves, collides, faces the aim), PlayerMotion, PlayerFacing, PlayerDodge, PlayerWeapon
    │   ├── errors/              # ErrorScreen
    │   ├── dev/                 # DevTools: dev hotkeys and overlay, debug builds only
    │   ├── sandbox/             # SandboxScene, the POC test arena
    │   ├── enemies/             # EnemyBody, enemy.tscn (behaviour: EnemyBrain in the domain)
    │   ├── hud/                 # GameHud, hud.tscn (health, stamina, defeated message)
    │   ├── lure/
    │   ├── rooms/               # RoomScene, room template scenes
    │   ├── map_screen/
    │   ├── hub/
    │   └── menus/
    ├── assets/                  # shared art, audio, fonts
    └── localization/
```

## Testing strategy *(Draft)*

| Layer | Tool | What |
|---|---|---|
| Domain unit tests | xUnit, `dotnet test` | Stat math, damage, statuses, effects on triggers, rewards, crafting, upgrade gates, XP curve, achievements, story conditions. Bulk of the tests. |
| Modifier and effect edge cases | xUnit | Two copies of one source; timed child expiring while the parent stays; mutual thorns terminating; factor flooring; max HP drop and rise; a burn kill raising `OnKill` with correct credit. |
| Determinism | xUnit | Fixed seed → golden map and rewards, also with a shuffled registry insertion order. Invariants over many seeds: branches rejoin, a rest room before the boss, no back-to-back elites, every node reachable. |
| Event bus | xUnit | Snapshot delivery, dispose during delivery, queueing, exception aggregation, drain cap. |
| Save migrations | xUnit + JSON fixtures | Every fixture version migrates to current; contiguous chain; corrupt and newer files; orphans round-trip, restore and merge; oversized documents refused. |
| Architecture | xUnit + NetArchTest | Contracts-only crossings; one autoload in `project.godot`. Banned APIs are caught by the analyzer at build time. |
| Content validation | `godot --headless --path game -- --validate-content` | All real content loads with zero errors; exits non-zero otherwise. POC 1 to 3. |
| Godot-side plain code | xUnit (`tests/Game.Tests`, linked files) | Pure logic in `game/` that creates no engine objects, e.g. plane vector conversion and camera rig math. Files are linked into the test project, which has no reference to the Godot project. |
| Scene tests | GdUnit4 *(Draft, deferred to POC 3, #146)* | Not yet. Until then the headless smoke run in CI and the export smoke run cover scenes. Later a thin layer: binding is enforced, a room can be entered and cleared. |
| Playtests | POC builds | Feel, which tests can't measure. |

- Domain tests use builders (`AWeapon().WithDamage(5).Build()`), never `.tres` files.
- Design numbers in tests come from builders or test config, so tuning content never breaks tests.
- A new content type, effect kind or trigger ships with tests (see the recipe template).

## Patterns and anti-patterns *(Decided)*

Used on purpose:

| Pattern | Where |
|---|---|
| **Type Object** | Definitions vs. runtime instances (`EnemyDefinition` vs. `Combatant`; `RunEffectDefinition` vs. an owned run effect). |
| **Strategy** | AI behaviours, effect handlers (`IEffectHandler` per kind), map generation rules. |
| **State** | Player and enemy state machines. |
| **Observer** | The domain event bus. |
| **Composition** | Node components; effects built from small parts. |
| **Specification** | Conditions for triggered effects, story beats, achievements and map rules, as composable data. |
| **Repository / port** | `ISaveStore`, `IBonusSource`, `IClock`, `ISeedSource`. |
| **Memento** | Save DTO snapshots of aggregates. |

Avoid:

- **God autoloads** (`GameManager`, `GameState`). One `GameRoot` that wires, never one that holds rules.
- **Deep node inheritance** (`Enemy → Melee → EliteMelee`). Use components and data.
- **Godot strings written inline.** Input actions, scene paths and group names are each written once, in one
  constants class per kind (`InputActions`, `Scenes`, `Groups`), and referenced from there (#114). Per-frame
  code uses the cached `StringName` twin (`InputActionNames`).
- **Stringly-typed lookups outside the registry.** Only `ContentRegistry` resolves IDs; code passes
  typed `ContentId<T>`s, and stat IDs the code reads are named constants.
- **Design numbers in code**, including "temporary" ones. Put them in config or content.
- **Allocating in per-frame code** (LINQ, capturing lambdas, new collections per tick). See [Performance](#performance-draft).
- **Rules in nodes.** If a node computes damage, rewards or costs, move it to the domain.
- **Core flow through events.** Death and room clear are use-case calls.
- **Cross-feature Godot signals or `GetNode("../../..")` paths.** Use events or `Bind`.
- **Display text in code or content.** Use translation keys.
- **Story-setting words in code.** Use the role name from [the table](#setting-words-and-code-names-decided).

## Recipe template *(Decided)*

Every content type gets `docs/recipes/how-to-add-<type>.md`, written by the feature that introduces
the type. `<type>` is the singular ID prefix, `<folder>` the plural folder name. Worked example for
run effects: type `run_effect`, folder `run_effects/`, class `RunEffectResource`, ID
`run_effect.ember_edge`, file `game/content/run_effects/ember_edge.tres`.

```markdown
# How to add a <type>

## Add one (content only)
1. Duplicate an existing file in `game/content/<folder>/` (or create a new `<Type>Resource` in the editor).
2. Set `Id` to `<type>.<snake_name>`; name the file `<snake_name>.tres` (lowercase).
3. Fill in the fields (table below). Reference other content by ID, or by picking its file where the
   recipe says so (a player's base stats pick stat files); the registry checks both the same way.
4. Add translation keys `<id>.name` and `<id>.desc` to `game/localization/en.csv`.
5. If it needs to appear somewhere (a pool, a trader, a map), add its ID there: <where>.
6. Run `godot --headless --path game -- --validate-content`. Playtest.

## Fields
| Field | Meaning | Example |

## Remove one
Delete the file and its translation keys. Saves keep references to it as orphans.
Remove references from <pools/maps/traders>; validation lists any you missed.

## Rename an ID
Add an ID-rename step to the next save migration, with a fixture.

## Change the type itself (code)
- Domain record: `src/Game.Domain/Content/<Type>Definition.cs`
- Resource class with `ToDefinition()`: `game/definitions/<folder>/`
- Registration: `game/definitions/ContentTypes.cs`
- Move or rename Resource classes in the Godot editor, or `git mv` the `.cs` and `.cs.uid` together.
  The class name equals the file name.
- Tests to update: <list>
- If saved: DTO change + migration + fixture.
```

Adding a **new content type** (not a new item) needs: the domain record, the Resource class with
`ToDefinition()`, a `ContentTypes.cs` entry, validation rules, domain tests, a recipe from this template,
and a line in `CLAUDE.md`. The same applies to a new effect kind or trigger (handler, Resource subclass,
mapping case, tests).

## Open questions *(Open)*

- **Height:** likely later (stairs, jumps, ledges). Bodies unlock Y; the domain moves to `Vector3` only
  when height matters for a rule, with its own decision record ([0012](decisions/0012-3d-on-a-ground-plane.md)).
- **Mid-run saves:** can the player quit mid-run and resume? If yes, `RunState` (including the player's
  combatant) and RNG stream state get a save section.
- **GdUnit4 placement:** tests inside `game/` vs. a separate test project referencing the Godot project.
  Inside `game/` they would ship in exports unless excluded by the export preset. Deferred to POC 3 (#146).
  Interim: `tests/Game.Tests` covers engine-object-free Godot-side code by linking files in.
- **Content hot reload** during playtests (reload `content/` without restarting): nice for tuning, not
  required for POC 1.
- **Lazy loading:** room and enemy scenes are referenced from content and loaded with it; as content
  grows, load scenes on demand instead.
- **Combat event volume:** per-hit events allocate (events are classes). Measure in the stress test
  (POC 5, #128) and decide whether combat events need a cheaper form ([0011](decisions/0011-performance-guidelines.md)).
