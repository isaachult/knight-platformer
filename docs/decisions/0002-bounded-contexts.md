# 0002: Bounded contexts and aggregates

- Status: proposed (architecture lead, 2026-12-19); pending owner review in PR #104
- Issue: #14

## Context

The design ([design.md](../design.md)) covers real-time combat, a branching run map, run effects, permanent
progression, a hub economy, story and saves. Without boundaries, every feature ends up reaching
into one big "player data" object, and adding or removing content means touching many places.
The owner knows DDD well and wants concrete boundaries, not a lecture.

## Decision

`Game.Domain` is split into contexts, one top-level namespace and folder each: Shared kernel,
Content, Combat, Run, Progression (with achievements), Burrow, Story and Persistence. Presentation
(the Godot project) sits outside the domain and depends on all of it. The single source for what
each context owns, its aggregates and its events is the table in
[architecture.md](../architecture.md#bounded-contexts-decided). Combat, Run, Content and the shared
kernel are decided; Progression, Burrow, Story and Persistence are **Draft** until their POCs.

Choices this record makes:

- **No single `CharacterProfile` aggregate.** A character is a save slot ID plus one aggregate per
  context (`CharacterProgress`, `AchievementLedger`, `Stash`, `Workshop`, `StoryState`). Persistence
  assembles them into one save document.
- **The player's `Combatant` belongs to the run.** `StartRun` creates it, `RunState.Player` owns it until
  `RunEnded`, and rooms attach to it instead of rebuilding it. Run holds it as
  `Combat.Contracts.ICombatant` (`Raise`, `Stats`, `AddGrant`, `RemoveBySource`, `DequeueEvents`). The
  `Combatant` class stays in Combat's model; only Combat constructs it, through a `CombatantFactory`
  exposed in `Contracts`. `Trigger` lives in `Combat.Contracts`. Combat never depends on Run.
- **Crossings:**
  - **Domain events** for reactions that can be added or removed freely (achievements, story, HUD,
    audio). See [0006](0006-event-bus.md).
  - **Small ports** owned by the consuming context: Combat owns `IBonusSource`, which Progression and
    Burrow implement so the player's combatant collects every permanent bonus.
  - **Explicit use cases** for the core flow and for changes that must land together and be saved:
    `StartRun`, `ClearRoom`, `EndRun`, `SettleRun` (give XP, bank materials and items; Story reacts to
    the resulting events), `PurchaseUpgrade`. Death ending the run and the last enemy clearing the room
    are use-case calls from `RoomScene`, not event subscriptions.
- One assembly. A context references another only through its `Contracts` namespace (events, ports,
  interfaces such as `ICombatant`, factories); NetArchTest enforces it, so Run referencing the
  `Combatant` class fails the test.

## Consequences

- Adding a feature usually touches one context plus presentation.
- One assembly keeps the build simple; the price is that `internal` doesn't separate contexts, so
  the architecture test is the real guard.
- Achievements and story live off events, so new achievements and beats are pure content.
- Splitting a context into its own assembly later is possible because the dependencies are already clean.

## Rejected

- **One `CharacterProfile` aggregate for everything persistent:** a god object that every feature edits.
- **Rebuilding the player's combatant per room:** HP, stamina, cheese and timed effects would need
  copying in and out on every room change, and run effects would apply late.
- **Core flow through events** (Run subscribing to `PlayerDied`): the most important sequence in the
  game would be invisible in the code.
- **One assembly per context now:** more projects and references than an early game needs.
- **Achievements as their own context:** they are a small rule set over events plus a few modifiers;
  Progression already owns permanent bonuses from levels and the skill tree.
- **A separate Application project:** use cases live in each context's `Application` folder; a
  second assembly adds ceremony without a real dependency benefit here.
