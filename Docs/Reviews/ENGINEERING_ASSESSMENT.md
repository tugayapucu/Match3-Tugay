# Galaxplode engineering assessment

Reviewed 2026-12-24 at commit `796e48a` (Release E, `0.2.0 (6)`). Corrected 2026-12-25 after an independent review.

This document explains what was found and why it matters. Priority, effort and status are kept only in the [backlog](../BACKLOG.md), which uses the same IDs. Nothing here is approved work.

It was written by an AI coding agent and checked by a second one. The project owner decides what to do with it.

## 1. Scope and confidence

| Source | What was done |
|---|---|
| Production code | All 57 C# files (27 Core, 30 Presentation; 8,167 lines) read |
| Tests | Structure, techniques and recorded results analysed; individual tests sampled |
| Scene, prefabs, settings, assets | Read from the serialized files |
| Core rules | Parts compiled outside Unity and compared with separate reference code (section 4) |
| Recorded evidence | Regression results, release ledger, balance simulations and Editor measurements |

No Unity test was rerun, nothing was built and no phone was used. The accepted regression is 950 EditMode and 606 PlayMode passes, no failures and three explicit timing skips.

| Area | Confidence |
|---|---|
| Source structure and dependencies | High |
| Recorded regression and simulation results | High |
| Move-lock risk (BUG-001) | High for the mechanism; how likely it is remains unknown |
| Desktop checks of the rules | Moderate; they cover part of the rules |
| Fun, clarity and difficulty | Low until people have been asked |
| Release E on a phone | Not measured |
| Benefit of any optimization | Unproven |

Some evidence is too large for Git and exists only as local files. It is described here instead of linked.

## 2. Summary

The code is in good condition. The rules are separate from Unity and deterministic, configuration is checked before a level starts, and the main behaviours are well tested. **The review found no critical defect and no confirmed gameplay defect.** It does not prove that there are none.

### Strongest decisions

1. **Core cannot reference Unity.** `Match3.Core.asmdef` sets `noEngineReferences`, so the compiler enforces the split.
2. **One rule, several users.** `SwapValidator` decides legality for input, dead-board detection and hints. A hint cannot suggest a move the game refuses.
3. **Plan first, then apply.** `SpecialEffects.Plan` works out a whole chain before the board changes.
4. **Separate random streams.** Refills, Wisp targets and the celebration each have their own generator, so a celebration cannot change gameplay.
5. **The next session is prepared first.** `StartLevel` checks settings and builds the new game state before it replaces the old one. Drawing the new board comes after that and cannot be undone.

### Main weaknesses

1. **No phone evidence for the current build.** Release E has no recorded phone check, and no build has a long performance profile (BUG-002, PERF-001).
2. **Little variety.** Every level is "collect one colour", and difficulty was tuned with simulated players (FEAT-005, FEAT-006).
3. **The balance simulator is not in version control.** It also carries its own copy of the resolve order (ENG-003, REF-001).
4. **Checks run only locally.** There is no continuous integration, and PlayMode tests need the Editor in front (ENG-005, ENG-011).
5. **Current information is hard to find.** About 30,000 lines of Markdown mix history with current status (ENG-002, ENG-007).

### What should not change

- Do not rewrite the match, chain or resolution rules without a concrete defect.
- Do not add a dependency-injection container, event bus, ECS or Addressables. Dependencies are already passed in by hand, and that is enough here.
- Do not split `BoardView`, `BoardInputController`, `GameFlowController` or `BoardBootstrap` only because they are long. Each owns one related workflow.
- Do not pool tiles or compress textures before measuring on a phone.
- Do not change refill seeding, palette or board size alone. Every level's balance depends on them.
- Do not delete tests to lower the count.
- Do not add ads, purchases, accounts or online services without a proven product need.

## 3. Assessment by area

### A. Architecture: strong

Dependencies point one way, from Presentation to Core. Objects receive what they need explicitly, with no singletons.

