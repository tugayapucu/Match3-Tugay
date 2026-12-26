# Galaxplode backlog

Living list of possible work after Release E. The evidence and reasoning for each ID are in the [engineering assessment](Reviews/ENGINEERING_ASSESSMENT.md).

**No further work is authorized by this list.** The Release E feature freeze still applies.

Updated 2026-12-26. Phase 19.1 covered ENG-002 and ENG-007. Phase 19.2 covered ENG-003. Phase 19.3 covered ENG-005 and ENG-018.

## How to use it

- **Status:** Proposed, Needs validation, Approved, In progress, Partly done, Done, Deferred, Merged, Rejected or Reserved. Only the owner sets Approved.
- **Priority:** P1 do next, P2 soon, P3 when convenient, P4 later. P0 is kept for critical defects; there are none.
- **Effort:** XS one small edit, S a few files, M several files with tests, L a phase, XL several phases.
- IDs never change and are never reused. Add new items at the end of their table.
- Priority, effort and status are recorded only in this file.

## Suggested order

1. **Finish checking Release E:** ENG-017, ENG-013 and BUG-002, then ENG-014
2. **Use closed testing while it runs:** FEAT-006 and ENG-019
3. **Measure on the phone:** PERF-001, and record ENG-015 in a separate run
4. **Tidy the documents once:** ENG-007 together with ENG-002
5. **Save the simulator:** ENG-003
6. **Add automatic Core checks:** ENG-005 with ENG-018
7. **Decide with that evidence:** BUG-001 and whether another release is worthwhile

## Bug and reliability

| ID | Item | Priority | Effort | Status | Depends on | Done when |
|---|---|---|---|---|---|---|
| BUG-001 | An exception during a move locks the session | P2 | M | Needs validation | none | Failures injected at five points each end in a working new session |
| BUG-002 | Check Release E on the phone | P1 | S | Needs validation | Code 6 delivered to the phone | Every checklist item is recorded in the ledger |
| BUG-003 | Unexplained Restart confirmation test failure | P2 | S | Needs validation | A recurrence | Evidence explains the cause |
| BUG-004 | Interrupted PlayMode runs, several kinds | P3 | S | Needs validation | A recurrence | Evidence explains each kind |

**BUG-003 rule:** if the same assertion fails again, stop, keep the failure and propose the comparison with `ba282de` before other work. A later passing run does not close BUG-003 or BUG-004.

## Technical debt and refactoring

| ID | Item | Priority | Effort | Status | Depends on | When |
|---|---|---|---|---|---|---|
| REF-001 | Move the resolve step order into Core | P3 | M | Deferred | ENG-003 | With the next rule change |
| REF-002 | Make the runner's goal explicit | P3 | XS | Proposed | none | When the runner changes |
| REF-003 | Group session state in one object | P4 | M | Deferred | none | If session state grows |
| REF-004 | Skipped and animated resolution share one routine | P4 | - | Merged | REF-001 | Part of REF-001 |
| REF-005 | Remove small duplication in BoardView | P3 | S | Proposed | none | When the file changes |
| REF-006 | Test that new tile types are fully mapped | P3 | M | Deferred | An approved new tile | With the first new tile |
| REF-007 | Separate the effect pool | P4 | M | Deferred | none | If something else needs the pool |
| REF-008 | Three minor inconsistencies | P4 | S | Deferred | none | Each when its own file changes |
| REF-009 | Test that the shipped scene uses 8×8 | P3 | XS | Proposed | none | Any time; keep other sizes usable in tests |

## Performance

Measure first. The procedure is in section 5 of the assessment. The limits are proposals for when to investigate.

