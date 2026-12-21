using System;
using System.Collections;
using System.Collections.Generic;
using Match3.Core;

namespace Match3.Presentation
{
    // One Victory Celebration resolution, advanced by its owner one frame at a time (Tick), so it can be skipped,
    // cancelled and checked for failure. Unity's StartCoroutine offers none of that: a stopped coroutine never runs its
    // finally blocks, and an exception inside a nested coroutine is only logged.
    //
    // Contract:
    // - Tick runs the routine until it waits for a frame, like Unity: a yielded IEnumerator runs at once, nested.
    // - Skip finishes the same Core steps, in the same order and with the same random draws, without views or sound;
    //   the next Tick completes it and redraws the final Board.
    // - Cancel disposes the unfinished steps (their finally blocks restore views and release temporary objects), then
    //   redraws the Board as it stands. Failure does the same and keeps the exception.
    // - If the Board was rendered again by someone else (a new session), the run stops without touching any view:
    //   that Render has already destroyed every view and stopped every effect of the old board.
    public sealed class CelebrationRun
    {
        public enum RunState
        {
            Running,
            Completed,
            Failed,
            Cancelled
        }

        private readonly Stack<IEnumerator> steps = new Stack<IEnumerator>();
        private readonly Board board;
        private readonly BoardView boardView;
        private readonly BoardResolutionRunner.RoundBudget budget;
        private readonly int renderCount;
        // Set by the routine when its steps are done; published as Cleared only once the run has completed successfully.
        private ResolutionResult result;

        internal CelebrationRun(Board board, BoardView boardView, BoardResolutionRunner.RoundBudget budget,
            Func<CelebrationRun, IEnumerator> routine)
        {
            this.board = board;
            this.boardView = boardView;
            this.budget = budget;
            renderCount = boardView.RenderCount;
            steps.Push(routine(this));
        }

        public RunState State { get; private set; } = RunState.Running;
        public bool IsSkipping { get; private set; }
        // Valid once Completed: every normal tile the celebration cleared (conversions excluded). Null otherwise.
        public ResolutionResult Cleared { get; private set; }
        // Live progress: passes started, rounds completed (each ends with a refill) and whether the budget stopped it.
        public int ActivationPasses { get; internal set; }
        public int RoundsCompleted => budget.Completed;
        public bool BudgetExhausted => budget.Exhausted;
        public Exception Failure { get; private set; }

        // Returns true while the run is waiting for the next frame; false once it has ended (see State).
        public bool Tick()
        {
            if (State != RunState.Running)
            {
                return false;
            }

            if (boardView.RenderCount != renderCount)
            {
                Abandon();
                return false;
            }

            while (steps.Count > 0)
            {
                IEnumerator top = steps.Peek();
                bool advanced;
                try
                {
                    advanced = top.MoveNext();
                }
                catch (Exception exception)
                {
                    Stop(RunState.Failed, exception);
                    return false;
                }

                if (!advanced)
                {
                    steps.Pop();
                    continue;
                }

                if (top.Current is IEnumerator nested)
                {
                    steps.Push(nested);
                    continue;
                }

                if (top.Current != null)
                {
                    Stop(RunState.Failed, new InvalidOperationException(
                        $"A celebration step yielded {top.Current.GetType().Name}; only null and IEnumerator are supported."));
                    return false;
                }

                return true;
            }

            if (result == null)
            {
                Stop(RunState.Failed, new InvalidOperationException("The celebration ended without a result."));
                return false;
            }

            // A skipped run showed nothing after the skip: redraw the final Board once. If that fails, the run has failed:
            // no result is published and the skip flag is cleared anyway.
            if (IsSkipping)
            {
                try
                {
                    boardView.Render(board);
                }
                catch (Exception exception)
                {
                    Failure = exception;
                    boardView.EndSkip();
                    State = RunState.Failed;
                    return false;
                }
            }

            Cleared = result;
            State = RunState.Completed;
            return false;
        }

        // Effects stop now; the next Tick completes the same resolution without views or sound.
        public void Skip()
        {
            if (State != RunState.Running || IsSkipping)
            {
                return;
            }

            if (boardView.RenderCount != renderCount)
            {
                Abandon();
                return;
            }

            IsSkipping = true;
            boardView.BeginSkip();
        }

        // For an owner that must stop early (disabled, leaving, failing elsewhere). Not a result: Cleared stays null.
        public void Cancel()
        {
            if (State != RunState.Running)
            {
                return;
            }

            if (boardView.RenderCount != renderCount)
            {
                Abandon();
                return;
            }

            Stop(RunState.Cancelled, null);
        }

        internal void Finish(ResolutionResult cleared)
        {
            result = cleared;
        }

        // Dispose every unfinished step, innermost first, so each finally block runs; then show the Board as it stands.
        private void Stop(RunState state, Exception failure)
        {
            Failure = failure;
            while (steps.Count > 0)
            {
                IEnumerator step = steps.Pop();
                try
                {
                    (step as IDisposable)?.Dispose();
                }
                catch (Exception exception)
                {
                    Failure ??= exception;
                }
            }

            result = null;
            try
            {
                // Render also clears the skip flag, stops every effect and destroys any view still pending.
                boardView.Render(board);
            }
            catch (Exception exception)
            {
                Failure ??= exception;
            }
            finally
            {
                // A redraw that failed before clearing the flag must not leave later animations skipped.
                boardView.EndSkip();
            }

            State = state;
        }

        // The board was replaced: its views and effects are gone, so the unfinished steps must not run their cleanup on
        // the new session's views. Dropping them is safe: nothing else references them.
        private void Abandon()
        {
            steps.Clear();
            result = null;
            State = RunState.Cancelled;
        }
    }
}
