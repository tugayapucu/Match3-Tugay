# Galaxplode balance simulator

Reproduce the [Phase 18.6 Step 1](../../Docs/Phases/PHASE18_EXECUTION.md) balance measurements for the twenty-level campaign. These are **simulated first-attempt win rates**. They describe three fixed policies on seeded boards. They cannot establish how often people win.

## Run from a clean checkout

Use the .NET 10 SDK, including the .NET 10 runtime. The recorded SDK was 10.0.401. Verification used that SDK and Microsoft.NETCore.App 10.0.12 on Windows. The project uses the SDK's latest stable C# language version and compiles [Core](../../Assets/Scripts/Core/) directly. No Unity installation, licence, Presentation assembly, NuGet package, Python installation or private archive is required.

Start at the repository root. Keep the tool directory as the working directory for all commands.

```sh
cd Tools/BalanceSimulator
dotnet build -c Release
dotnet run -c Release --no-build -- quick
```

The quick check should print **499/600 wins**, **1** dead-board recovery and **Exact match.** Repeating it should give the same SHA-256. Rebuild after source edits.

```sh
# Levels 1 and 20 at the historical sample size
dotnet run -c Release --no-build -- endpoints

# Complete objective-aware experiment C
dotnet run -c Release --no-build -- full

# Corrected control B with the Release D targeting rule
dotnet run -c Release --no-build -- control
```

| Mode | Levels | Bot seeds per model and level | Attempts | Wins | Recoveries |
|---|---|---|---:|---:|---:|
| quick | 1–20 | 1000–1009 | 600 | 499 | 1 |
| endpoints | 1 and 20 | 1000–2999 | 12,000 | 10,051 | 51 |
| full | 1–20 | 1000–2999 | 120,000 | 102,360 | 394 |
| control | 1–20 | 1000–2999 | 120,000 | 100,934 | 409 |

Each run replaces its own ignored `results/<mode>.tsv`. Attempts run in parallel and are written in catalog, model (Expert, Casual, Novice) and run order. The tool compares the SHA-256 of the entire UTF-8 file (no BOM, CRLF, including the header) with [expected.sha256](expected.sha256). Exit 0 means an exact match, 1 a failed preflight or digest mismatch, 2 invalid arguments. Investigate a difference before changing the fixture.

## What is checked

[Catalog.cs](Catalog.cs) retains the experiment's fixed configuration. Every command first checks all 20 entries of [InitialLevelCatalog.asset](../../Assets/Levels/InitialLevelCatalog.asset). Position identifies the level. The serialized inputs are move limit, normal colour, collection target and seed. [LevelDefinition](../../Assets/Scripts/Presentation/LevelDefinition.cs) has one objective type, collecting that colour.

The tool checks [SampleScene](../../Assets/Scenes/SampleScene.unity) for the catalog GUID and bootstrap reference, 8×8 dimensions, ordered palette (Red, Green, Blue, Yellow, Purple, Orange) and 100 points per normal clear. These are narrow checks of the current serialized fields. A change to Unity's serialization format may require review even when the values are unchanged.

Each command also replays the historical ten swaps from [the seed-93 fixture](../../Assets/Tests/PlayMode/BoardBootstrapTests.cs) without a goal preference. It checks the exact dead board, 33 normal clears, three Red and no legal move before recovery.

## How an attempt works

- [BoardGenerator](../../Assets/Scripts/Core/BoardGenerator.cs) tries the level seed through seed + 9 until it finds a playable opening. Each attempt copies the opening for recovery. Refill starts a separate `System.Random` at the original level seed even if the opening needed a retry.
- [Sim.cs](Sim.cs) scans rows by increasing Y, then increasing X, right before up. It tries each adjacent pair once on a copy and calls `SwapValidator.Analyze` after swapping. It never spends a move on a rejected swap. This fixed direction matters when the order of the two cells affects placement or activation.
- Normal candidates use immediate matches and planned special creations. Special candidates use the chain's footprint, with zero creation credit. Evaluation shares a fresh `Random(1)` across special candidates in each scan. A predicted Wisp landing can differ from the actual one. Bots see neither future refills nor future cascades and never call the in-game hint planner.
- The bot uses a separate `Random(1000 + run)`, with zero-based run numbers reset for every level and model. All choices and tie-breaks use one uniform draw from the chosen list, even for a singleton. The same bot seed, inputs, iteration order and compatible random implementation reproduce an attempt.

| Model | Which moves enter the draw |
|---|---|
| Novice | All legal moves |
| Casual | Moves estimated to clear a goal gem, falling back to all legal moves |
| Expert | All moves tied for the highest immediate value of `10 × goal clears + 15 × specials created + normal clears` |

These policies do not learn from retries or model human perception, timing or mistakes. Expert's value ranks moves and is separate from the game's score.

### Resolution and its limits

The simulator repeats the player-move order in [BoardResolutionRunner](../../Assets/Scripts/Presentation/BoardResolutionRunner.cs) and [BoardBootstrap](../../Assets/Scripts/Presentation/BoardBootstrap.cs). Compare these paths whenever the game changes.

