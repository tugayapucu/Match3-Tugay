# Refill reuses the generation seed

The Phase 12 review retained seed reuse as a design choice. Phase 18.5 kept that policy when tuning the campaign. See [FEAT-007](../BACKLOG.md) for the proposal to vary retries.

**26 December 2026.** `BoardBootstrap` passes the level seed to `BoardGenerator.GeneratePlayable` and creates a fresh refill `System.Random` with that seed. Opening generation may retry with up to nine incremented seeds. Only the first candidate uses the same seed as refill. [Dead-board recovery](DeadBoard.md) also draws generation seeds from the refill stream. See [random stream ownership](../Architecture/ARCHITECTURE_OVERVIEW.md#replaying-a-level).

Phase 10 deliberately keeps this policy unchanged. Propeller targeting uses a separate `Random(unchecked(seed ^ 0x5EED1234))`, recreated alongside the refill stream on every start/restart. Targeting draws do not consume refill randomness, and restart replay is tested.

Possible future change: derive a separate refill seed (for example `seed + 1`). This would change refill sequences, so update deterministic expectations deliberately if that policy is revisited.

Phase 18.5 level balance depends on this policy. With the same moves and recovery draws, the refill sequence repeats. For example, seed 42 gives Level 1's Red 26.7% of its first 150 refills, while seed 17 gives Level 2's Green 11.3% (an even share is 16.7%). Changes to refill seeding, refill order, palette, board size or special rules can affect difficulty across the catalog. Recheck balance against the [Phase 18.6 Step 1 simulations](../Phases/PHASE18_EXECUTION.md), which include goal-aware Wisp targeting. The simulator remains local (ENG-003).
