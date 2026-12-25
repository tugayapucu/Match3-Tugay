# Restart confirmation

Status: Resolved in Phase 16. Implemented and reviewer-approved in Step 11
(2026-11-10), covered by the Step 13–16 Editor suites, and checked by hand on
the S23 in Step 15 (2026-11-12).

## Original problem

Restart was easy to reach on the S23, and an accidental press would immediately
discard the current session's progress. The developer reported this concern during the
human comfort review; an actual accidental-restart incident was not reported.
The original deferral is recorded in
`Docs/Validation/PHASE15_SUMMARY.md`.

## Release E behaviour (26 December 2026)

Restart still opens confirmation directly. [Phase 18.4](../Phases/PHASE18_EXECUTION.md) moved the Leave action into gameplay Settings. Back closes Settings when it is open. The separate [Restart test recurrence rule](WatchList.md) remains active.

The fix is deliberately narrow: one confirmation view with two intents, and no
generic dialog framework.

| Action | Behavior |
| --- | --- |
| Restart while settled and playing | Opens "Restart level?" with Cancel / Restart |
| Settings → Main Menu, or Android Back while settled and playing | Opens "Leave level?" with Cancel / Leave |
| Either action during a move | Refused; nothing is queued |
| Cancel, or Back while the prompt is open | Closes the prompt; the same session, HUD and selected tile remain |
| Confirm Restart | Starts the same level once, from its deterministic start |
| Confirm Leave | Returns to the Main Menu; the unfinished attempt is not saved |
| Retry / Next / Play Again on an outcome | Immediate; the level is already over, so no progress is lost |

`GameFlowController` owns the prompt (`GameFlowMode.Confirmation`,
`PendingConfirmation`). Board input stays gated through `BoardBootstrap` while
the prompt is open, so the HUD and the board cannot act behind it. The dimmer
covers the full screen. The 640-unit card extends 48 units past each side
of a centred 544-unit synthetic safe area.

## Evidence

`Docs/Validation/PHASE16_SUMMARY.md` covers the implementation (`ac300e5`), the
tests (`Confirmation_`, `ConfirmationViewTests`, Back and adversarial ordering) and
the S23 checks. On the S23, these all passed: Restart → Cancel, Restart → Confirm,
Leave, Back-to-cancel, and background/resume with the prompt open.

## Residual edge (theoretical, not a defect)

With a tile selected, a fast double-tap on Cancel could let the second, genuinely
later press reach the board cell under Cancel, and swap if that cell is adjacent to
the kept selection. This follows the approved fresh-press and kept-selection rules.
The S23 attempt showed no swap but was inconclusive (touch position not recorded).
No cooldown was added. Revisit only if a player reports an unintended swap after
Cancel.