| ID | Item | Priority | Effort | Status | Depends on | Act only if |
|---|---|---|---|---|---|---|
| PERF-001 | Device baseline over a long session | P1 | M | Needs validation | Code 6 delivered to the phone | Always do this one |
| PERF-002 | Hint scan allocates about 128 KB | P3 | S | Needs validation | PERF-001 | The scan costs over 4 ms or causes a visible hitch |
| PERF-003 | Tiles created and destroyed on refill | P3 | M | Needs validation | PERF-001 | It repeatedly pushes frames over 16.7 ms |
| PERF-004 | Effect pool built on first use | P3 | XS | Needs validation | PERF-001 | Only the first special gem exceeds 33 ms |
| PERF-005 | Clip mask, lit tiles and HDR cost | P3 | S | Needs validation | PERF-001 | One change saves at least 1 ms of GPU time |
| PERF-006 | About 48 MiB of uncompressed art (estimate) | P3 | S | Needs validation | PERF-001 | Memory is a problem on a small phone |
| PERF-007 | Native code is the largest part of the bundle | P4 | S | Deferred | ENG-008 | A safe setting saves several MB |

## Feature and product

All feature work waits for the freeze to end and for player feedback.

### Near-term candidates

| ID | Item | Priority | Effort | Status | Depends on | Player value |
|---|---|---|---|---|---|---|
| FEAT-001 | Make two Spectrum Cores worthwhile | P2 | M | Needs validation | ENG-003 | A memorable reward |
| FEAT-002 | Optional help page for special gems | P2 | M | Deferred | none | Faster understanding |
| FEAT-003 | Best score per level; stars decided separately | P3 | M | Deferred | FEAT-004 | A reason to replay |
| FEAT-004 | Replay unlocked levels | P2 | M | Deferred | none | Freedom to replay |
| FEAT-005 | One second objective type | P3 | L | Deferred | ENG-003, REF-001 | New decisions |
| FEAT-006 | Ask closed testers about difficulty | P1 | S | Needs validation | Active testers | Fairer levels |
| FEAT-007 | Vary the board between retries | P3 | M | Needs validation | ENG-003 | Fresher retries |
| FEAT-008 | Message when the board reshuffles | P3 | S | Deferred | none | Clarity |
| FEAT-009 | Phone check of gem marks; hint and motion settings | P2 | M | Needs validation | BUG-002 | More comfortable play |
| FEAT-010 | Let similar sounds overlap | P3 | S | Needs validation | BUG-002 | Richer cascades |
| FEAT-013 | Resume an interrupted level | P3 | L | Needs validation | none | No lost attempts |
| FEAT-014 | More levels | P3 | M | Deferred | ENG-003 | Longer play |

### Long-term and speculative

| ID | Item | Priority | Effort | Status | Depends on | Player value |
|---|---|---|---|---|---|---|
| FEAT-011 | More music | P4 | M | Deferred | BUG-002 | Variety |
| FEAT-012 | Vibration feedback | P4 | S | Deferred | BUG-002 | Tactile response |
| FEAT-015 | Obstacles | P4 | XL | Deferred | REF-001, REF-006, FEAT-005 | Real level design |
| FEAT-016 | Board shapes and holes | P4 | XL | Deferred | REF-001 | Tactical variety |
| FEAT-017 | Unique effects for special pairs | P4 | L | Deferred | FEAT-001, REF-001 | Deeper strategy |
| FEAT-018 | Level map or unlockable themes | P4 | XL | Deferred | FEAT-004, FEAT-014 | A longer goal |

Not planned: ads, purchases, accounts, online services and live events.

## Documentation and engineering

