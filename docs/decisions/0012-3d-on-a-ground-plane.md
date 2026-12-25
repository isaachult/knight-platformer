# 0012: 3D graphics, gameplay on a ground plane

- Status: proposed (2026-12-21); owner decided the direction in conversation, pending owner review of the PR
- Issue: #132 (work: #131 project setup, #130 art style; issues updated: #10, #25, #26, #32, #40, #68, #92, #98, #120, #124, #125)
- Replaces: "480×270 pixel art with integer scaling" in [design.md](../design.md)
- Amends: [0004](0004-domain-godot-boundary.md) (`Area2D` → `Area3D`), [0011](0011-performance-guidelines.md) (3D costs)

## Context

The plan was a 2D top-down game in 480×270 pixel art. The owner decided that a fully 2D game wouldn't
give the feel they're going for, and wants 3D graphics with a top-down view. Height differences aren't
needed yet but are likely later (stairs, jumps, ledges).

Little is built on the 2D choice so far: the Godot project is a placeholder arena, and the game rules
(`Game.Domain`) have no Godot dependency.

## Decision

**A real 3D scene with gameplay locked to the ground plane.**

- The player and enemies are `CharacterBody3D` with movement on X/Z and Y locked at 0. Hitboxes and
  hurtboxes are `Area3D`. The 3D physics engine is Jolt, set explicitly in `project.godot`.
- Y is up. 1 unit = 1 metre. Gameplay positions are on the plane; models, effects and the camera use
  full 3D.
- When height arrives, it's a matter of unlocking Y for the bodies that need it. The scene structure
  doesn't change.

**The domain stays 2D for now.** `Game.Domain` keeps `System.Numerics.Vector2` for positions and
directions on the plane (knockback, effect positions). Adapters in `game/adapters/` convert domain
(x, y) ↔ Godot (x, 0, z). The domain moves to `Vector3` only when height starts to matter for a rule
(for example an attack that can't reach a target on a ledge), with its own decision record.

**Higher resolution, not pixel art.** The 3D view renders at the window's resolution. The UI uses
`Control` nodes with `canvas_items` stretch, so it scales from 1280×720 to 4K. The renderer is
Forward+ (Windows desktop). The art style is open (#130). Placeholder art is simple shapes: capsules
for characters and boxes for walls.

**A fixed camera.** One `Camera3D` at a tilted angle that follows the player; the player can't rotate
it. The angle, the distance, and orthographic versus perspective are data, chosen in POC 1 (#32) by
which one makes dodges and hits easiest to judge. A fixed angle also keeps controls simple: "up" on
the stick is always the same direction on screen.

**Aiming with the mouse** casts a ray from the camera onto the ground plane. The controller aims in
plane directions, as before.

## Consequences

- Decision 0004: hit detection uses `Area3D` instead of `Area2D`. Nothing else in the boundary changes.
- Decision 0011:
  - Mass projectiles still move on the plane with 2D math and a 2D spatial grid. They are drawn with
    `MultiMeshInstance3D`.
  - New costs to watch in the stress test: GPU time (shadows, lights, overdraw from effects) and
    skeletal animation of crowds. Basic crowd enemies may need low bone counts, baked (vertex)
    animation, or simpler animation far from the camera.
  - Physics interpolation is the 3D one.
- Depth sorting comes free in 3D; no y-sort.
- Art production costs more per character than pixel art unless the style keeps it cheap. That is the
  main risk, and it's why #130 comes before #92.
- Decision 0001 rejected Unity partly because "Godot is lighter for 2D pixel art". That reason no
  longer applies. Godot 4.8's 3D is enough for a top-down game with a fixed camera; revisit only if
  the art direction needs more than it offers.

## Open questions

- **Camera projection and angle:** orthographic or perspective with a narrow field of view (POC 1, #32).
  Both are presets in `camera_settings.tres` (the dev key `dev_camera_preset`, F7, switches between them
  in the sandbox); the choice is made by playtesting and recorded here, and the chosen one becomes the first preset.
- **Art style and pipeline** (#130).
- **Height:** when it arrives, what does it change for rules (reach, line of sight, falling), and does
  the domain then move to `Vector3`?

## Alternatives considered

- **2D gameplay with 3D drawing on top** (2D physics, positions mirrored into a 3D scene): two scene
  trees to keep in sync, and adding height later would mean a rewrite.
- **3D models pre-rendered to sprites** (keep the 2D engine): keeps the 2D setup, but loses real
  lighting and camera depth, which is the feel the owner wants.
- **Staying 2D:** rejected by the owner; it doesn't fit the game's vibe.
