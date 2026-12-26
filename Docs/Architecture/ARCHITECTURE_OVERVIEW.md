# Galaxplode architecture

Release E · 0.2.0 (6) · 26 December 2026

The [logical board](../../Assets/Scripts/Core/Board.cs) is authoritative. A gem can still be shrinking on screen after its cell has been cleared. To explain a move, inspect the board and the resolution step that produced the animation.

## Assembly boundary and ownership

[Match3.Presentation](../../Assets/Scripts/Presentation/Match3.Presentation.asmdef) references [Match3.Core](../../Assets/Scripts/Core/Match3.Core.asmdef). Core sets `noEngineReferences` and has no dependency on Presentation. It defines legal swaps, matches, special effects, board mutations, scoring and outcomes. Presentation chooses **when** to run those steps, waits for animations and coordinates navigation.

```mermaid
flowchart TD
    subgraph P["Match3.Presentation"]
        Flow["GameFlowController"] -->|starts a level| Boot["BoardBootstrap"]
        Boot -->|initializes| Input["BoardInputController"]
        Boot -->|creates| Runner["BoardResolutionRunner"]
        Input -->|resolves valid swaps| Runner
        Input -->|animates swaps| View["BoardView"]
        Runner -->|animates rounds| View
    end
    subgraph C["Match3.Core"]
        Rules["Match and special rules"] -->|inspect| Board["Board"]
        Resolution["BoardResolution"] -->|updates| Board
        Progress["LevelProgress"]
    end
    Input -->|attempts swap| Board
    Runner --> Rules
    Runner --> Resolution
    Boot -->|applies move result| Progress
```

[SampleScene](../../Assets/Scenes/SampleScene.unity) supplies serialized references. Two components use manual dependency injection to connect the scene to each level.

- [GameFlowController](../../Assets/Scripts/Presentation/GameFlowController.cs) binds the menu, HUD, Settings and confirmation callbacks. It selects a [catalog entry](../../Assets/Levels/InitialLevelCatalog.asset), owns navigation and saves wins. Opening Settings during idle play disables board input while retaining the session and selection.
- [BoardBootstrap](../../Assets/Scripts/Presentation/BoardBootstrap.cs) owns the session. It creates the board, a private opening snapshot, `LevelProgress` and the runner. It passes the same board to input, resolution and hints. On `BoardRoot`, [BoardView](../../Assets/Scripts/Presentation/BoardView.cs) maintains the cell-to-`TileView` mapping and animates the changes.

## One valid move

A tap selects on release. A second tap or a swipe past the threshold can start a swap. [BoardInputController](../../Assets/Scripts/Presentation/BoardInputController.cs) checks that input is available and both cells are in bounds and occupied. It locks before `Board.TrySwapAdjacent` and unlocks immediately if the cells are not neighbours.

```mermaid
sequenceDiagram
    participant I as Input
    participant C as Core
    participant V as BoardView
    participant R as Resolution runner
    participant B as Bootstrap
    I->>C: Swap cells and analyse the resulting board
    I->>V: Animate the forward swap
    I->>R: Resolve the accepted move
    loop Each matching round
        R->>C: Find matches and choose special placements
        R->>C: Clear cells and place specials
        R->>V: Animate clears and show new specials
        R->>C: Apply gravity
        R->>V: Animate falls
        R->>C: Refill
        R->>V: Animate spawns
    end
    R-->>I: One result after the final empty scan
    I->>B: Report the whole move while locked
    B->>C: Apply score, goal and move cost, then evaluate outcome
    opt Still playing
        B->>C: Recover if no legal move remains
    end
    B-->>I: Return after handling the result
    I->>I: Clear selection and release the move lock
```

The diagram follows a normal match. For two normal gems, [SwapValidator.Analyze](../../Assets/Scripts/Core/SwapValidator.cs) requires a match at a swapped cell. An invalid adjacent swap still animates forward. Input then reverses the swap on the board and animates back without spending a move.

**A swapped special changes the first scan.** [SpecialEffects.Plan](../../Assets/Scripts/Core/SpecialEffects.cs) plans the chain on the intact post-swap board. Wisps favour the objective colour only while planned clears leave a shortfall. The [runner](../../Assets/Scripts/Presentation/BoardResolutionRunner.cs) plays the chain before clearing its footprint. [MatchFinder.Analyze](../../Assets/Scripts/Core/MatchFinder.cs) then finds surviving patterns. [SpecialCreationRules](../../Assets/Scripts/Core/SpecialCreationRules.cs) favours the swap positions on the first scan only. Refills can start further cascades.

Bootstrap calls [LevelProgress.ApplyValidMove](../../Assets/Scripts/Core/LevelProgress.cs) once for all rounds. It charges one move, scores normal gems cleared and caps collection at the goal. Completing the goal wins even on the last move. Otherwise, zero moves means a loss. Only a continuing level gets [dead-board recovery](../../Assets/Scripts/Core/DeadBoardRecovery.cs). If Core replaces tiles in place, Bootstrap redraws without changing progress.