- The resolve order (effects, matches, specials, gravity, refill) is a game rule but lives in `BoardResolutionRunner.cs:219-332` (REF-001).
- The celebration has an error boundary; an ordinary move does not (BUG-001).
- `Board` stores one tile per cell and a level has one colour goal. That suits today's game. Obstacles, holes or mixed goals would need a model change (FEAT-005, FEAT-015, FEAT-016).

### B. Code quality: good

Methods are mostly short, comments explain reasons, and there are no `TODO` markers. No refactoring is urgent.

| Class | Lines | View |
|---|---:|---|
| `SpecialEffectVisuals` | 756 | Pool, tuning and curves belong to one feature. Leave it (REF-007) |
| `BoardView` | 674 | Long but cohesive. Remove small duplication when touched (REF-005) |
| `BoardBootstrap` | 455 | Composition and session lifecycle. Revisit if session state grows (REF-003) |
| `BoardInputController` | 410 | Gestures and the move lock. Leave it, apart from BUG-001 |
| `BoardResolutionRunner` | 378 | Holds a Core rule (REF-001) |
| `GameFlowController` | 334 | Guarded navigation. Leave it |
| `MoveHintPlanner` | 252 | Reuses Core rules. Leave it |
| `CelebrationRun` | 221 | Clear ownership and failure states |

### C. Algorithms: no error found

| Area | Basis |
|---|---|
| Matched cells | Agrees with separate reference code on 40,000 generated boards |
| Whether a legal move exists | Agrees with brute force on 6,000 generated boards |
| Generation, gravity, refill, scoring, chains, targeting | Source review and existing tests only |
| Determinism | Results are sorted wherever hash sets are used; seeded replays are tested |
| Dead-board recovery | Works, but the player gets no message (FEAT-008) |
| Celebration | Bounded rounds; the win is saved before it starts |
| Hints | Follow their configured ranking; one ranking choice is questionable (FEAT-001) |

Each trial swap analyses the whole 64-cell board. That allocates memory; whether it is visible on a phone has not been measured (PERF-002).

### D. Performance: unknown on a phone

The only device numbers are short samples from an earlier build: 59.93 FPS idle and 59.45 FPS around a restart, with one 33 ms frame. There are no long-session, garbage-collection, memory or thermal results. Editor measurements do not predict phone behaviour.

### E. Tests: strong on behaviour, costly at the edges

- **Useful:** simulated touches in the real scene, seeded replays, fault injection for the celebration, and checks that a feature leaves unrelated state alone.
- **Time:** the complete EditMode run took 10.4 seconds and PlayMode 176 seconds. Three PlayMode classes account for 148 of those.
- **Coupling:** scene tests read private fields by name in 263 places, so a harmless rename can break them (ENG-010).
- **Change detectors:** 75 cases pin art and audio files or import settings. They protect approved assets and fail on any intended change.
- **Gaps:** no injected failure during an ordinary move (BUG-001), and a few weak checks (ENG-012).
- **Unexplained failures:** the Restart confirmation case and several interrupted runs (BUG-003, BUG-004).

### F. Unity engineering: solid

There is one scene, three HUD prefabs and one tile prefab. Input System, URP 2D, safe area and orientation are set up coherently. Camera fitting, hints and the celebration view use `LateUpdate` on purpose, so they run after the frame's normal updates.

- `width` and `height` look configurable, but the shipped camera framing assumes 8×8 (REF-009).
- Tiles use a lit sprite material and HDR is on. The visual and performance impact of changing either setting remains unmeasured on a phone (PERF-005).
- All three HUD tiers stay loaded. This is deliberate: hidden tiers are kept in sync (PERF-006).

### G. Game design: polished but thin

**Evidence.** Early testers found code 4 too short and too difficult. The twenty-level balance was then tuned by simulation. With today's Wisp targeting, the Casual model wins 100% of first attempts on level 1 and 72.95% on level 20, and the Expert model wins at least 98.9% on every level.

