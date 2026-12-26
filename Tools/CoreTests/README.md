# Core tests and algorithm checks

Test the game rules in [Core](../../Assets/Scripts/Core/) without Unity. Both tools compile the game's real source files, so there is no copy to keep in step.

## Run

You need the .NET 10 SDK. Core CI uses 10.0.405 with runtime 10.0.16 on Windows. The first restore downloads the test packages from nuget.org, and the .NET Standard reference files if the SDK does not include them. Unity, a Unity licence, the Android SDK and signing keys are not needed.

From the repository root:

```sh
cd Tools/CoreTests
dotnet restore Tests --locked-mode
dotnet build Tests -c Release --no-restore
dotnet test Tests -c Release --no-build --logger "trx;LogFileName=core-tests.trx" --results-directory results
powershell -ExecutionPolicy Bypass -File check-results.ps1 results/core-tests.trx
dotnet run --project AlgorithmChecks -c Release -- check
```

Expected: 582 tests pass, then three lines starting with `ok` and `All checks match.` Every command exits with 0 on success and another number on failure.

`dotnet test` fails if it finds no tests, but it still reports success if it finds only some of them. [check-results.ps1](check-results.ps1) closes that gap: it fails unless the result file lists exactly 582 tests and all of them passed.

`results/` is ignored by Git. A `.trx` file made on your own computer contains your user and computer name, so do not share it.

## What each check proves

| Check | What it compares | What a pass does not show |
|---|---|---|
| Core tests | The 24 test classes in [Assets/Tests/EditMode](../../Assets/Tests/EditMode/), also run by Unity | Anything about Presentation, scenes, touch or a phone |
| Matched cells | `MatchFinder` against [separate reference code](AlgorithmChecks/Reference.cs) on 40,000 random 8×8 boards with three to six colours; every third board can contain special gems | Match grouping, special creation, boards with empty cells |
| Legal moves | `BoardPlayability` against the same reference on 6,000 generated boards from 3×3 to 6×6, of which 891 have no move | Boards containing special gems |
| Spectrum pairs | Recorded numbers for swapping two Spectrum Cores on 2,000 boards | Whether the design is good. Both sides use the game's own effects |
| [Balance simulator](../BalanceSimulator/README.md), quick run | 600 simulated attempts against a recorded file | How often people win |

**How the reference differs.** `MatchFinder` walks each line and measures runs. The reference tests every group of three cells and every 2×2 square. It reads the board once into a plain array and calls no Core rule after that. It does share the `TileType` names, and both sides follow the same written rules, so a wrong rule understood the same way twice would not be found.

**Seeds.** Matched cells uses one `Random(1)` stream for all boards, in order. Legal moves uses seeds 0–5999: the width is `3 + seed % 4` and the height `3 + seed / 4 % 4`. Spectrum pairs uses seeds 0–1999 and places the cores at (3,3) and (4,3).

`dotnet run --project AlgorithmChecks -c Release -- cost` prints the time and memory of a hint scan and a legal-move scan. The numbers depend on the computer and say nothing about a phone. The first line is unreliable, because .NET is still compiling while it runs. It never fails, and CI does not run it.

## Automatic runs

[Core CI](../../.github/workflows/core-ci.yml) runs these commands and the quick balance check on pushes to `main`, on pull requests to `main` and when started by hand. It uses one Windows runner, read-only access and no secrets. It stops at the first failure and keeps the test results for 14 days.

The SDK, the packages ([lock file](Tests/packages.lock.json)) and the actions are pinned. To update a package or an action, change it, run every command above and commit any new lock file with it.

[check-environment.ps1](check-environment.ps1) guards the .NET version. Before the checks, it fails unless `dotnet` comes from the workflow's own folder and that folder holds exactly the approved SDK and one approved runtime. After them, it reads the .NET host's log and fails unless all three check programs loaded that runtime.

### Updating the SDK

Microsoft usually releases .NET security fixes every month. Look for a new .NET 10 release before each game release, when changing this tooling, and at least every three months. .NET 10 is supported until November 2028.

