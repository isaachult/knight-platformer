# knight-platformer: architecture

> **Nothing here is set in stone either.** Sections are marked **Decided**, **Draft** or **Open**,
> like [design.md](design.md). Decided means "decided for now": changing it needs a decision record
> in [decisions/](decisions/) that replaces the old one.
>
> **Review status:** everything here, including the Decided sections and records 0002 to 0009, is
> proposed by the architecture lead in PR #104. The owner hasn't accepted it yet.

The goal is one thing above all: **adding, changing or removing content is cheap.** Weapons, skills,
enemies, rooms, maps, run effects, upgrades, achievements and story beats are data. Design numbers
live in data, never in code. Rules live in a plain C# domain that is tested without the engine.

## Principles *(Decided)*

1. **Content is data.** Godot Resources (`[GlobalClass]` C# classes) under `game/content/<type>/`.
   A registry scans the folders: add a file to add content, delete it to remove it.
2. **Stable string IDs** (`weapon.needle_sword`). Saves and content reference IDs; loaders skip unknown IDs.
3. **One modifier pipeline** for every bonus: base value + `Modifier(stat, op, value, source)`,
   removed by source. ([0005](decisions/0005-modifiers-effects-triggers.md))
4. **Effects attached to triggers** (on hit, on kill, on dodge, on room cleared) build run effects,
   items and skill nodes. ([0005](decisions/0005-modifiers-effects-triggers.md))
5. **Composition over inheritance** for nodes: health, hitbox, hurtbox, stats, state machine and AI
   behaviours are components.
6. **Domain events** for cross-context reactions. ([0006](decisions/0006-event-bus.md))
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

## Glossary (ubiquitous language) *(Draft)*

Use these words in code, docs and issues. Code names in `monospace`.

| Term | Meaning |
|---|---|
| **Content** | Any authored data item with an ID: weapon, skill, enemy, room template, map, run effect, upgrade, material, item, achievement, story beat, status effect, stat. |
| **Definition** | The immutable domain record for a content item (`WeaponDefinition`). Type Object for the runtime instance. |
| **Resource** | The Godot-side editor class and `.tres` file a definition is mapped from (`WeaponResource`). |
| **Content ID** | Stable string ID, `<type>.<name>` in snake_case (`enemy.alley_cat`). `ContentId` in code. |
| **Registry** | `ContentRegistry`: all loaded definitions, looked up by typed ID. The only place lookups by ID happen. |
| **Stat** | A number an entity has (`stat.max_health`, `stat.stamina_regen`). `StatId`. |
| **Modifier** | A change to a stat from a source: `Flat`, `PercentAdd` or `PercentMult`. |
| **Modifier source** | Who granted a modifier or effect (`RunEffect run_effect.ember_edge`). Removing a source removes all it granted. |
| **Stat sheet** | Base stats plus modifiers, with computed values. `StatSheet`. |
| **Combatant** | The domain side of any living entity in a fight: stats, health, stamina, statuses, triggered effects. |
| **Trigger** | A moment effects can attach to (`OnHit`, `OnRoomCleared`...). |
| **Effect** | A small rule with data (`ApplyStatus`, `Heal`, `AddModifier`...). |
| **Triggered effect** | An effect attached to a trigger, with an optional condition and chance. |
| **Status effect** | A timed state on a combatant (burning, bleeding, slowed), itself content. |
| **Loadout** | The weapon and two skills chosen before a run. Fixed during the run. |
| **Run** | One attempt from the Burrow to death or victory. `RunState`. |
| **Run seed** | The 64-bit seed a run's map and rewards derive from. |
| **Map** | Content: setting, room pool, generation rules, difficulty, boss. A **run map** (`RunMap`) is one generated instance. |
| **Node (map node)** | One room slot on a run map, with a room kind and a reward type. Not a Godot node: in code it's `MapNode`. |
| **Room kind** | Combat, elite, pantry, trader, boss. |
| **Room template** | A hand-made room scene plus metadata, placed into map nodes. |
| **Reward type / reward** | What a node shows on the map (XP, HP, materials, run effect, item) / what is rolled on arrival. |
| **Run effect** | A temporary bonus earned in a run: modifiers and/or triggered effects. Lost when the run ends. |
| **Haul** | What a run brings home: XP, materials, items, boss kills. Settled when the run ends. |
| **Character** | One save slot: the per-context aggregates below, keyed by slot ID. |
| **Character progress** | Level, XP, skill points, skill tree allocations. `CharacterProgress`. |
| **Stash** | Materials and items owned by the character. |
| **Workshop** | Upgrade levels for weapons, armor and cheese, with milestone gates. |
| **Milestone gate** | An upgrade tier that needs a boss-specific material. |
| **Trader** | A Burrow NPC that offers upgrades, crafting or services (blacksmith, tailor, cheesemonger, scholar). |
| **Story flag / beat** | A named fact in the save (`flag.met_scholar`) / content that sets flags and unlocks dialogue when its condition holds. |
| **Config** | `GameConfig`: global tunables (stamina costs, i-frame length, map size ranges...). |

## Bounded contexts *(Decided)*

Details and alternatives: [0002](decisions/0002-bounded-contexts.md).

| Context | Owns | Aggregates / key types | Publishes (examples) |
|---|---|---|---|
| **Shared kernel** | IDs, stats, modifiers, RNG, event bus, config, `IClock`, `IGameLog` | `ContentId`, `StatId`, `Modifier`, `StatSheet`, `Rng`, `IEventBus` | none |
| **Content** | Definitions, registry, validation | `ContentRegistry`, `*Definition` | none |
| **Combat** | Damage, health, stamina, statuses, cooldowns, effects on triggers | `Combatant` | `DamageDealt`, `EnemyKilled`, `PlayerDied`, `StatusApplied`, `SpawnRequested` |
| **Run** | Map generation, position, rewards, run effects, cheese, haul | `RunState`, `RunMap`, `MapGenerator`, `RewardRoller`, `RunEffectPool` | `RunStarted`, `RoomEntered`, `RoomCleared`, `RewardTaken`, `RunEffectGained`, `BossDefeated`, `RunEnded` |
| **Progression** | XP, level, skill tree, achievements | `CharacterProgress`, `AchievementLedger` | `LevelGained`, `SkillNodeUnlocked`, `AchievementUnlocked` |
| **Burrow** | Materials, items, traders, crafting, upgrades, milestone gates | `Stash`, `Workshop` | `MaterialsBanked`, `UpgradePurchased`, `ItemCrafted` |
| **Story** | Flags, beats, conditions | `StoryState` | `StoryFlagSet`, `StoryBeatReached` |
| **Persistence** | Save documents, versions, migrations | `SaveDocument`, `ISaveMigration`, `ISaveStore` (port) | `CharacterSaved` |
| **Presentation** (Godot) | Scenes, nodes, input, physics, animation, UI, audio | not domain | none (uses Godot signals locally) |

### Context map

```mermaid
flowchart LR
    subgraph Domain["Game.Domain (no Godot)"]
        SK["Shared kernel<br/>IDs, stats, modifiers, RNG, bus"]
        CT["Content<br/>registry, definitions"]
        CB["Combat"]
        RN["Run"]
        PG["Progression<br/>+ achievements"]
        BW["Burrow"]
        ST["Story"]
        PS["Persistence"]
    end
    PR["Presentation<br/>(Godot project)"]

    CT -->|definitions| CB
    CT -->|definitions| RN
    CT -->|definitions| PG
    CT -->|definitions| BW
    CT -->|definitions| ST

    PG -.->|"IModifierSource (port)"| CB
    BW -.->|"IModifierSource (port)"| CB
    RN -.->|"IModifierSource (port)"| CB

    CB ==>|"events: EnemyKilled, PlayerDied"| RN
    RN ==>|"RunEnded via SettleRun use case"| PG
    RN ==>|"RunEnded via SettleRun use case"| BW
    RN ==>|"events: BossDefeated, RunEnded"| ST
    CB ==>|events| PG
    RN ==>|events| PG
    PG -.->|"IPayment (port, respec)"| BW

    PS -->|snapshots| PG
    PS -->|snapshots| BW
    PS -->|snapshots| ST

    PR -->|"use cases, Tick()"| Domain
    Domain ==>|"events (HUD, audio, spawns)"| PR
```

Arrow styles: solid = depends on / reads; dotted = port implemented by the source and consumed by the
target; thick = domain events or an orchestrating use case. Every context also depends on the shared kernel
(not drawn).

### Crossing rules

- **Events** for reactions that may be added or removed freely: achievements, story, HUD, audio, spawns.
- **Ports** (interface owned by the consumer, implemented by the provider) for data or operations:
  `IModifierSource` (Combat), `IPayment` (Progression respec, implemented by Burrow's `Stash`),
  `ISaveStore` (Persistence, implemented in Godot), `IClock`.
- **Use cases** for multi-context changes that must land together and be saved: `StartRun`,
  `SettleRun` (bank the haul: XP to Progression, materials and items to Burrow, then save),
  `PurchaseUpgrade`, `UnlockSkillNode`.
- A context references another only through its `Contracts` namespace. An architecture test checks it.

### Who owns the player's numbers

The player's `Combatant` is built at room entry by `CombatantFactory` from: the weapon and skill
definitions, `GameConfig` base stats, and every registered `IModifierSource` (skill tree, achievements,
upgrades, items, run effects, cheese buffs). Current HP and cheese live in `RunState` between rooms;
the room hands them to the combatant on entry and reads them back on exit. Enemies are built from
`EnemyDefinition` plus map difficulty modifiers.

## The domain / Godot boundary *(Decided)*

Details and alternatives: [0004](decisions/0004-domain-godot-boundary.md).

### Responsibilities

| Godot (presentation) | Domain |
|---|---|
| Movement, physics, collision, hit detection (Area2D) | Damage resolution, health, stamina, statuses |
| Animation, VFX, camera, audio | Stats, modifiers, effects, triggers, cooldowns |
| Input (keyboard+mouse, controller), aim assist | Map generation, rewards, run effects, cheese |
| AI steering and perception, laser dot chasing | XP, skill tree, achievements, upgrades, crafting |
| Spawning scenes, room scenes, UI screens | Story flags and beats, saves and migrations |
| Translation lookup (`Tr()`) | Translation **keys** only, never display text |

The flow inside a fight: a `Hitbox` overlaps a `Hurtbox` (physics) → the owning `CombatantNode` calls
`combatant.ReceiveHit(hit)` (domain) → the domain resolves damage, raises `OnHit`/`OnDamaged` triggers,
runs effects and records events → the use case publishes them → HUD, audio and spawners react.
Movement speed, dodge length and similar values are read from the combatant's `StatSheet`, so
modifiers apply to them too.

### Content mapping

```
game/content/weapons/needle_sword.tres      (data, edited in Godot)
        │ ResourceLoader
        ▼
WeaponResource : Resource  [GlobalClass]    (game/definitions/weapons/)
        │ WeaponMapper
        ├──► WeaponDefinition (record)  ──► ContentRegistry (domain)
        └──► scene, sprite, sounds      ──► PresentationCatalog (Godot), same ContentId
```

- `ContentLoader` lists each `res://content/<type>/` folder with `ResourceLoader.ListDirectory`, maps
  every file, then runs registry validation (duplicate IDs, dangling references, unknown stats,
  missing translation keys). Debug builds refuse to start on errors; release builds log and skip the item.
- One table (`game/definitions/ContentTypes.cs`) lists each content type: folder, Resource class, mapper.
- Polymorphic content (effects, conditions, generation rules) uses Resource subclasses mapped to
  polymorphic domain records with a `switch` in the mapper.

### Time, randomness, math

- **Time:** domain objects expose `Tick(float deltaSeconds)`, called from `_PhysicsProcess`. No clocks
  in the domain; timestamps come from `IClock`.
- **Randomness:** seeded streams owned by the domain, keyed by purpose and map node
  ([0008](decisions/0008-seeded-rng-streams.md)). Godot RNG only for cosmetics.
- **Math:** `System.Numerics.Vector2` in the domain; `ToGodot()`/`ToNumerics()` in `game/adapters/`.
  Map generation uses integer grid coordinates.

## Modifiers, effects and triggers *(Decided)*

Details: [0005](decisions/0005-modifiers-effects-triggers.md).

- `StatSheet` value = `(base + ΣFlat) × (1 + ΣPercentAdd) × Π(1 + PercentMult)`, clamped by the stat definition.
- Every modifier and triggered effect carries a `ModifierSource`; `RemoveBySource` undoes a source completely.
- Examples from the design, all pure content:

| Run effect | Built from |
|---|---|
| Fire damage on hit | `OnHit → ApplyStatus(status.burning)` |
| Heal after each cleared room | `OnRoomCleared → Heal(amount)` |
| Faster stamina regen | `Modifier(stat.stamina_regen, PercentAdd, 0.25)` |
| More crafting materials | `Modifier(stat.material_find, PercentAdd, 0.2)`, read by `RewardRoller` |
| Shockwave on last combo hit | `OnHit [condition: combo_finisher] → RequestSpawn(effect.shockwave)` |

Rarity, stacking limits and "filtered to fit your loadout" are rules in Run's `RunEffectPool`,
driven by tags on the definitions.

## Domain events and the bus *(Decided)*

Details: [0006](decisions/0006-event-bus.md).

- Events are past-tense `sealed record`s with IDs and plain values, in each context's `Contracts`.
- Aggregates **record** events; use cases **publish** them through `IEventBus` after the change.
- The bus is synchronous, main-thread, FIFO; events raised during handling are queued.
- Nodes subscribe in `_EnterTree`/`_Ready` and dispose in `_ExitTree` through a `Subscriptions` helper.
- Godot signals only inside a scene (child component → owner).

## Wiring: the composition root *(Decided)*

Details: [0007](decisions/0007-composition-root.md).

- `GameRoot` is the **only autoload**. It builds config, registry, bus, clock, save store, use cases
  and modifier sources by hand into an immutable `Services` record.
- Only scene roots (`RoomScene`, `MapScreen`, `BurrowScene`, `HudRoot`, menus) read `GameRoot.Services`.
  They hand dependencies down with `Bind(...)`. Leaf components never touch `GameRoot`.
- Audio, music and scene switching are children of `GameRoot`. A new autoload needs a decision record.

## Nodes and components *(Draft)*

- Entities are a thin scene root plus components: `CombatantNode` (owns the domain `Combatant`),
  `Hitbox`, `Hurtbox`, `Mover`, `StateMachine`, `AiBrain` with pluggable behaviours, `LaserLure`
  (makes a cat react to the dot).
- **State** pattern for player and enemy states: plain C# state classes owned by a `StateMachine`
  node (idle, move, attack, dodge, stagger, eat cheese). States read stats from the combatant.
- **Strategy** for AI behaviours (chase, keep distance, circle, follow laser dot): `[GlobalClass]`
  Resources referenced by the enemy definition, so new enemies mix existing behaviours as data.
- No inheritance deeper than `Node2D → OurComponent`. Shared behaviour goes into a component, not a base class.

## Saves *(Decided)*

Details: [0009](decisions/0009-save-format-and-migrations.md).

- One JSON file per slot in `user://saves/`, `schemaVersion` at the top, one section per context.
- Contexts map aggregates to DTO snapshots; Persistence assembles the document.
- Migrations transform raw `JsonObject`, one step per version. Fixtures per version, never edited.
- Unknown content IDs are skipped and logged. ID renames are migrations.
- Save points: after `SettleRun`, after each Burrow transaction, on quit.

## Text and localization *(Draft)*

- Domain and content hold translation **keys**, never display text. Default keys derive from the ID:
  `weapon.needle_sword.name`, `weapon.needle_sword.desc`. A Resource may override the key.
- Translations in `game/localization/*.csv` (Godot's CSV translation import). English first.
- Content validation fails on keys missing from the default language.

## Solution layout *(Decided)*

Details: [0003](decisions/0003-solution-layout.md). Folder contents are filled in by #15 and later features.

```
knight-platformer/
├── Game.sln
├── Directory.Build.props        # nullable, analyzers, warnings as errors, LangVersion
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
│       ├── Combat/              # Contracts/, Application/, Effects/, Statuses/
│       ├── Run/                 # Contracts/, Application/, Map/, Rewards/, RunEffects/
│       ├── Progression/         # Contracts/, Application/, Leveling/, SkillTree/, Achievements/
│       ├── Burrow/              # Contracts/, Application/, Stash/, Workshop/, Crafting/
│       ├── Story/               # Contracts/, Application/
│       └── Persistence/         # SaveDocument, Migrations/
├── tests/
│   └── Game.Domain.Tests/       # mirrors src/Game.Domain; Builders/ for test definitions
│       └── Persistence/Fixtures/v1/ ...
└── game/                        # Godot project root
    ├── project.godot
    ├── Game.csproj              # assembly "Game"; references src/Game.Domain
    ├── app/                     # GameRoot, Services, SceneRouter
    ├── adapters/                # ContentLoader, FileSaveStore, GodotClock, vector conversions
    ├── definitions/             # [GlobalClass] Resource classes + mappers, one folder per type
    │   ├── ContentTypes.cs
    │   ├── weapons/  skills/  enemies/  rooms/  maps/  run_effects/  effects/
    │   └── statuses/  upgrades/  materials/  items/  achievements/  story/  config/
    ├── content/                 # .tres data only, same folders as definitions/
    │   └── config/game_config.tres
    ├── features/
    │   ├── combat/              # CombatantNode, Hitbox, Hurtbox, StateMachine
    │   ├── player/
    │   ├── enemies/             # AiBrain, behaviours, enemy scenes
    │   ├── laser_pointer/
    │   ├── rooms/               # RoomScene, room template scenes
    │   ├── map_screen/
    │   ├── burrow/
    │   ├── hud/
    │   └── menus/
    ├── assets/                  # shared art, audio, fonts
    ├── localization/
    └── tests/                   # GdUnit4 scene and content tests
```

## Testing strategy *(Draft)*

| Layer | Tool | What |
|---|---|---|
| Domain unit tests | xUnit, `dotnet test` | Stat math, damage, statuses, effects on triggers, rewards, crafting, upgrade gates, XP curve, achievements, story conditions. Bulk of the tests. |
| Determinism | xUnit | Fixed seed → golden map and rewards (snapshot). Invariants over many seeds: branches rejoin, a pantry before the boss, no back-to-back elites, every node reachable. |
| Save migrations | xUnit + JSON fixtures | Every fixture version loads and migrates to the current schema; round-trip of current saves. |
| Architecture | xUnit (reflection or NetArchTest) | Contexts reference each other only through `Contracts`; no `System.Random`, no `DateTime.Now` in the domain. |
| Content validation | GdUnit4 (in Godot) | Load all real content through `ContentLoader`; zero validation errors; every translation key exists. |
| Scene tests | GdUnit4 | A thin layer: components wire up, `Bind` is enforced, subscriptions are disposed on free, a room can be entered and cleared with a fake combatant. |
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
| **Repository / port** | `ISaveStore`, `IModifierSource`, `IPayment`, `IClock`. |
| **Memento** | Save DTO snapshots of aggregates. |

Avoid:

- **God autoloads** (`GameManager`, `GameState`). One `GameRoot` that wires, never one that holds rules.
- **Deep node inheritance** (`Enemy → Cat → EliteCat`). Use components and data.
- **Stringly-typed lookups outside the registry.** Only `ContentRegistry` resolves IDs; code passes
  typed `ContentId`s, and stat IDs the code reads are named constants.
- **Design numbers in code**, including "temporary" ones. Put them in config or content.
- **Rules in nodes.** If a node computes damage, rewards or costs, move it to the domain.
- **Cross-feature Godot signals or `GetNode("../../..")` paths.** Use events or `Bind`.
- **Display text in code or content.** Use translation keys.

## Recipe template *(Decided)*

Every content type gets `docs/recipes/how-to-add-<type>.md`, written by the feature that introduces
the type, in this shape:

```markdown
# How to add a <type>

## Add one (content only)
1. Duplicate an existing file in `game/content/<type>/` (or create a new `<Type>Resource` in the editor).
2. Set `Id` to `<type>.<snake_name>`; keep the file name equal to the last part of the ID.
3. Fill in the fields (table below). Reference other content by ID only.
4. Add translation keys `<id>.name` and `<id>.desc` to `game/localization/en.csv`.
5. If it needs to appear somewhere (a pool, a trader, a map), add its ID there: <where>.
6. Run the content validation test. Playtest.

## Fields
| Field | Meaning | Example |

## Remove one
Delete the file and its translation keys. Saves that reference it skip it on load.
Remove references from <pools/maps/traders>; validation lists any you missed.

## Rename an ID
Add an ID-rename step to the next save migration, with a fixture.

## Change the type itself (code)
- Domain record: `src/Game.Domain/Content/<Type>Definition.cs`
- Resource and mapper: `game/definitions/<type>/`
- Registration: `game/definitions/ContentTypes.cs`
- Tests to update: <list>
- If saved: DTO change + migration + fixture.
```

Adding a **new content type** (not a new item) needs: the domain record, the Resource class and
mapper, a `ContentTypes.cs` entry, validation rules, domain tests, a recipe from this template, and a
line in `CLAUDE.md`. The same applies to a new effect kind or trigger (handler, Resource subclass,
mapper case, tests).

## Open questions *(Open)*

- **Mid-run saves:** can the player quit mid-run and resume? If yes, `RunState` and RNG stream state
  get a save section (possible, not designed yet).
- **Architecture test tooling:** NetArchTest (or a maintained fork) vs. a small reflection helper. Decide in #15.
- **GdUnit4 placement:** tests inside `game/` vs. a separate test project referencing the Godot project. Decide in #15.
- **Content hot reload** during playtests (reload `content/` without restarting): nice for tuning, not
  required for POC 1.
- **Removed content in saves:** we drop unknown IDs on load. If that loses progress during development,
  consider keeping unknown entries in an `orphans` section.
- **Combat event volume:** per-hit events are fine on paper; confirm in POC 1 with profiling.