**Opinion.** Feedback, audio and visual identity are good for a small project. The missing part is a reason to continue: levels differ only in colour and numbers, score is not kept, finished levels cannot be chosen, and nothing explains the special gems.

### H. Release engineering: careful but manual

Versioning, the release ledger, hashes and asset provenance are strong. Release E is published to Closed testing, as confirmed by the owner. Still open: the phone check, a comparison of the published file with the accepted build, the protection and telemetry readings, the final Data Safety answer, and the store page (BUG-002, ENG-013, ENG-014, ENG-017).

**Privacy.** The review found no new data collection in the game code. Unity Analytics, Ads, Purchasing, diagnostics and performance reporting are off. `ProjectSettings.asset` still contains `submitAnalytics: 1`; that value alone does not show that anything is sent. The Data Safety answer stays provisional until ENG-014 is finished.

## 4. Checks made for this review

These ran on desktop .NET 10, outside Unity. Timings are not phone timings.

| Check | Result |
|---|---|
| Matched cells against separate code | 40,000 boards, no difference |
| Legal-move existence against brute force | 6,000 boards (891 with no move), no difference |
| Core EditMode tests compiled without Unity | The desktop experiment reported 582 passing Core tests, matching Unity's Core test count. Individual case identities were not independently reconciled. |
| Two neighbouring Spectrum Cores | See FEAT-001 |
| Hint scan | about 51-53 µs, 126-147 KB allocated |
| Full legal-move scan, no early exit | about 38 µs, 89-97 KB allocated |

**What the board checks cover**

- **Matched cells:** 8×8 boards with three to six colours, some with random special gems. The reference lists horizontal triples, vertical triples and 2×2 squares, then compares the set of cells.
- **Legal moves:** generated boards from 3×3 to 6×6 with normal gems only. The reference tries every neighbouring swap.

**What they do not cover:** match grouping, which special gem is created and where, gravity, refill, scoring, chains, Wisp targeting, boards with empty cells, and complete moves.

**Limits**

- The reference code uses the game's own `Board` and tile types.
- The test build put Core and its tests in one assembly. Unity keeps them separate, so this build could hide an access problem.
- No machine-readable result file was kept from the 582-test run.
- The programs are not in the repository yet (ENG-018).

## 5. Measurements needed before optimizing

The limits below say when to investigate. They are proposals, not project acceptance standards.

**First pass:** the Play-installed build on the owner's phone, so nothing extra is installed. **Second pass:** a development build with the Unity Profiler. It cannot update the Play version and needs separate approval. Results from the two builds must not be mixed.

**Record every time:** phone model, Android version, refresh rate, quality settings and app version. Report median, 95th and 99th percentile frame times and the number of slow frames. Record video in a separate run, because recording affects performance.

| ID | Procedure | Investigate if |
|---|---|---|
| PERF-001 | 20 minutes of play: cold start, long cascades, celebrations, repeated Restart, two pauses, music on. Sample frame times and memory every 5 minutes | More than 1% of frames exceed 33 ms, memory keeps growing after minute 5, or the phone reports severe heat |
| PERF-002 | Idle for 60 seconds with hints showing | The scan costs over 4 ms, or a visible hitch lines up with it |
| PERF-003 | 20 moves with long cascades | Creating and destroying tiles repeatedly pushes frames over 16.7 ms |
| PERF-004 | First special gem after launch against the tenth | The first exceeds 33 ms and the tenth does not |
| PERF-005 | GPU time with the clip mask, lit material and HDR changed one at a time | One change saves at least 1 ms |
| PERF-006 | Memory Profiler in the menu and in play | Total memory is a problem on a low-memory phone |
| PERF-007 | Play Console size page and build report | A safe setting would save several MB |

## 6. Findings

### Bug and reliability

