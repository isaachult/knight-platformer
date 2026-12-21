# 0011: Performance guidelines

- Status: proposed (2026-12-21); owner agreed to the direction in conversation, pending owner review of the PR
- Issue: #127 (work: #118 to #126, evaluated in POC 5, #128)
- Amends: [0004](0004-domain-godot-boundary.md) (hit detection for mass projectiles)
- Amended by: [0012](0012-3d-on-a-ground-plane.md) (3D: `Area3D`, `MultiMeshInstance3D`, 3D costs)

## Context

Until now the docs said almost nothing about performance: one open question about event volume and one
about loading scenes on demand. The owner wants the screen to be able to "go a little crazy" at times,
with many enemies and projectiles, without a significant frame drop.

Three things decide whether that feels smooth:

- **Garbage collection pauses.** .NET collects in generations. Collecting short-lived objects (gen 0)
  usually takes well under a millisecond; full (gen 2) collections and large-object compaction can
  take several milliseconds and show as hitches. How often they happen depends on how much is
  allocated per frame and how long it lives, not on C# as such.
- **Engine cost per object.** In Godot, each physics body or `Area3D` and each node created or freed
  has a cost of its own, separate from garbage collection. Hundreds of projectile nodes are the most
  likely bottleneck.
- **Frame pacing.** Uneven frame times and physics that isn't interpolated on high-refresh monitors
  look like stutter even at a high average frame rate.

## Decision

**No hard frame target.** A fixed target would block demanding ideas later. Instead we keep soft
guidelines in mind and measure against a stress test. They are *(Draft)* until POC 5 (#128) evaluates
them:

- No full garbage collections during a fight; close to zero bytes allocated per frame in steady state.
- A reference stress room (starting load: **150 enemies and 1,000 projectiles**) stays smooth on a
  mid-range Windows PC. The numbers live in the stress room's data and are expected to change.

**Per-frame code allocates (almost) nothing.** This covers code that runs every frame: `Encounter.Tick`,
stat reads, enemy behaviour, projectile updates, hit handling.

- Avoid LINQ, closures that capture variables, `foreach` over interfaces, boxing, string building,
  and new collections per tick. Reuse buffers that the owner creates once.
- Allocation tests check the domain's per-frame paths with `GC.GetAllocatedBytesForCurrentThread()` (#119).
- Domain events are `sealed record` classes, so publishing one allocates. That is accepted until the
  stress test shows it matters (open question below).
- On the Godot side: store node references and `StringName`s once instead of calling `GetNode("path")`
  or converting strings every frame. Don't call `GetChildren()` or use `Godot.Collections` in per-frame
  code, and don't emit signals with arguments there.

**Collect garbage at quiet moments** (#122). One Godot-side service calls a full collection on room
transitions, load screens and entering the hub. While a fight runs it sets
`GCSettings.LatencyMode = SustainedLowLatency`, then restores the default. Nothing else calls `GC`,
and the domain never does.

**Cache computed stats** (#118). `StatSheet` keeps each computed value with a version number that goes
up on every change to its inputs, so reads are cheap and values are never stale.

**Pool short-lived nodes** (#123): hit effects, damage numbers and similar. Pools are filled when a room
loads, and their sizes are data. Pooling works with the event bus because nodes subscribe in
`_EnterTree` (decision [0006](0006-event-bus.md)). Whether enemies are pooled is decided after the stress test.

**Mass projectiles don't use nodes or Godot physics** (#124). *This amends 0004*, which keeps all hit
detection in Godot.

- Projectiles are plain data in arrays, updated in one loop per physics frame.
- They are tested circle-against-circle against combatants through a uniform spatial grid, and drawn
  in one batch with `MultiMeshInstance3D`. They move on the ground plane, so the math stays 2D.
- The system lives on the Godot side (`game/features/projectiles/`). Its grid and overlap math are
  plain C# classes with their own tests.
- A hit still calls `encounter.ResolveHit`, so damage rules stay in the domain.
- The player, enemies, melee hitboxes and a few special projectiles (for example a boss attack with
  its own scene) keep Godot physics and `Area3D`.

**Crowds of basic enemies move cheaply** (#125), to be tried in the stress test:

- one shared direction field toward the player instead of pathfinding per enemy;
- separation pushes through the spatial grid instead of full body-to-body collision;
- enemy decisions spread across frames (every Nth frame, N from data).

Special enemies and bosses keep full physics.

**3D rendering costs** ([0012](0012-3d-on-a-ground-plane.md)): GPU time (shadows, lights, overdraw
from effects) and skeletal animation of crowds. Basic crowd enemies may use low bone counts, baked
(vertex) animation, or simpler animation far from the camera (#125, #130).

**Frame pacing** (#120): physics at 60 ticks per second, 3D physics interpolation on, vsync on by
default.

**Measure** with a debug overlay (#121) and a stress room (#126). The overlay shows frame and physics
time, collections per generation, bytes allocated per frame, and node, enemy and projectile counts.
Later, a CI job that doesn't block merges runs the stress room headless and reports timings.

## Consequences

- Per-frame code is a little more careful than ordinary C#: reused buffers, no LINQ. Reviews check
  for it, and the allocation tests catch the domain side.
- Two kinds of hit detection exist side by side: `Area3D` for melee, the player and special
  projectiles, and the projectile grid for mass projectiles. Both end in `encounter.ResolveHit`.
- Projectiles against walls need the room's static geometry as data (a tile grid), or a physics shape
  query when that isn't enough.
- The guideline numbers aren't promises. POC 5 records measured results, and this record is updated
  with the numbers we keep.

## Open questions

- **Per-hit events:** are class-based events fine at stress-test volume, or do combat events need a
  cheaper form (structs, a pooled buffer, or batching per frame)? Decide from POC 5 measurements.
- **Pooling enemies**, and whether crowd enemies need more than one level of detail (for example
  simplified behaviour off screen).
- **Hardware for the guideline:** which machine counts as "mid-range" for our measurements.

## Alternatives considered

- **A hard frame target (for example 60 fps minimum):** rejected by the owner; it would block demanding
  ideas later.
- **Projectiles as `Area3D` nodes with pooling:** pooling removes the cost of creating and freeing nodes,
  but each projectile still costs physics and per-node overhead. Fine for dozens, not for a thousand.
- **Moving all movement and collision into the domain:** 0004 rejects this for good reasons (it
  duplicates the engine and hurts feel). Only mass projectiles, where feel doesn't depend on physics
  response, move out.
- **Ignoring garbage collection and tuning later:** allocation habits are cheap to set now and costly
  to retrofit across a codebase.
