# 0010: Neutral code names; the setting lives in content

- Status: proposed (2026-12-20); owner asked for it in #111, pending owner review of the PR
- Issue: #111

## Context

The game's setting (a mouse knight, cats, cheese, the Burrow) was leaking into code: a bounded context
named `Burrow`, `GameConfig.CheeseSlotCount`, `SourceKind.Cheese`, a `LaserLure` component, a
`laser_pointer/` feature folder. The owner wants to be able to replace the whole setting (different
creatures, a different hub, a different healing item) by changing only assets, content and display
names, and never be stuck with a name that is hard-coded in many places.

## Decision

- **Code uses role names.** Types, members, namespaces, bounded contexts, events, triggers, enums,
  config keys, scene node names and feature folders name what a thing *does* (`Hub`, `HealCharge`,
  `Lure`, `RoomKind.Rest`, player, enemy), never the setting's word for it.
- **The setting lives in content, translations, assets and the design and story docs.** Content IDs
  (`enemy.alley_cat`, `material.cat_claw`) are content and may use setting words; a new setting brings
  its own content set.
- **Display names come from one place.** Every name the player sees is a translation key (`<id>.name`,
  or a fixed key like `hub.name`) with its text in `game/localization/en.csv`.
- **A mechanic that comes from the theme gets a neutral name for what it does.** The laser pointer is
  a `Lure`: enemies with a lure behaviour are drawn to it. A new setting gives it a new reason to exist
  (a decoy, a flare); the rules don't change.
- The mapping from setting words to code names is the table in
  [architecture.md](../architecture.md#setting-words-and-code-names-decided). Add a row when a new
  setting word gets a code counterpart.

## Consequences

- A reskin is: new art and audio, new content files, new translations, a rewritten design and story
  doc. No code, save format or scene structure change.
- Docs have two vocabularies. The design doc says "cheese"; code says `HealCharge`. The table keeps
  them connected, and the review checklist checks new code for setting words.
- Renames done for this decision: `CheeseSlotCount` → `HealChargeCount` (#109), `SourceKind.Cheese` →
  `SourceKind.Consumable` (value 7 kept, #110), the `Burrow` context → `Hub`, `OnCheeseEaten` →
  `OnHealChargeUsed`, `LaserLure` → `LureTarget`, the placeholder `Knight` node → `Player`.
- Nothing is saved yet, so no migration is needed. From now on, what saves store must not depend on
  code names at all (#112).

## Alternatives considered

- **Setting words in code (ubiquitous language with the design doc):** one vocabulary everywhere and
  easier to read alongside the design, but a reskin would touch code, saves and scenes. Rejected by the
  owner.
- **Neutral names everywhere, including content IDs:** content is setting-specific by nature; neutral
  IDs (`enemy.melee_01`) would make content hard to work with and buy nothing, since a reskin replaces
  the content anyway.