#### BUG-001 An exception during a move locks the session
*Potential risk. No normal trigger is known.*
- **Found:** the move lock is set at `BoardInputController.cs:338` and released only when the move ends normally, at line 387. If anything throws in between, board input, Restart, Menu and Back stay blocked until the app is relaunched. See [LockedAfterException.md](../KnownIssues/LockedAfterException.md): 4,000 played moves and about 100,000 simulated checkpoints did not trigger it.
- **Why the easy fixes fail:** showing the buttons again is not enough, because `GameFlowController` refuses to navigate while the game is busy and `BoardBootstrap.StartLevel` refuses to replace a locked session. Releasing the lock is worse: the player could continue on a half-changed board.
- **Next:** if this is fixed, a failed session needs its own state: not playable, but allowed to be abandoned and rebuilt.
- **Check:** inject a failure in the swap animation, special activation or clearing, falling and refill, the after-move callback, and the outcome change. Each must end in a working new session, with nothing scored twice and no old animation touching the new board.

#### BUG-002 Release E has no recorded phone check
*Release validation, not a known defect.*
- **Found:** hints, special effects, the celebration and music were approved in the Editor only.
- **Next:** follow the full [Phase 18.6 physical-device checklist](../Phases/PHASE18_EXECUTION.md) for the in-place S23 update. Step 6, gate 4 points to the detailed checks in Steps 2–5. They include music preference migration, independent Sound and Music mute combinations, playback across pause and resume, celebration Skip and timeout, SpriteMask and stencil rendering, and hint cancellation with a finger held after a swipe.
- **Also verify** saved progress, repeated Restart and Cancel, the outcome dimmer and any unusual device log messages.
- **Limit:** support for 16 KB memory pages has only been checked statically and stays untested on hardware.
- **Check:** pass or fail recorded for each item in the release ledger.

#### BUG-003 The Restart confirmation test failed twice without explanation
*Potential risk. Cause unknown.*
- **Found:** one case failed in each of two early runs; see the [watch list](../KnownIssues/WatchList.md). It has passed since, including in the accepted regression.
- **Next:** if the same assertion fails again, stop, keep the failure and propose a comparison with `ba282de`.
- **Check:** evidence that explains the cause. A later passing run does not close this, and neither does the comparison alone.

#### BUG-004 PlayMode runs are sometimes interrupted
*Potential risk. Causes unknown.*
- **Found:** the watch list records several different failures: a keyboard and touchscreen state mismatch, a Test Framework null reference, a `statePtr` exception and a touch-ID error during cleanup. They may not share a cause.
- **Next:** log each recurrence separately, with package versions.
- **Check:** evidence for each one. A package upgrade or a passing rerun is not enough.

### Technical debt and refactoring

#### REF-001 The resolve order cannot run without the view
*Observed coupling.*
- **Found:** `BoardResolutionRunner` calls `BoardView` between Core steps, so the balance simulator needs its own copy of the order. When goal-aware Wisps were added, that copy had to be changed by hand as well.
- **Next:** wait for the next rule change. Then move the step order into Core, with the runner animating each step. Save the simulator first (ENG-003).
- **Avoid:** two separately maintained resolution routines.
- **Check:** identical boards, scores and random draws before and after.

#### REF-002 The runner can silently lose the goal
*Observed weakness.*
- **Found:** `levelProgress` is an optional last parameter in `BoardResolutionRunner.cs:26-29`. A caller that forgets it gets different Wisp targets and no error.
- **Next:** make callers state the goal, or state that there is none. Some tests correctly have no goal.
- **Check:** existing targeting tests.

#### REF-003 Session state is spread over several fields
*Observed, not urgent.*
- **Found:** `BoardBootstrap` replaces board, progress, random streams and runner one by one. Its jobs are related.
- **Next:** consider one session object if session state grows. Grouping fields alone would not make a level start reversible.

#### REF-004 Skipped and animated resolution share one routine
- **Found:** `BoardResolutionRunner` checks `SkipAnimations` in nine places. Both modes are tested to give the same result, and the shared routine is what keeps them equal. Preserve that property in any work on REF-001.

