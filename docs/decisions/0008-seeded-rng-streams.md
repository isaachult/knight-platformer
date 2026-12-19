# 0008: Seeded RNG with independent streams

- Status: proposed (architecture lead, 2026-12-19); pending owner review in PR #104
- Issue: #14

## Context

The design says the same seed gives the same run, and that rewards are half-deterministic: the
reward *type* is visible on the map, and the exact reward is rolled on arrival. If every roll shares
one generator, adding a roll anywhere (a new effect with a chance, a new room rule) shifts every later
result, breaks determinism tests and changes seeds people share. Real-time combat is never fully
deterministic (physics timing), so it shouldn't share a stream with map and rewards.

## Decision

- The domain owns its generator: a small, documented algorithm (PCG32 or xoshiro128**) in
  `Game.Domain/Shared/Random`, so results don't depend on the .NET version. `System.Random` and Godot's
  RNG are not used for gameplay.
- A run has a `RunSeed` (64-bit). Streams are derived, not shared:
  `Rng.For(runSeed, "map")`, `Rng.For(runSeed, "reward", nodeId)`, `Rng.For(runSeed, "effect_pool", nodeId)`,
  `Rng.For(runSeed, "combat")`. The derivation is a stable hash (SplitMix64 over the seed and the
  stream key), never `string.GetHashCode` (randomised per process).
- **Rewards are keyed by map node, not by visit order.** The exact reward of node 7 is the same
  whichever path leads to it. Different paths give different rewards because they visit different nodes.
- Combat rolls (crits, proc chances) use the `combat` stream; they are seeded for reproducible tests,
  but runs aren't expected to replay identically.
- A new kind of roll gets a **new stream key** instead of drawing from an existing stream.
- Stream state is serialisable, so a suspended run (if we add one) resumes exactly.

## Consequences

- Determinism tests: a fixed seed produces a golden map and reward set; invariant tests run map
  generation over many seeds.
- Changing the generator algorithm or stream keys changes all seeds: that needs a decision record
  and a bump of the seed format version.
- Content changes (adding a room template, a run effect) still change outcomes for a seed, since the
  pools change. Seeds are stable per content version, not forever.

## Rejected

- **One shared RNG per run:** any new roll shifts everything after it.
- **`System.Random(seed)`:** its seeded algorithm is kept for compatibility but isn't a documented contract.
- **Rolling all rewards at map generation:** removes the "rolled on arrival" design, and makes the map
  stream depend on reward rules.
