# 0002: Bounded contexts and aggregates

- Status: proposed (architecture lead, 2026-12-19); pending owner review in PR #104
- Issue: #14

## Context

The design ([design.md](../design.md)) covers real-time combat, a branching run map, run effects, permanent
progression, a hub economy, story and saves. Without boundaries, every feature ends up reaching
into one big "player data" object, and adding or removing content means touching many places.
The owner knows DDD well and wants concrete boundaries, not a lecture.

## Decision

`Game.Domain` is split into these contexts, one top-level namespace and folder each:

| Context | Owns | Aggregates / key types |
|---|---|---|
| **Shared kernel** | Content IDs, stats and modifiers, RNG, event bus contracts, config | `ContentId`, `StatId`, `Modifier`, `StatSheet`, `Rng`, `IDomainEvent` |
| **Content** | Definition records, the registry, cross-reference validation | `ContentRegistry`, `*Definition` records |
| **Combat** | Rules of a fight: damage, health, stamina, status effects, cooldowns, effects on triggers | `Combatant` (one per living entity, transient) |
| **Run** | One run: map generation, current position, rewards, run effects, cheese, the haul | `RunState`, `RunMap` (value object), `MapGenerator`, `RewardRoller` |
| **Progression** | XP, level, skill points, skill tree, achievements | `CharacterProgress`, `AchievementLedger` |
| **Burrow** | Materials, items, traders, crafting, upgrade tiers and boss milestone gates | `Stash`, `Workshop` (upgrade levels) |
| **Story** | Story flags, beats and their conditions | `StoryState` |
| **Persistence** | Save documents, schema versions, migrations, the save store port | `SaveDocument`, `ISaveMigration`, `ISaveStore` |

Presentation (the Godot project) is outside the domain and depends on all of it.

There is **no single `CharacterProfile` aggregate.** A character is a save slot ID plus one aggregate
per context (`CharacterProgress`, `AchievementLedger`, `Stash`, `Workshop`, `StoryState`).
Persistence assembles them into one save document. This keeps each aggregate small and lets a
context change its state without touching the others.

Crossings between contexts:

- **Domain events** for reactions (achievements, story flags, HUD, audio). See [0006](0006-event-bus.md).
- **Small ports** (interfaces owned by the consuming context) where a context needs data or an
  operation from another. Example: Combat owns `IModifierSource`; Progression, Burrow and Run
  implement it so the player's `StatSheet` collects every bonus.
- **Explicit use cases** for multi-context changes that must land together and be saved, such as
  settling a finished run (`SettleRun`: give XP, bank materials, set flags, then save).

A context references another context only through its `Contracts` namespace (events, ports,
read models). An architecture test enforces this.

## Consequences

- Adding a feature usually touches one context plus presentation.
- One assembly keeps the build simple; the price is that `internal` doesn't separate contexts, so
  the architecture test is the real guard.
- Achievements and story live off events, so new achievements and beats are pure content.
- Splitting a context into its own assembly later is possible because the dependencies are already clean.

## Rejected

- **One `CharacterProfile` aggregate for everything persistent:** a god object that every feature edits.
- **One assembly per context now:** more projects and references than an early game needs.
- **Achievements as their own context:** they are a small rule set over events plus a few modifiers;
  Progression already owns permanent bonuses from levels and the skill tree.
- **A separate Application project:** use cases live in each context's `Application` folder; a
  second assembly adds ceremony without a real dependency benefit here.