#### REF-005 Small duplication in BoardView
*Observed duplication.*
- **Found:** two copies of the tile destroy code and four copies of the duration check in three classes.
- **Next:** share the destroy code when the file next changes. The duration checks throw different exception types for bad arguments and bad settings; keep that difference.
- **Check:** existing view and validation tests.

#### REF-006 A new tile type must be added in about ten places
*Future risk.*
- **Found:** rules, sprites, sounds, effects and HUD text each map tile types separately.
- **Next:** with the first new tile, add tests that every type has the entries its role needs. Empty, normal and special tiles need different ones.

#### REF-007 The effect pool is part of the effects class
*Observed, low value.*
- **Found:** `SpecialEffectVisuals` owns its pool, which fits its job.
- **Next:** separate them only if something else needs the pool or maintenance becomes a problem.

#### REF-008 Minor inconsistencies
*Observed, low value.*
- **Found:** three unrelated points. Cell ordering is written three times. `?.` is used on Unity objects, which skips Unity's check for destroyed objects. One settings card height is fixed in code.
- **Next:** handle each when its own file changes, not in one cleanup commit.

#### REF-009 Board size looks configurable but the game supports only 8×8
*Observed mismatch.*
- **Found:** `BoardBootstrap` exposes `width` and `height`, while camera framing and the panel assume 8×8 (`BoardCameraFitter.cs:73-75`).
- **Next:** add one test that the shipped scene uses 8×8. Do not hard-code or reject other sizes: `BoardBootstrapTests` uses a 5×5 board.

### Performance

#### PERF-001 No long device measurement exists
*Missing evidence.*
- **Found:** [FrameRatePolicy.md](../KnownIssues/FrameRatePolicy.md) holds two short samples and marks sustained performance as unverified.
- **Next:** the first pass in section 5, together with BUG-002. Later include `Physics2D.SyncTransforms`, music streaming, hidden components, screen changes and selected-tile rendering.
- **Check:** numbers and method in one short document.

#### PERF-002 A hint scan allocates about 128 KB
*Measured cost in the Editor. Not a proven problem.*
- **Found:** each trial swap analyses the full board. In the Editor one scan took 0.52 ms and allocated about 128 KB. It runs at most once per idle period.
- **Next:** measure on a phone. A faster version must keep the exact ranking. Checking only lines would miss 2×2 squares and could give wrong hints.

#### PERF-003 Tiles are created and destroyed on every refill
*Confirmed mechanism, unknown cost.*
- **Found:** ordinary tiles are not pooled. Special-gem effects are.
- **Next:** pool tiles only if section 5 shows a real cost.

#### PERF-004 The effect pool is built on first use
*Confirmed mechanism, unknown cost.*
- **Found:** the first special gem creates 44 objects and their parent in the middle of a move.
- **Next:** if a hitch is measured, find its cause first. Shaders, materials or audio may also load at that moment.

#### PERF-005 Rendering settings may cost more than the look needs
*Editor numbers only. GPU saving unproven.*
- **Found:** in the Editor the clip mask changed draw calls from 88 to 32 and SetPass calls from 20 to 27. Tiles use a lit material, and HDR is on without post-processing.
- **Next:** test each setting separately on a phone. The approved look must not change.

#### PERF-006 Art is loaded uncompressed
*Estimate only.*
- **Found:** image sizes add up to about 48 MiB. Uncompressed import is deliberate and tested. How much is in memory at once is unknown.
- **Next:** measure first. Loading only the active HUD tier would conflict with keeping hidden tiers in sync, so it needs strong evidence.

#### PERF-007 Native code is the largest part of the bundle
*Bundle measured. Download size unknown.*
- **Found:** compressed sizes in the Release E bundle: native libraries 25.2 MiB, debug symbols 20.4 MiB, content 15.4 MiB, `classes.dex` 2.3 MiB. These are not what a player downloads.
- **Next:** read the real size in Play Console before considering stronger code stripping.