## Ending or replacing a session

On a win or loss, Bootstrap disables board input and calls `GameFlowController.HandleLevelEnded` before the move unlocks. Flow saves a win before the first celebration step. **Releasing the move lock does not enable play on a finished level.**

- **Skip** or the six-second timeout fast-forwards the same celebration logic. Up to two activation passes share a 24-round limit. Only a completed [CelebrationRun](../../Assets/Scripts/Presentation/CelebrationRun.cs) can add the bonus. A failed run still allows the winning outcome to appear.
- **Replacement** refuses a locked move. `StartLevel` prepares the next logical session before replacing the old one. Replacement or teardown cancels an outstanding celebration without awarding its bonus or revealing its outcome. A render failure after replacement has no automatic rollback.
- **Persistence** uses local `PlayerPrefs`. [ProgressionStore](../../Assets/Scripts/Presentation/ProgressionStore.cs) keeps the highest next-level index in `Match3.Progression.v2`, with the catalog count indicating completion. An unfinished board is lost on process exit. [GameSoundEffects](../../Assets/Scripts/Presentation/GameSoundEffects.cs) and [GameMusic](../../Assets/Scripts/Presentation/GameMusic.cs) use separate [SoundPreference](../../Assets/Scripts/Presentation/SoundPreference.cs) keys. If the Music preference is missing or invalid, it takes the saved Sound setting once. Subsequent changes are independent.

## Replaying a level

`BoardBootstrap.StartLevel` recreates the streams on each attempt. [BoardGenerator](../../Assets/Scripts/Core/BoardGenerator.cs) tries up to ten opening seeds, starting at the level seed and incrementing until the board has no matches and at least one legal move.

| Consumer | Source of randomness |
|---|---|
| Refills and dead-board recovery | A fresh `System.Random` starts at the original level seed. Only a dead board consumes recovery seeds. After ten failed candidates, recovery copies the opening snapshot. |
| Wisp targeting | The runner uses a separate stream seeded with `seed ^ 0x5EED1234`. One draw chooses among eligible targets, zero if none exist. |
| Celebration conversions | Bootstrap uses `seed ^ 0x0CE1EB8A` for positions and orientations. Subsequent celebration rounds still use the runner's refill and targeting streams. |

[Hints](../../Assets/Scripts/Core/MoveHintPlanner.cs) evaluate copies without random draws. Visual effects consume the plan. Letting either advance gameplay streams would make later moves depend on idle time or frame timing. Replay assumes the same rules, palette order, inputs and compatible random implementation. It is not a cross-version save format.

## Engineering trade-offs

| Decision | Reason | Benefit | Cost |
|---|---|---|---|
| Pass dependencies explicitly | One scene owns the components | Tests can substitute stores and callbacks | Scene references require validation |
| Sequence rounds in Presentation | Animation needs intermediate states | Core operations stay testable in isolation | A standalone simulator must mirror the order |
| Use one move lock | Only one move may mutate the board | Input and navigation wait for settlement | An [ordinary move exception](../KnownIssues/LockedAfterException.md) can strand the lock |
| Reuse the level seed for refill | Preserve tuned level balance | Reproducible retries | Early random values can repeat |
| Plan a chain before clearing | Every effect needs its original targets | Animation and removal agree | The plan retains intermediate data until playback |

## Evidence and limits

The [23 December 2026 regression](../Phases/PHASE18_EXECUTION.md) at `ef12ca4` passed **1,556 tests** with zero failures. EditMode passed 950 cases, including 582 [Core rule tests](../../Assets/Tests/EditMode/) and 368 [Presentation tests](../../Assets/Tests/EditMode/Presentation/). [PlayMode](../../Assets/Tests/PlayMode/) passed 606 cases, including simulated touch, scene flow and celebration failures. Three explicit frame-timing checks were skipped.

The same 582 Core tests also pass [outside Unity](../../Tools/CoreTests/README.md), where they were matched by name to that run. Six of them form three pairs that share a name in Unity's results, so those could only be matched as pairs.

[Core CI](../../.github/workflows/core-ci.yml) runs these tests, the algorithm checks and a quick balance check on GitHub for every push to `main`. It has [passed on healthy code](https://github.com/tugayapucu/Match3-Tugay/actions/runs/51984382866) and [failed on a deliberately broken match rule](https://github.com/tugayapucu/Match3-Tugay/actions/runs/51986621639). That failure proves the Core test step; failures of the other checks were shown only locally. Only a Windows runner has been used, and Linux is untested. Core CI does not replace the Unity regression or checks on a phone.

The [release ledger](../Release/RELEASE_LEDGER.md) tracks outstanding device checks. Editor results cannot establish touch comfort, audio continuity or sustained phone performance. See the [engineering assessment](../Reviews/ENGINEERING_ASSESSMENT.md) for evidence and the [backlog](../BACKLOG.md) for current priorities and status.
