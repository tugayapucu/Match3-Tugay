# Galaxplode documentation

Start with the [project README](../README.md) for gameplay, screenshots and the [Unity setup and test instructions](../README.md#getting-started).

## Current references

| Question | Where to look |
|---|---|
| Who owns the board, and how does a move resolve? | [Architecture overview](Architecture/ARCHITECTURE_OVERVIEW.md) describes Release E, including failure paths and random streams. |
| What evidence supports a change? | [Engineering assessment](Reviews/ENGINEERING_ASSESSMENT.md) explains the findings, measurements and limits of the review. |
| What is open, deferred or complete? | [Backlog](BACKLOG.md) owns item IDs, priority, effort and status. Publication does not authorize implementation. |
| What has shipped and what still needs verification? | [Release ledger](Release/RELEASE_LEDGER.md) records artifact hashes, validation evidence and outstanding checks. Start with its latest entry. |
| What should I check before investigating a failure? | The [known issue records](KnownIssues/) describe symptoms, decisions and residual risks. The [WatchList](KnownIssues/WatchList.md) gives the steps to take on recurrence. |

## Testing and release engineering

- **Regression.** [Phase 18.6, Step 6](Phases/PHASE18_EXECUTION.md) records the accepted Unity run. See [Game view requirements](KnownIssues/SceneTestsGameViewDependency.md) and [explicit timing checks](KnownIssues/FrameRatePolicy.md) before comparing results.
- **Core checks.** [Core tests and algorithm checks](../Tools/CoreTests/README.md) test the rules without Unity, by hand or through [Core CI](../.github/workflows/core-ci.yml). They cover 582 of the 1,556 tests and do not replace the Unity run.
- **Level balance.** The [balance simulator](../Tools/BalanceSimulator/README.md) reproduces the twenty-level experiment and its control using .NET 10 and the game's Core source.
- **Device checks.** Step 6 points to the physical checks in Steps 2–5. The [validation archive](Validation/) includes observations on earlier builds. Those checks cannot establish Release E behaviour on a phone.
- **Google Play.** [Closed testing](Release/ClosedTestCohort.md) defines eligibility. The [listing source](Release/StoreListing-en-US.md) and [privacy template](Release/PrivacyPolicy/index.html) are repository copies. Use the ledger for evidence of publication and outstanding verification.

## History and provenance

- The [roadmap](../PLAN.md) preserves original goals and dated changes. [Phase records](Phases/) and [decision notes](Decisions/) explain choices at the time. Older plans, checklists and role assignments can differ from the current implementation.
- [Art](Art/README.md), [sound effects](Audio/README.md) and [music](Audio/Music/README.md) document how the assets were made. See [credits and licensing](../README.md#credits-and-licensing) for attribution and licence terms.

Paths under `Builds/` in these records refer to Git-ignored local evidence, including raw XML, captures and Android bundles. They are unavailable in a public checkout.