### Feature and product

Features are frozen. These are ideas to weigh against player feedback.

#### FEAT-001 Swapping two Spectrum Cores adds little
*Design limitation, not a bug.*
- **Found:** neither core gets a colour from the other, so both choose the most common colour. This follows the documented rule that pairs have no bonus. On 2,000 generated boards with two neighbouring cores:

  | Choice | Normal gems cleared at once (average) |
  |---|---:|
  | Both cores together | 14.18 |
  | One core with its best normal neighbour | 13.82 |

  On 84% of the boards, one core alone cleared just as many. Later cascades and the level goal were not counted.
- **Hints:** a pair of special gems ranks just below a move that completes the goal, so the hint suggested the pair on every board. These boards had no goal set.
- **Unknown:** how often two cores meet in real play, and what players expect.
- **Next:** find out both. A change also affects hints, visual effects and balance, and needs ENG-003.

#### FEAT-002 Nothing explains the special gems
- **Found:** the only guidance is the hint after five idle seconds.
- **Next:** start with an optional help page. One-time cards that need saved flags are not necessary at first.

#### FEAT-003 Score is not kept
- **Found:** the score is shown but never saved.
- **Next:** after level replay exists, save a best score per level. Decide on stars separately: a star for moves left could reward the same thing as the celebration bonus.

#### FEAT-004 Finished levels cannot be chosen
- **Found:** after the last level, Play Again starts at level 1.
- **Next:** let players replay unlocked levels. This does not need stars. Keep the highest unlocked level and the Back button behaviour.

#### FEAT-005 Every level has the same objective
- **Found:** twenty levels, one colour each, 18 to 35 gems and 20 to 30 moves.
- **Next:** if feedback asks for variety, add one second type only. It affects scoring, hints, Wisp targeting, the HUD and the simulator.

#### FEAT-006 Difficulty has not been checked with people
- **Found:** the twenty levels were tuned by three simulated player types. No human results exist for them.
- **Next:** closed testing is active now, so ask testers voluntarily: highest level reached, levels failed more than three times, and where they stopped. No analytics SDK is needed.
- **Check:** compare the answers with the simulated results before changing any number.

#### FEAT-007 Retrying a level repeats the same board
- **Found:** each level has one fixed seed. That helps players learn a level and helps us replay bugs, but a player can also get stuck on the same board. See [RefillSeedReuse.md](../KnownIssues/RefillSeedReuse.md).
- **Next:** only if testers notice. Every extra seed needs its own balance check.

#### FEAT-008 A reshuffle happens without a message
- **Found:** when no move is left, the board is replaced at once.
- **Next:** a short message, if testers are confused by it.

#### FEAT-009 Few accessibility options
- **Found:** each gem colour has its own inner mark. The final gems were checked in Editor captures in grayscale and with simulated protan, deutan and tritan vision, including the smallest 47 px goal icons. Readability on a real phone is not confirmed. Hints and strong motion cannot be turned off.
- **Next:** check the marks on a phone, then consider settings for hints and reduced motion. The completed art check does not need repeating.

#### FEAT-010 Sounds of the same kind cut each other off
- **Found:** special effects have one audio source and all other cues share a second. A new cue stops the previous one on its source. This is intentional, and no listener has complained.
- **Next:** listen on the phone first.

#### FEAT-011 More music
- **Found:** one track plays everywhere. Two unused demos exist.
- **Next:** only if listeners get tired of the loop.

#### FEAT-012 Vibration
- **Found:** none today.
- **Next:** if wanted, it needs a setting, testing on a phone and a check that no permission is added.

#### FEAT-013 Leaving the app can lose a level attempt
- **Found:** only the next level is saved. If Android closes the app, the attempt is lost.
- **Next:** ask testers whether it happens. Restoring an attempt needs versioned save data, exact replay and app-lifecycle tests.