| ID | Item | Priority | Effort | Status | Depends on | Done when |
|---|---|---|---|---|---|---|
| ENG-001 | README with AI disclosure | - | - | Done | none | Published 2026-12-24 (`1fe3b84`) |
| ENG-002 | Architecture overview beyond the README | P3 | S | Done | none | Ownership, fixed rules and failure behaviour are described in the [overview](Architecture/ARCHITECTURE_OVERVIEW.md) |
| ENG-003 | Add the balance simulator to the repository | P1 | M | Done | none | An isolated source snapshot reproduced the [recorded campaign and control](../Tools/BalanceSimulator/README.md) byte for byte |
| ENG-004 | Verified backup of release files and evidence | P2 | S | Needs validation | none | A restore test matches the recorded hashes |
| ENG-005 | Run the Core tests automatically | P2 | S | Done | none | A broken rule fails the check. On GitHub, [healthy `main`](https://github.com/tugayapucu/Match3-Tugay/actions/runs/51984382866) passed all 582 tests. With [one rule broken on purpose](https://github.com/tugayapucu/Match3-Tugay/actions/runs/51986621639), 521 passed and 61 failed. Neither run skipped a test, and both result files were verified. The broken branch was never merged and has been deleted |
| ENG-006 | Tracked release build script | P3 | M | Deferred | none | Output matches a manual build; no secrets handled |
| ENG-007 | Correct outdated documents and add an index | P2 | S | Done | none | Every status matches the code. The [index](README.md) separates current references from historical records |
| ENG-008 | Review unused packages | P3 | S | Needs validation | none | Clean import and full regression pass |
| ENG-009 | Decide how to store large files | P4 | S | Deferred | none | Decided before the next large audio file |
| ENG-010 | Keep private field names in one place in UI tests | P3 | M | Deferred | none | Same cases and results |
| ENG-011 | Clear message for a wrong Game view size | P3 | XS | Partly done | none | The tests that need it fail with one clear message |
| ENG-012 | Tighten a few weak assertions | P3 | S | Proposed | none | The wrong exception fails the test |
| ENG-013 | Check the live store page and update it if needed | P1 | S | Needs validation | Owner's Play access | Every claim matches 0.2.0 |
| ENG-014 | Protection, telemetry and final Data Safety answer | P1 | S | Partly done | ENG-017, BUG-002, owner's Play access | The owner confirms each answer against Play Console |
| ENG-015 | Gameplay video from a phone | P2 | S | Partly done | BUG-002 | It is clear without narration |
| ENG-016 | Reserved | - | - | Reserved | - | - |
| ENG-017 | Confirm which code 6 file Play published | P1 | S | Needs validation | Owner's Play access | Play's bundle details match the ledger |
| ENG-018 | Keep the algorithm checks reproducible | P2 | S | Done | none | The quoted numbers can be reproduced from the repository with the [algorithm checks](../Tools/CoreTests/README.md) |
| ENG-019 | Record closed-test progress without personal data | P2 | S | Proposed | Active testers | Counts, dates and summarized feedback are recorded |
| ENG-020 | Check that a fresh clone works | P3 | S | Needs validation | none | A fresh clone imports and passes the tests |

## Where earlier known issues went

The original documents stay in [KnownIssues](KnownIssues/). They hold the history; this file holds the status of the work.

| Known issue | Backlog |
|---|---|
| LockedAfterException | BUG-001 |
| OutcomeDimSafeArea (phone check), WatchList: phone log messages | BUG-002 |
| WatchList: Restart confirmation | BUG-003 |
| WatchList: interrupted runs, `statePtr`, touch ID | BUG-004 |
| WatchList: BoardView size, duration check | REF-005 |
| FrameRatePolicy (sustained), MobileLayoutAndPicking (sync cost) | PERF-001 |
| RefillSeedReuse | FEAT-007 |
| DeadBoard (message only; the defect is resolved) | FEAT-008 |
| ColourOnlyGems | FEAT-009; its outdated status is in ENG-007 |
| MissingReadme | ENG-001, resolved |
| McpAndroidBuildSubtarget | ENG-006 |
| TallScreenComposition (outdated status) | ENG-007 |
| SceneTestsGameViewDependency | ENG-011 |
| WatchList: duplicate `ScriptedRandom`, button stepping at 720×1280 | Accepted; no item |
| RestartConfirmation, SelectionFeedback, BeamCrystalArtThin | Resolved; no item |
