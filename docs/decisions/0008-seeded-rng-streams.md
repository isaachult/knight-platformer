# 0008: Seeded RNG with independent streams

- Status: proposed (architecture lead, 2026-12-19); pending owner review in PR #104
- Issue: #14

## Context

Rewards are half-deterministic: the reward *type* is visible on the map, and the exact reward is
rolled on arrival. We also want reproducible tests and reproducible bug reports. **Seeds are an
internal detail, not a player feature** (owner, PR #104): a player's progression makes runs too
different for sharing a seed to mean anything, so seeds are never shown to or entered by players.
If every roll shares one generator, adding a roll anywhere (a new effect with a chance, a new room
rule) shifts every later result and breaks determinism tests and bug reproduction. Real-time combat is never fully
deterministic (physics timing), so it shouldn't share a stream with map and rewards.

## Decision

### Generator and streams

- The domain owns its generator: a small, documented algorithm (PCG32 or xoshiro128**) in
  `Game.Domain/Shared/Random`, so results don't depend on the .NET version. `System.Random` and Godot's
  RNG are banned for gameplay (see the enforcement table in [architecture.md](../architecture.md#enforcement-decided)).
- A run has a `RunSeed` (64-bit). New seeds come from an `ISeedSource` port. Seeds are hidden from
  players; they're written to the log and saves as invariant hex, so a bug report or a debug
  option can replay a run.
- Streams are derived, not shared: `Rng.For(runSeed, "map")`, `Rng.For(runSeed, "reward", nodeId)`,
  `Rng.For(runSeed, "effect_pool", nodeId)`, `Rng.For(runSeed, "reward_rounding", nodeId)`,
  `Rng.For(runSeed, "combat")`. The derivation is SplitMix64 over the seed and the UTF-8 bytes of an
  invariant key string.
- **Never use a hash code as a seed, stream key or ordering.** `string.GetHashCode` is banned (randomised
  per process). `System.HashCode` stays allowed, because value objects need it for `GetHashCode`
  overrides; calls through `object` can't be caught by the analyzer, so review covers them. Stable
  hashing uses SplitMix64 or our own hash.
- A new kind of roll gets a **new stream key** instead of drawing from an existing stream.
- Weighted rolls use integer weights and `NextInt(bound)`, not float sums.
- Stream state is serialisable, so a suspended run (if we add one) resumes exactly.

### What "deterministic" means here

- **Rolls are keyed by map node, not visit order.** Reaching node 7 by any path draws from the same stream.
- **Results can still differ by path**, because pools and odds depend on what you own when you get
  there (run effects already taken are filtered out, `stat.material_find` changes counts). Only the
  random draws are path-independent.
- Combat rolls (crits, proc chances) use the `combat` stream; seeded for reproducible tests, but runs
  aren't expected to replay identically.
- Content changes (a new room template or run effect) change outcomes for a seed. Seeds are stable per
  content version and `seedFormatVersion`, not forever.

### Order independence

- Seeded code only rolls over collections **sorted by `ContentId` with `StringComparer.Ordinal`**. The
  registry exposes items in that order; pools built from other collections are sorted before rolling.
- Seeded code never enumerates a `Dictionary` or `HashSet`.
- `ContentLoader` sorts file names ordinally ([0004](0004-domain-godot-boundary.md)).

### Versioning

- `seedFormatVersion` is stored in saves next to the seed. Changing the generator, the
  derivation or stream keys bumps it and needs a decision record.

## Consequences

- Determinism tests: a fixed seed produces a golden map and reward set, also when the registry is
  filled in shuffled order; invariant tests run map generation over many seeds.
- Every seeded pool needs an explicit sort, which is easy to forget; review and the shuffle test catch it.

## Rejected

- **One shared RNG per run:** any new roll shifts everything after it.
- **`System.Random(seed)`:** its seeded algorithm is kept for compatibility but isn't a documented contract.
- **Rolling all rewards at map generation:** removes the "rolled on arrival" design, and makes the map
  stream depend on reward rules.
- **Float-weighted rolls:** rounding differences change picks at weight boundaries.