#### FEAT-014 More levels
- **Found:** adding levels is mostly data, with two consequences. A saved value of 20 means "campaign complete" today; with 30 levels it would mean "level 21 is next". Some tests also expect exactly twenty levels.
- **Next:** decide what players who already finished should see. A second objective type is optional.

#### FEAT-015 Obstacles
- **Found:** `Board` stores one tile type per cell.
- **Next:** speculative. It needs a second layer per cell and affects matching, gravity, hints, targeting and refill.

#### FEAT-016 Board shapes and holes
- **Found:** almost every board rule and view assumes a full rectangle.
- **Next:** speculative, and larger than it looks.

#### FEAT-017 Unique effects for special pairs
- **Found:** a pair simply fires both effects.
- **Next:** try FEAT-001 first. Do not commit to a full set of combinations.

#### FEAT-018 Long-term progression
- **Found:** the campaign ends after level 20.
- **Next:** speculative. A map or themes is hard to justify for twenty levels without evidence that players return.

### Documentation and engineering

#### ENG-001 README
The README was published on 2026-12-24 with a diagram, screenshots, an animation and a description of how AI was used. See [MissingReadme.md](../KnownIssues/MissingReadme.md).

#### ENG-002 Architecture overview
- **Found:** the README explains the layers and one move from touch to unlock.
- **Next:** add only what is missing: who owns what, which rules must always hold, and what happens on failure.
- **Check:** every statement points to a current class.

#### ENG-003 The balance simulator is not in version control
- **Found:** the tool behind all twenty levels exists only as local files, in three versions. The corrected goal-aware version is the right starting point. The first version matched the rules of its time, and its win rates were reproduced exactly. It kept playing after a level had ended, on purpose, so only its count of board recoveries changed later.
- **Next:** add it under a tools folder outside `Assets/`, with:
  - relative paths to the Core source and a stated SDK version;
  - a check that its level list matches the game;
  - the player models, their limits and the seed ranges;
  - a small quick run with expected results, and instructions for the full 120,000 attempts.
- **Watch:** Core has changed since the recorded results, so compatibility must be shown, not assumed. The analysis script expects several old result files and needs adapting. Large result files stay out of Git.
- **Limit:** the models approximate immediate value. They do not play like people or use hints.
- **Check:** a clean checkout reproduces the recorded level 1 and level 20 results.

#### ENG-004 Release files and evidence are not in the repository
- **Found:** accepted bundles, debug symbols and result files are too large for Git. Symbols are needed to read later crash reports.
- **Next:** confirm that a verified backup exists and can be restored.

#### ENG-005 No automatic checks
- **Found:** tests run only when someone opens Unity. The Core tests can run without it.
- **Next:** a small workflow that runs the Core tests for pushes and pull requests:
  - compile the real source files, not copies, and keep Core and its tests in separate assemblies if practical;
  - pin the SDK, packages and actions, and use read-only permissions;
  - fail if no tests are found, and keep the result file;
  - compare once with Unity's 582 cases, three of which share a name with another case.
- **Also needed:** `.gitignore` excludes every `.csproj`, so the new project needs a narrow exception.
- **Check:** a deliberately broken rule on a branch fails the check.

#### ENG-006 The release build is a manual procedure
- **Found:** builds follow a written procedure, and recent builds changed four settings files that had to be restored. See [McpAndroidBuildSubtarget.md](../KnownIssues/McpAndroidBuildSubtarget.md).
- **Next:** a tracked script that checks version, target and options before a build. It must not handle signing secrets.

#### ENG-007 Some documents are out of date
- **Found:** examples are `ColourOnlyGems.md`, written before the gem marks, `TallScreenComposition.md`, still marked as deferred, and older role and checklist text in `PLAN.md`.
- **Next:** correct the statuses, mark phase files as history and add a short index. Keep the known limit that a 640-unit card overflows a simulated 544-unit safe area. Delete nothing.
- **Check:** every known-issue status matches the code.

