# Galaxplode

[![Core CI](https://github.com/tugayapucu/Match3-Tugay/actions/workflows/core-ci.yml/badge.svg?branch=main)](https://github.com/tugayapucu/Match3-Tugay/actions/workflows/core-ci.yml)

![Galaxplode store artwork: the game title beside a Spectrum Core gem](Docs/Art/Store/FeatureGraphic-1024x500.png)

Galaxplode is a space-themed match-3 puzzle game for Android, made with Unity 6 and C#. It has twenty levels, four special gems and offline play, with no accounts, ads or purchases.

The game rules are a separate C# library with no reference to Unity. Unity code handles input, animation, sound and menus.

Version 0.2.0 is in **Closed Testing** on Google Play. It is not publicly released.

<p align="center">
  <img src="Docs/Media/main-menu.png" width="32%" alt="Main menu: the Galaxplode title above Play, Settings and Privacy Policy buttons, over a background of planets and stars">
  <img src="Docs/Media/level-8-move-hint.png" width="32%" alt="Level 8: an eight by eight board of coloured gems, with two neighbouring gems circled as a suggested move">
  <img src="Docs/Media/level-complete.png" width="32%" alt="Level Complete card over the dimmed board, showing the final score and the Next Level and Menu buttons">
</p>
<p align="center"><sub>Main menu, a move hint on Level 8, and a completed level.</sub></p>

The screenshots and animation on this page were captured in the Unity Editor while version 0.2.0 was being developed, not on a phone. The wins and the chain reaction were set up for the capture.

## Gameplay

Swap two neighbouring gems to line up three or more of one colour. Each level asks for a number of gems of one colour within a move limit. Bigger matches create special gems:

| Special gem | Made from | Effect |
|---|---|---|
| Beam Crystal | Four in a line | Clears a full row or column |
| Wisp | A 2×2 square | Clears a small cross, then flies to another gem |
| Nova Gem | Two crossing lines: an L, T or plus shape | Clears a 5×5 area |
| Spectrum Core | Five or more in a line | Clears every gem of one colour |

Special gems can set each other off. The rules follow familiar match-3 conventions. In the code they are, in the same order, `HorizontalRocket` or `VerticalRocket`, `Propeller`, `TNT` and `LightBall`.

<p align="center">
  <img src="Docs/Media/special-gem-chain.gif" width="360" alt="Animation: a Beam Crystal fires along its row and sets off a Nova Gem and a Wisp. The Nova Gem's blast ring expands, the Wisp flies to a red gem, then the cleared gems disappear and the rest fall">
</p>
<p align="center"><sub>One swap: a Beam Crystal sets off a Nova Gem and a Wisp. Normal speed; the clip ends before new gems arrive.</sub></p>

### Victory celebration

Winning with moves to spare starts a short celebration:

- Up to 12 unused moves each turn a random ordinary gem into a Beam Crystal.
- Every special gem on the board then fires for bonus points.
- Each unused move that was not converted adds a flat 100 points.
- The player can skip the animation and keep the same bonus.

<p align="center">
  <img src="Docs/Media/victory-celebration.png" width="260" alt="Victory celebration on Level 1: Beam Crystals across the board and a Galactic Bonus banner reading plus 12 Beams, plus 700 points, beside a Skip button">
</p>
<p align="center"><sub>19 moves left: 12 become Beam Crystals and the other seven add 700 points.</sub></p>

### Other features

- **Move hints:** after five idle seconds, the game suggests one legal move.
- **Screen sizes:** three HUD layouts adapt to the phone's safe area.
- **Sound and Music:** each has its own saved setting.
- **Progress:** the next unlocked level is saved on the device.

## Technical highlights

- **Rules without Unity.** The [`Match3.Core`](Assets/Scripts/Core/Match3.Core.asmdef) assembly sets `noEngineReferences`, so the compiler rejects any Unity call in the rules.
- **One definition of a legal move.** [`SwapValidator`](Assets/Scripts/Core/SwapValidator.cs) decides for player moves, hints and the check for boards with no moves left. A hint can never suggest a swap the game refuses.
- **Special gems are planned before anything changes.** [`SpecialEffects.Plan`](Assets/Scripts/Core/SpecialEffects.cs) works out the whole chain on a stable board. The view then animates that plan.
- **Goal-aware Wisp.** A Wisp prefers a gem the level still needs, and stops preferring that colour once the current chain already clears enough.
- **Repeatable randomness.** Refills, Wisp targets and the celebration each use their own seeded generator, so a celebration can never change how a level plays.
- **Predictable hints.** [`MoveHintPlanner`](Assets/Scripts/Core/MoveHintPlanner.cs) ranks legal moves without using randomness, and counts only results that are certain.
- **A celebration that always ends.** It runs at most 24 rounds and skips itself after six seconds. The win is saved before it starts, and skipping gives the same result as watching.
- **Pooled effects.** Special-gem effects reuse a [fixed pool](Assets/Scripts/Presentation/SpecialEffectVisuals.cs). Ordinary gems are still created and destroyed.
- **Generated audio.** The music and all 16 sound effects are synthesized by [Python scripts](Docs/Audio/README.md) in this repository, without samples.

## Architecture

```mermaid
flowchart TB
    subgraph Presentation["Match3.Presentation (Unity)"]
        direction TB
        Flow["GameFlowController<br/>menus and outcome"] --> Boot["BoardBootstrap<br/>starts each level"]
        Boot --> Input["BoardInputController<br/>touch and input lock"]
        Input --> Runner["BoardResolutionRunner<br/>runs one move"]
        Runner --> View["BoardView<br/>gems and effects"]
    end
    subgraph Core["Match3.Core (plain C#)"]
        direction TB
        Rules["SwapValidator, MatchFinder,<br/>SpecialEffects, BoardResolution"] --> State["Board, LevelProgress"]
    end
    Presentation -->|"calls the rules, reads the board"| Core
```

The arrow between the two only points one way: Core never refers to Presentation.

One move, from touch to unlock:

1. A tap or swipe picks two neighbouring cells, and input locks.
2. The swap is applied to the `Board`. If `SwapValidator` rejects it, the swap is undone.
3. Special gems in the swap fire as one planned chain.
4. Matches clear, new specials appear, gems fall and new ones arrive. This repeats until the board is stable.
5. `LevelProgress` updates moves, score and goal once for the whole move. If no legal move is left, the board is replaced.
6. Input unlocks.

Core decides every gameplay outcome. Presentation calls the Core steps in order and animates what they return:

- **Swaps, matches, falls and refills:** the `Board` changes first, then the view follows.
- **Special-gem chains:** the view plays the finished plan, then the gems are removed from the `Board`.

Presentation controls when things are shown. It does not decide gameplay rules.

Where things are:

- `Assets/Scripts/Core/`: game rules
- `Assets/Scripts/Presentation/`: input, views, audio and menus
- `Assets/Levels/`: the twenty levels, as data
- `Assets/Tests/`: EditMode and PlayMode tests
- `Docs/`: plans, known issues, release and art records

## Testing

The last full regression ran on 23 December 2026 at commit `ef12ca4`. It used Unity 6000.5.10f1 on Windows, with Android as the active build target and a 1080×1920 Game view:

| Suite | Passed | Failed | Skipped |
|---|---:|---:|---:|
| EditMode | 950 | 0 | 0 |
| PlayMode | 606 | 0 | 3 |
| **Total** | **1,556** | **0** | **3** |

The three skipped tests measure real frame timing and are only run by hand.

The number matters less than what the tests catch:

- Rule tests cover matches, chains, gravity, refills and boards with no moves left.
- Replays with fixed seeds show that a level plays the same way every time.
- Scene tests play the real scene with simulated touches sent through Unity's Input System.
- Failure tests interrupt the celebration and check that the game recovers.

Passing tests do not prove that the game is fun, fast or free of bugs.

### Automatic Core checks

The table above is a recorded Unity run made on a local machine. Separately, [Core CI](.github/workflows/core-ci.yml) runs on GitHub for every push to `main`, [without Unity](Tools/CoreTests/README.md):

- the 582 Core test cases, which are also part of the EditMode suite;
- match and legal-move checks against separately written code on 46,000 boards;
- a repeatable balance check of 600 simulated level attempts.

The badge at the top shows the latest result on `main`. To confirm that the check can fail, one match rule was broken on a temporary branch, and [that run failed](https://github.com/tugayapucu/Match3-Tugay/actions/runs/51986621639) as intended. Core CI does not run Unity or PlayMode tests, build the Android app or test on a phone. It has only been run on Windows.

## Getting started

You need:

- Unity **6000.5.10f1**;
- Git, because one package is downloaded from GitHub;
- Unity's Android Build Support module, to build for Android or to repeat the official test run.

To play in the Editor:

1. Clone the repository and open the folder in Unity Hub.
2. Open `Assets/Scenes/SampleScene.unity`.
3. Set the Game view to 1080×1920 portrait and press Play.

On first open, Unity updates `Packages/packages-lock.json`. This is expected: the development machine uses a local copy of the [MCP for Unity](https://github.com/CoplayDev/unity-mcp) package, and a fresh clone downloads it instead.

To run the tests under the same conditions as the official regression:

1. In **File > Build Profiles**, make Android the active platform and wait for the import to finish. Some tests check Android import settings only on this target.
2. Set the Game view to [1080×1920](Docs/KnownIssues/SceneTestsGameViewDependency.md). Switching platform can change it.
3. In **Window > General > Test Runner**, run EditMode, then PlayMode. Keep the Editor in front during PlayMode.

Signing keys and release bundles are not in the repository. Read the [Android texture note](Docs/KnownIssues/McpAndroidBuildSubtarget.md) before building through MCP.

## Selected engineering decisions

| Decision | Why | Cost |
|---|---|---|
| Core decides outcomes, Presentation animates them | Animation timing cannot change a result | The view must be given every change and every chain plan |
| One simple input lock instead of a state machine | Only one place locks and unlocks ([decision record](Docs/Decisions/Phase8-InteractionState.md)) | Must be revisited if more states appear |
| Configuration is checked and the new logical session prepared before the current one is replaced | A bad setting is reported while the current level is still intact | Not a full rollback: an error while drawing the new board is not undone |
| Fixed seed for each level | Levels can be balanced and bugs replayed | A retry gives the same opening and refills |
| Manual dependency injection, without a DI container, event bus or tweening library | The project is small enough to pass each object what it needs | Wiring and animation code are written by hand |

Known limits:

- Performance over a long session on a phone has [not been measured](Docs/KnownIssues/FrameRatePolicy.md).
- An unexpected error in the middle of a move would [leave input locked](Docs/KnownIssues/LockedAfterException.md) until the app restarts. No normal way to cause this is known.
- The starting board and the refills [use the same seed](Docs/KnownIssues/RefillSeedReuse.md). The levels are balanced around this, so changing it means rebalancing them.
- Level difficulty was tuned with simulated players and still needs feedback from real ones.

## Project status

- **Version:** 0.2.0 (version code 6).
- **Google Play:** in Closed Testing for invited testers. There is no public download yet.
- **Development:** features are frozen; only confirmed problems and release work are accepted.
- **Privacy:** see the [privacy policy](https://tugaykapucu.com/galaxplode/privacy.html).

## Development Approach

Galaxplode was developed using an AI-assisted engineering workflow. I defined the product requirements, led architectural and technical decisions, evaluated implementations, and managed validation and Android releases.

AI coding agents wrote most of the implementation and contributed extensively to automated testing, documentation, and independent code reviews.

## Documentation

| To find | Read |
|---|---|
| Start here | [Documentation index](Docs/README.md) |
| Session ownership, move resolution and random streams | [Architecture overview](Docs/Architecture/ARCHITECTURE_OVERVIEW.md) |
| Engineering findings and planned work | [Assessment](Docs/Reviews/ENGINEERING_ASSESSMENT.md) and [backlog](Docs/BACKLOG.md) |
| Open and resolved problems | [Docs/KnownIssues](Docs/KnownIssues) |
| Builds, checks and release history | [Release ledger](Docs/Release/RELEASE_LEDGER.md) |
| How the art was made | [Art provenance](Docs/Art/README.md) |
| How the audio was made | [Sound effects](Docs/Audio/README.md), [music](Docs/Audio/Music/README.md) |
| How each phase was planned and built | [PLAN.md](PLAN.md), [Docs/Phases](Docs/Phases) (historical records) |

## Credits and licensing

**Made for this project:** the game code, levels, documentation, art and audio.

- The gem art is AI-assisted artwork, later cleaned up and marked with symbols by script.
- Interface art, backgrounds, effect textures, music and sound effects are generated by scripts in [Docs/Art](Docs/Art) and [Docs/Audio](Docs/Audio).

**Third-party, under their own licences:**

- **Fonts:** [Fredoka](Assets/Fonts/Fredoka/OFL.txt) by Milena Brandão and Hafontia, and [Liberation Sans](Assets/TextMesh%20Pro/Fonts/LiberationSans%20-%20OFL.txt), both under the SIL Open Font License 1.1.
- **Engine and packages:** Unity, the TextMesh Pro files in [Assets/TextMesh Pro](Assets/TextMesh%20Pro), and the packages in [manifest.json](Packages/manifest.json).

This repository has no open-source licence. No permission to reuse the project's own code, art or audio is granted.