1. Apply the chosen swap, validate again and plan initial activations on the intact board. Core handles combinations and chained specials. In C, both evaluation and resolution receive the outstanding goal before the move. A Wisp counts distinct planned goal clears including takeoff before narrowing its eligible targets. The real targeting stream starts at `seed ^ 0x5EED1234` and draws once per available target choice, zero times for an empty pool. B passes no preference on either path.
2. Remove the chain footprint, then analyze surviving matches. Only the first scan favours the swapped cells, even if it finds no match. Clear matches, place creations, apply gravity and refill. Repeat to stability, including after a special-only clear.
3. Collect only normal clears. [LevelProgress](../../Assets/Scripts/Core/LevelProgress.cs) applies the entire move once, including cascades. It caps goal progress and awards points for every normal clear. Completing the goal on the last move wins. Otherwise running out of moves loses.
4. Only a continuing level checks for a dead board. Recovery draws up to ten generation seeds from the refill stream and falls back to the opening snapshot. Won and Lost end the attempt. Victory Celebration happens after the win, so its conversions, extra clears and bonus are excluded.

Sharing Core does not verify Unity input, animations, every possible move sequence, cross-runtime randomness or future changes to Presentation's ordering. The recorded campaign checks these specific seeded trajectories and their output fields.

## Reading the results

Each TSV row includes level, level seed, goal colour, model, zero-based run, recoveries, outcome, moves used and cumulative goal and normal clears. Histories start at move zero and extend to move 45 by repeating the terminal counts. Raw goal totals retain overshoot. The median is the upper middle winning move after sorting. The mean includes losses. Maximum score is measured at the terminal move before any bonus.

| Level | Model | Wins / 2,000 | Rate | Median winning move | Mean moves | Max score | Recoveries |
|---|---|---:|---:|---:|---:|---:|---:|
| 1 | Expert | 2,000 | 100% | 7 | 6.5605 | 11,700 | 0 |
| 1 | Casual | 2,000 | 100% | 8 | 8.1690 | 13,200 | 0 |
| 1 | Novice | 2,000 | 100% | 9 | 9.4605 | 13,600 | 0 |
| 20 | Expert | 1,978 | 98.90% | 19 | 19.4680 | 23,300 | 3 |
| 20 | Casual | 1,459 | 72.95% | 25 | 25.7250 | 22,600 | 11 |
| 20 | Novice | 614 | 30.70% | 27 | 28.9490 | 25,400 | 37 |

The old analysis estimated campaign attempts by summing `1 / win probability` over levels for each model. Expected moves with retries similarly sum `mean moves / win probability`. Use unrounded rates. These estimates assume independent attempts on fixed levels.

## Historical provenance

The [engineering assessment](../../Docs/Reviews/ENGINEERING_ASSESSMENT.md) describes the original local-only tooling. The three revisions below used the same `levelsim.csproj`. Each final campaign had 20 levels × 3 models × 2,000 plays. Earlier seed screening (400–1999, up to 14 candidates per colour, 600 plays per retained seed and model) was a separate tuning exercise.

| Local source | Core used | Protocol |
|---|---|---|
| Phase 18.5 Step 3 (A) | `e9b2cf5`, last Core change `c0b9e92` | Six built-in levels plus fourteen supplied to the command. No goal preference. Played 45 moves to evaluate alternative limits afterwards. |
| Phase 18.6 Step 1 initial (D in the analysis) | Work on `5944bee` matching `eb74fc5` before the default-preference validation guard | Goal-aware targeting in evaluation and play. Still observed 45 moves. |
| Phase 18.6 Step 1 corrected (B and C) | All 25 archived Core hashes match `eb74fc5` | Fixed catalog, terminal stop and in-session recovery only. B is the control and C the objective-aware reference. |

For all 120,000 paired rows in each comparison, A and B agree through the terminal move, as do D and C. The old 45-move windows counted 1,220 and 1,204 recoveries respectively, including post-terminal work. Use 409 and 394 for the corrected sessions. The later celebration-budget experiment used a separate fork.

The port keeps the corrected player policies, scan order, random streams and TSV format. It delegates move accounting to Core instead of manually testing the target and move cap. The single-run summaries replace the relevant calculations in `common.py` and `abc.py`, which previously required multiple archived inputs. Historical search and tuning commands are excluded.

The full and control fixtures are the SHA-256 values of the original decompressed `final20-experiment.tsv.gz` and `final20-control.tsv.gz`. Quick keeps the experiment header and rows with `run < 10`. Endpoints keeps the same header and all L1 and L20 rows in original order. No archived input is needed at runtime.

| Original file | SHA-256 before migration |
|---|---|
| A · Sim.cs | `17db1fe64d6721a520b2212c6a601b911232e21602e861f322fc4c31c6ffcc50` |
| D · Sim.cs | `187358d7f162adb46f8a5bbcf12f6c1d9d74a123f3517e2307c604c8baab5ddc` |
| B/C · Sim.cs | `86285774fb4f7428b22276693ae12a3e14f6432160644e39d981ac945dbae307` |
| levelsim.csproj | `223cf2a1255cfbc211d2b9a6ed87d837e5efd985b844a8a46aa855c6ff968a4e` |
| common.py | `f7490c18409f9499c2efb7c04e7087d004fc5d377ee6754a2d82ae9b3f2422b8` |
| abc.py | `2108b4426370276ad9c9e70e7d9a16ec2df01fc297ee60b6f4356a292ff24049` |