#### ENG-008 Some installed packages may be unused
- **Found:** the game code uses only UGUI, TextMeshPro, Input System and URP. The manifest lists more, including one experimental package. Being listed does not mean a package ships in the game or is useless to the Editor.
- **Next:** check dependencies and build contents before removing anything.
- **Check:** clean import, full regression and a permission comparison.

#### ENG-009 Large files in Git
- **Found:** the audio source files add about 32 MB. The repository size is acceptable today.
- **Next:** decide how to store large audio before adding more. No history rewrite.

#### ENG-010 UI tests depend on private field names
- **Found:** 263 lookups by name. A shared helper already exists; the repeated names are the problem.
- **Next:** keep fragile names in one place when those tests are next edited. Splitting the file alone would not help.

#### ENG-011 Scene tests depend on the Editor window
- **Found:** with a wrong Game view size, some tests fail as if the game were broken. The README and [SceneTestsGameViewDependency.md](../KnownIssues/SceneTestsGameViewDependency.md) state the required setup.
- **Next:** consider a clear check in the tests that depend on it, not in all of them.

#### ENG-012 A few tests check less than they appear to
- **Found:** `BoardBootstrapCelebrationTests.cs:499` accepts any exception text, although the test also checks the final state. The hint comparison test asks the planner for moves in both runs, so it shows only that the hint view changes nothing.
- **Next:** name the expected exception when those tests are next edited.

#### ENG-013 The store page may describe an older game
- **Found:** the store screenshots in the repository are from Release C. What the live page shows was not checked.
- **Next:** read the live page first. Then update text and images if they do not match 0.2.0.

#### ENG-014 Play protection, telemetry and Data Safety answers
- **Found:** publication to Closed testing is recorded in the [release ledger](../Release/RELEASE_LEDGER.md). The protection and telemetry settings for code 6 and the live Data Safety answer are not.
- **Next:** read each page in Play Console. A control that is missing is recorded as "not shown - state unverified", never as off. Give the final Data Safety answer after that, ENG-017 and the phone check.

#### ENG-015 Gameplay video
- **Found:** the README has screenshots and one animation from the Editor.
- **Next:** 60 to 90 seconds recorded on a phone, with sound.

#### ENG-016
Reserved. Not part of the engineering backlog.

#### ENG-017 Confirm which file Play published
- **Found:** the published code 6 has not been compared with the accepted build.
- **Next:** compare the release and bundle details in Play Console with the ledger. A file that Play delivers to a phone is processed and signed again, so its hash will not equal the uploaded bundle's.

#### ENG-018 Keep the algorithm checks reproducible
- **Found:** section 4 quotes results from programs that are not in the repository.
- **Next:** add them with a short method note, possibly beside ENG-005, or remove the numbers.

#### ENG-019 Record closed-test progress
- **Found:** the [release ledger](../Release/RELEASE_LEDGER.md) recorded five opt-ins on 2026-12-24. How many qualify under the [Closed Testing cohort rules](../Release/ClosedTestCohort.md) remains unverified. The project excludes owner-controlled accounts and requires at least 12 eligible testers to stay opted in continuously for the 14 days before applying for production access.
- **Next:** record counts, dates and summarized feedback. Never store names or addresses in the repository.

#### ENG-020 Check that a fresh clone works
- **Found:** development uses a local copy of the MCP for Unity package, while a fresh clone downloads it. This changes `packages-lock.json` on first open.
- **Next:** open a fresh clone, let it import and run the tests once.

## 7. Not assessed

- Anything on a phone: speed, memory, heat, sound, touch comfort and appearance.
- Current Play Console settings and the live store page.
- Whether people find the twenty levels fun or fair.
- The cause of the Restart failure and the interrupted test runs.
- The quality of every individual test.
- Whether each unused-looking package can be removed.
- Rebuilding art and audio on another machine.
