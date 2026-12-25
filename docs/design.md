# knight-platformer: design

> **Nothing here is set in stone.** This is our current thinking, and changing it is normal.
> Each section is marked **Decided**, **Draft** or **Open**. Bigger changes get a decision record
> in `docs/decisions/` that says what changed and why. The repo is still called
> `knight-platformer` even though the game is no longer a platformer (it started as one).

A top-down, room-based action roguelite. You play a **mouse knight** fighting through a world
where the **cats** rule, armed with a weapon, two skills and a **laser pointer**. You get stronger
during each run and, permanently, across runs: you aren't expected to win the first run, but to
build up until you can.

- Target: Windows desktop. Input: keyboard+mouse and controller, both first-class. *(Decided)*
- Godot 4.8 (.NET build) with **C#** on .NET 10; game rules in a plain C# library with no Godot
  dependency. *(Decided: [decision record 0001](decisions/0001-csharp-instead-of-gdscript.md), #102)*
- 3D graphics with a fixed top-down camera; gameplay on a flat ground plane for now, height likely
  later. *(Decided: [decision record 0012](decisions/0012-3d-on-a-ground-plane.md), #132)*
- Higher resolution than pixel art. Art style *(Draft, #130)*: **stylized painterly 3D with cel
  shading**. Hand-painted textures, stepped lighting with a rim light, inked outlines, bold
  silhouettes and a limited palette per area. Characters and attack telegraphs always read clearly
  against the floor.
- Placeholder art (simple 3D shapes) until an art source is chosen. *(Decided)*

## Pillars *(Draft)*

1. **Fighting feels good.** Everything else is built on it.
2. **Every run plays differently**, through the path you take and the run effects you pick.
3. **Every run moves you forward.** Something is kept even from a failed run.
4. **Mouse vs cat** is the identity: the laser pointer, cat materials, cat bosses.

## Core loop *(Draft)*

The Burrow (hub) → choose a loadout (1 weapon + 2 skills) → move through rooms on the map (enter,
clear, take the reward, pick the next room) → die or beat the boss → back to the Burrow with what
you kept → spend it on crafting, the skill tree and upgrades → next run.

## Combat *(Draft)*

- **Top-down, twin-stick style.** 8-direction movement; aim with the mouse cursor or the right stick
  (light aim assist on controller).
- **Stamina** pays for the dodge roll (with brief invulnerability) and the heavy attack; light attacks are
  free. Skills run on cooldowns, not stamina, and there is no sprint. Running out has no extra penalty: you
  just can't dodge or heavy-attack until it refills (a short delay, then a steady regen). *(Decided: #42;
  the costs and regen are content numbers, Draft)*
- **Weapon:** a short, deliberate combo plus a heavy attack. First weapon: a sewing-needle sword.
- **Two skills/spells**, chosen before the run, on cooldowns. Each does something clearly different
  (for example a dash strike, a projectile, a defensive move). Unlocked in the skill tree.
- **Laser pointer**, which every knight has: cat enemies fixate on the dot and chase it. It pulls cats
  apart, lures them into hazards and breaks boss patterns. The skill tree adds modifiers.
  - **Hold to shine.** While the button is held, the dot sits where you aim (the cursor's ground point,
    or along the right stick), up to a maximum range from the knight, and follows your aim. *(Decided: #41)*
  - **A battery meter** drains while shining and refills after a short pause once you let go. An empty
    meter switches the laser off until it has refilled partway, so it can't be held forever. *(Decided: #41)*
  - **Cats** within a radius of the dot stop attacking and chase it; when the dot goes out they are
    briefly distracted before going back to the knight. **Non-cats ignore it.** *(Decided: #41)*
  - Starting numbers *(Draft, in data)*: range 10 m, chase radius 6 m, about 4 s of battery, refill after
    1 s at about 0.5 of the meter per second, restart at 25 %, 0.5 s distracted.
  - **Bosses:** decided per boss when the first one is built. *(Open)*
  - Skill-tree ideas *(Draft)*: a bigger battery, a wider chase radius, a dot that also slows cats,
    cats that bump into each other while chasing, a short burst that stuns cats when the laser starts.
- **Cheese instead of potions:** a few wedges per run; eating takes a moment and can be interrupted.
  Upgraded at the cheesemonger.

## The map, rooms and rewards *(Draft)*

- **Between rooms you see a map**: a branching network of rooms from the start to the boss. After
  clearing a room you choose one of the connected rooms.
- **Half-deterministic rewards:** each room on the map shows its *reward type*. The exact reward
  (which material, which 3 run effects) is rolled when you arrive. You plan a route without knowing
  everything.
- Maps are generated from a hidden run seed (used for tests and bug reports, never shown to players) following rules: branches rejoin,
  at least one pantry before the boss, no back-to-back elites... Rooms are hand-made templates
  placed into the map.
- **Reward types:** XP, HP (heal or cheese refill), crafting materials, run effects, and rarely a
  full item drop.
- **Special rooms:** elite (harder, better reward), cheese pantry (rest), trader, boss.
- **Maps are content, and each map is its own place.** A map definition holds its setting, rooms,
  enemies, generation rules, difficulty and boss. Maps can look and play completely differently:
  a different setting, enemies and mood each time. We start with **one map** ending in one boss.
  More maps come later to carry the story and to scale difficulty. The setting of each map is
  decided when we build it. *(Open: first map's setting)*
- One map per act, about 8 to 12 rooms, three acts in about an hour. *(Open: #61, #86)*

## Run effects: in-run power *(Draft)*

The loadout is fixed when you enter, but during the run you earn **run effects**: temporary bonuses
that last until the run ends. A run-effect reward offers 1 of 3.

- **Weapon:** fire damage on hit, bleed, extra knockback, a shockwave on the last combo hit.
- **Sustain:** heal after each cleared room, stronger cheese.
- **Stamina:** faster regen, cheaper dodges.
- **Economy:** more crafting materials, better item-drop odds.
- **Skills and laser pointer:** shorter cooldowns, extra effects for equipped skills.

Effects have rarities, can stack and combine, and are filtered to fit your loadout. The skill tree
and Burrow unlocks add new effects to the pool. *(Open: pool and rules, #62)*

## Progression across runs *(Draft)*

- **XP** from runs raises the permanent **character level**, which gives **skill points**. Picking
  XP over HP or a run effect means trading power now for power later.
- **Skill tree:** three branches (working names Blade, Whisker magic, Cunning). Nodes unlock skills,
  modifiers for skills and the laser pointer, small passives, and new run effects.
- **The Burrow** (base of operations), where you trade with other mice:
  - **Blacksmith:** weapon upgrades paid with **cat claws**.
  - **Tailor/armorer:** armor upgrades paid with **cat fur**.
  - **Cheesemonger:** cheese upgrades.
  - **Scholar:** the skill tree, and respec for a cost.
- **Milestone tiers:** going past an upgrade tier needs a special material dropped by a specific boss.
- **Kept after death:** materials, XP/level, item drops, achievements, story flags.
  **Lost:** HP, cheese, run effects.

## Achievements *(Draft)*

Stored in the character save. Each gives a tiny permanent bonus (for example +1% damage, +2 HP,
+1% stamina). Completing them all gives a small but noticeable capstone bonus.

## Saves *(Draft)*

Character save slots, as versioned JSON in `user://`, holding level, skill tree, inventory,
materials, upgrades, achievements and story flags.

## Acts, bosses and story *(Open)*

- Three acts, each ending in a boss; **two of the bosses are cats**. A fourth, final boss is unlocked
  by story progression.
- **Working premise:** the mice live in the Burrow. The cats have been raiding the mice's stores
  and carrying off the cheese. A young mouse knight sets out with a sewing needle and a salvaged
  laser pointer to take it back. Each map is a different place on that journey, and the world isn't
  limited to one location (a house, a garden, a city... whatever each map needs). After enough runs
  the story reveals who's really behind the raids, which opens the path to the final boss.
- The story is told mostly between runs, by the Burrow traders, and advances through **story flags**
  stored in the save. It's developed in the "Story: foundations" milestone and recorded in
  `docs/story.md`.

## How the code stays easy to change

See `docs/architecture.md` (#14). In short: content is data with stable IDs, every bonus goes
through one modifier pipeline, abilities are built from reusable effects and triggers, systems talk
through events, and design numbers live in data, never in code.

## Plan

Work is tracked in GitHub milestones (M0 Foundation to M7, plus Story: foundations) with many small
issues. Testable builds come from **POC epics** (label `type:poc`), each ending in a build we
playtest:

| POC | Proves | Issue |
|---|---|---|
| 1 | Moving and fighting feel good | #98 |
| 2 | Mouse vs cat: laser pointer, skills, cheese | #99 |
| 3 | One complete run on the first map | #100 |
| 4 | Progress across runs | #101 |

New POC epics are added as we learn.
