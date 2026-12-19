# knight-platformer: design

A pixel-art action roguelite. A knight fights and platforms through runs of hand-made rooms,
getting stronger within each run and, permanently, across runs. Dying is part of the progress:
the player isn't expected to win the first run, but to build up over many runs until they can.

Target: Windows desktop. Input: keyboard+mouse and controller, both first-class.

## Pillars

1. **Movement and combat feel good first.** Everything else is built on them.
2. **Every run plays differently.** Variety comes from abilities and upgrades chosen during the run.
3. **Every run moves you forward.** Something is kept even from a failed run.

## Run structure

- A successful run takes **about an hour**.
- **Three acts**, each with its own rooms and enemies, each ending in a **boss**.
- A **fourth, final boss** is unlocked after enough story progression across runs.
- Rooms are **hand-made**, combined in random order from a run seed. The same seed gives the
  same run (reproducible bugs, testable generation).
- Between runs the player returns to a **hub**, where permanent progress is spent and the story advances.

## Combat

- **Few, deliberate swings**: a short sword combo (2-3 hits) with commitment, not fast button-mashing.
- **Abilities that each do something different** (for example a dash strike, a projectile, a
  defensive move) are the main source of variety. They're defined as data, so adding one is mostly
  writing a resource, not new code.
- Enemies telegraph attacks with readable wind-ups.

## Progression

| | Within a run | Across runs |
|---|---|---|
| What | Upgrade choices after rooms (pick 1 of 3): new abilities, ability modifiers, stat boosts | Currency kept after death, spent in the hub |
| Kept after death? | No | Yes |
| Purpose | Replayability: each run builds differently | Long-term growth: you eventually become strong enough |

Across-run progress leans on **unlocks** (new abilities and upgrades added to the pool, starting
options) more than raw permanent stats. Stats alone make the game easier but not more varied.
Story flags are kept in the save too.

## Technical foundations

- **Godot 4.8, GDScript.**
- **Pixel art at 480×270**, viewport stretch with integer scaling and nearest-neighbour filtering:
  exactly 4× at 1080p and 8× at 4K, with thin black bars at 1440p.
- **Input map actions** bound for both keyboard+mouse and controller from the start.
- **Data-driven content:** stats, abilities, upgrades and enemies are Godot resources.
- **Reusable components:** health, hitbox and hurtbox, shared by the knight and enemies.
- **State machine** for the knight (and enemies), so attack, hurt and ability states fit cleanly.
- **Seeded randomness** for everything run-related.
- **Versioned save file** in `user://`.
- **Headless tests** for game logic (damage, stats, upgrades, generation, saves). How it feels is
  checked by playtesting.
- **Placeholder art** (simple shapes) until an art source is chosen.

## Milestones

| # | Milestone | Issue |
|---|---|---|
| 0 | Project setup | #1 |
| 1 | Movement | #3 |
| 2 | Combat core | #4 |
| 3 | Abilities | #5 |
| 4 | Run loop (one act) | #6 |
| 5 | Progression within a run | #7 |
| 6 | Progression across runs | #8 |
| 7 | Acts and bosses | #9 |
| 8 | Content, art, sound and Windows build | #10 |

## Open questions

- Abilities: cooldowns, a resource (mana/stamina), or both? (#5)
- Does the mouse aim abilities, or do they follow the knight's facing? (#5)
- Art source: drawn by the owner, asset packs, or commissioned? (#10)
- Story: setting, characters, and how it's told in the hub. (#9)