1. Confirm the SDK and its runtime version in [Microsoft's release notes](https://github.com/dotnet/core/blob/main/release-notes/10.0/README.md).
2. Install it in a separate folder and run every command above and the quick balance check. Timings may differ. **Counts, measurements and hashes must not.**
3. If they match, change `SDK_VERSION` and `RUNTIME_VERSION` in the workflow, and the version under [Run](#run). If they do not, keep the old version and find out why. Never change an expected result to fit a new SDK.

## When something fails

| Failure | Meaning |
|---|---|
| `should be ... but is ...`, or the trace does not show a runtime | The run did not use the approved SDK or runtime. Fix the setup before reading any other result |
| Restore reports the lock file is out of date | A package changed without its lock file. Run `dotnet restore Tests` and review the difference |
| Build error in Core only here | Core may use a language feature or API newer than C# 9 or .NET Standard 2.1, which Unity would reject too. The compiler and tools here also differ from Unity's, so compile it in Unity to confirm |
| `Expected exactly 582 tests, all passed` | Tests were added, removed, skipped or not found, or the result file is damaged |
| A Core test | The rule and its test disagree. Run the same test in Unity to confirm |
| `Mismatch on ...` | The game and the reference disagree on the printed board. One of them is wrong; find out which before editing either |
| 0 mismatches, but a different count of boards with a match or with no move | Most likely the boards changed, because the generator or the random numbers are different. A fault in the reference or in the check program is also possible |
| `Spectrum pairs` | An effect, hint or generator change made the recorded design numbers out of date |
| Balance `Preflight failed` | Levels or scene settings no longer match the simulator |
| Balance `Historical result mismatch` | A rule change altered simulated play |

### After adding or removing Core tests

Change the expected number in `check-results.ps1` in the same commit, and the 582 quoted in this file. Do this only when the change in tests was intended.

### After an approved rule change

1. Update the Core tests with the rule, and run them in Unity too.
2. Update `Reference.cs` from the written rule. Do not copy the new game code, or the comparison proves nothing. **Mismatches must stay at 0.**
3. Update the expected text in [Program.cs](AlgorithmChecks/Program.cs) only for counts the change explains, and correct the numbers quoted in the [engineering assessment](../../Docs/Reviews/ENGINEERING_ASSESSMENT.md).
4. The balance hashes are historical results. Do not replace them to make a run pass. A rule change that alters them means the levels need a new balance review, recorded next to the old one.

## Limits

- This is not the Unity regression. The [accepted run](../../Docs/Phases/PHASE18_EXECUTION.md) covers 1,556 tests in Unity; these are the 582 that need no Unity code.
- Unity runs the tests with its own NUnit 3.5 on Mono. Here they run with NUnit 3.14 on .NET 10. A pass here does not replace a run in Unity.
- Only Windows has been tried. The checks avoid Windows-only features, but that is not proof that they work on Linux.

## Where the checks came from

These are the programs behind section 4 and FEAT-001 of the engineering assessment, which were first run outside the repository.

- **Environment.** The original runs and their recorded results used SDK 10.0.401 with runtime 10.0.12 on Windows. SDK 10.0.405 with runtime 10.0.16 gave the same counts, measurements and hash on 26 December 2026, and is the version Core CI uses. The [balance simulator](../BalanceSimulator/README.md) records its own historical environment.
- **Core tests.** Compared by name with Unity's recorded run of 23 December 2026. 573 of the 582 names are identical. The other nine take a list of text rows, which Unity prints as `System.String[]` and NUnit 3.14 prints in full. Three of those nine still match one to one. The last six form three pairs that Unity's names cannot tell apart; all six passed in both runs.
- **Algorithm checks.** The original source files had these SHA-256 values:

  | Original | SHA-256 |
  |---|---|
  | Board checks and cost, `Program.cs` | `f3e890a3b074ba0fc33b8b14e3da54216aa4f96d7aac162ef5da2d2e79f1f513` |
  | Corrected Spectrum pairs, `Program.cs` | `955b848173e85446c096333b53cdb9357985b483ede7f336f92519d8735d56e6` |

  The version here is rewritten to be readable, with the same boards, seeds and order. A digest of every board and reference answer is identical for the original and this version. Two things were added: the count of boards with a match, which shows the comparison is not empty, and the plain-array copy. The original reference read and swapped cells through the game's `Board`.
- **Superseded number.** The first Spectrum comparison looked at the left core only (13.04 gems). The corrected one takes the better of the two cores (13.82).
