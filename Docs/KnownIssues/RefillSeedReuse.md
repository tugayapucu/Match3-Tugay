# Refill reuses the generation seed

Status: Reviewed after Phase 12: unchanged; deferred, low priority, not a bug. Phase 18.5: policy kept unchanged; the level balance now depends on it (below).

`BoardBootstrap` passes the same `seed` to `BoardGenerator.Generate(...)` and to the refill `new System.Random(seed)`. Both sequences are deterministic, but they start from the same random numbers, so early refills partly repeat the values used to generate the starting board. The two streams are coupled for no reason.

Phase 10 deliberately keeps this policy unchanged. Propeller targeting uses a separate `Random(unchecked(seed ^ 0x5EED1234))`, recreated alongside the refill stream on every start/restart. Targeting draws do not consume refill randomness, and restart replay is tested.

Possible future change: derive a separate refill seed (for example `seed + 1`). This would change refill sequences, so update deterministic expectations deliberately if that policy is revisited.

Phase 18.5 level balance depends on this policy. A level's seed fixes the colour order of every refill, identically on every attempt. For example, seed 42 gives Level 1's Red 26.7% of its first 150 refills, while seed 17 gives Level 2's Green 11.3% (an even share is 16.7%). The twenty-level catalog was tuned by simulation against the current streams. Any change to refill seeding, refill order, the palette, board size or special rules changes every level's difficulty. Before shipping such a change, rerun the simulator in `Builds/Validation/Phase18_5/step3_level_balance/` (ignored; see its README) and retune.
