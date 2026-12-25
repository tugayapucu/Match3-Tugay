# Mobile layout and tile picking

**26 December 2026.** [Phase 18](../Phases/PHASE18_EXECUTION.md) added responsive HUD tiers and expanded button hit areas. The board still picks cells independently of UI raycasts. Editor tests checked that the hit areas stay clear of all 64 colliders. The tightest measured Compact gap (26.24 px at 1080×1200) still needs a physical usability check. The earlier S23 results below apply to their respective builds.

- `SafeAreaLayout` positions the HUD inside the usable screen area. `BoardCameraFitter` frames the fixed 8.2×8.2 world envelope between the HUD and the Settings / Restart row. Portrait camera clipping from the old fixed-size camera is resolved.
- Picking: retain the 64 BoxCollider2D targets and the shared mouse/primary-touch Physics2D raycast. Tile.prefab now uses root scale 1 and a centred 1×1 collider, covering each full cell without dead gaps. Transparent sprite padding still separates the visible gems. Real-scene touch tests verify cell corners, points just inside either side of shared borders, and outside-board rejection. A point exactly on a shared border may select either neighbour; no particular winner is promised. No measured picking problem justifies replacing this with grid mapping.
- Physics sync timing: with autoSyncTransforms off, an immediate touchscreen event after a zero-duration refill reproduced a missed pick before another physics step. Step 5 adds Physics2D.SyncTransforms immediately before each permitted pointer raycast, after the disabled/busy guards. This covers movement, initial render and restart without enabling automatic or per-frame synchronization. Click/touch helpers no longer hide this responsibility with their own pre-pick syncs.
- Decorative effects: the Wisp flyer has no collider or TileView. Scale effects run while board input is locked and restore the tile scale before picking resumes.

At the 1080×1920 reference framing, each cell and its resting collider are 120 pixels wide. Pixel sizes do not establish physical touch comfort across different device densities. Step 5 used automated touchscreen events in Unity, not a physical phone.

Phase 12 Step 10 also exercised the installed APK on a physical Samsung Galaxy S23
(SM-S911B, Android 16, 1080×2340). Deliberate 80 ms ADB touchscreen presses near a
cell corner, with same/diagonal/distant selections before the adjacent partner,
produced the same final screenshot as the center-press move. The earlier fast
ADB tap attempt was inconclusive; it did not establish a picking defect.
Win/Loss panels and Play Again were checked on the device, and the real cutout
reservation was visible. Core-predicted normal cells matched 1,916 observations
over two deterministic phone routes.

Phase 15 Step 10 added the human finger review on the S23. Centre, edge and corner
cells, two-tap, swipes and one-handed use were reported comfortable. Restart was
easy to reach, possibly too easy. Phase 16 added
[Restart confirmation](RestartConfirmation.md). This is one person on one device,
and other devices remain unverified. Details:
`Docs/Validation/PHASE15_SUMMARY.md`.

Keep the full-cell colliders and per-permitted-press sync;
`Physics2D.SyncTransforms` cost was not profiled. For the later UI changes see
[tall-screen composition](TallScreenComposition.md) and
[outcome dimmer strips](OutcomeDimSafeArea.md).

## Phase 12 Step 6 per-frame audit

- Three callbacks were reviewed: `BoardInputController.Update` returns when uninitialized/locked and handles no input without a new press; `SafeAreaLayout.Update` and `BoardCameraFitter.LateUpdate` skip layout work when cached inputs are unchanged.
- The recorded warmed Editor idle-call probe reported 0 managed bytes over 1,000 calls per path. This measures those controlled calls, not whole-frame allocations or Android performance.
- `Physics2D.SyncTransforms` cost and per-move allocations remain unprofiled and need measurement. No pooling was introduced; keep it deferred unless a concrete measured need justifies it.
