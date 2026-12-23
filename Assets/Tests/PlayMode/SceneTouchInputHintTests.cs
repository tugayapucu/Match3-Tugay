using System;
using System.Collections;
using System.Linq;
using Match3.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Random = System.Random;

namespace Match3.Presentation.Tests
{
    // Step 18.6.5: the production scene's idle move hint. Only the first test waits for the real five seconds; the
    // others shorten the view's own delays.
    public partial class SceneTouchInputTests
    {
        private const float ShortDelay = 0.3f;

        private MoveHintView MoveHints => Read<MoveHintView>(bootstrap, "moveHint");

        [UnityTest]
        public IEnumerator Hint_AppearsAfterFiveIdleSeconds_LeavesTilesAlone_AndRepeatsTheSameMove()
        {
            var view = MoveHints;
            Assert.That((Read<float>(view, "firstDelay"), Read<float>(view, "animationDuration"), Read<float>(view, "repeatDelay")),
                Is.EqualTo((5f, 1.5f, 5f)));
            FreshIdle(view);
            float start = Time.time;
            var tiles = SnapshotBoard();
            var colliders = ColliderBounds();
            while (!view.IsShowing && Time.time - start < 7f) yield return null;
            Assert.That(view.IsShowing, Is.True);
            Assert.That(Time.time - start, Is.EqualTo(5f).Within(0.4f));

            MoveHint first = view.Hint.Value;
            AssertLegal(first);
            var overlays = view.GetComponentsInChildren<SpriteRenderer>(true);
            Assert.That(overlays, Has.Length.EqualTo(3));
            Assert.That(overlays.All(r => r.enabled && r.maskInteraction == SpriteMaskInteraction.None), Is.True);
            Assert.That(view.GetComponentsInChildren<Collider2D>(true), Is.Empty);
            float shownAt = Time.time;
            while (view.IsShowing)
            {
                Assert.That(SnapshotBoard(), Is.EqualTo(tiles));
                Assert.That(ColliderBounds(), Is.EqualTo(colliders));
                Assert.That(controller.SelectedPosition, Is.Null);
                yield return null;
            }

            Assert.That(Time.time - shownAt, Is.EqualTo(1.5f).Within(0.3f));
            Assert.That(overlays.Any(r => r.enabled), Is.False);
            float quietAt = Time.time;
            while (!view.IsShowing && Time.time - quietAt < 7f) yield return null;
            Assert.That(Time.time - quietAt, Is.EqualTo(5f).Within(0.4f));
            Assert.That(view.Hint, Is.EqualTo(first));
            Assert.That(view.PlanCount, Is.EqualTo(1), "A repeat reuses the calculated move.");
            Assert.That(view.GetComponentsInChildren<SpriteRenderer>(true), Is.EqualTo(overlays), "and the same renderers.");
        }

        [UnityTest]
        public IEnumerator Hint_TouchHidesItBeforeTheFrameIsDrawn_AndHoldOrSelectionKeepsItHidden()
        {
            var view = ShortenHints();
            yield return WaitForHint(view);
            int rendered = 0, stale = 0, pressedAt = controller.InteractionCount;
            Action<ScriptableRenderContext, System.Collections.Generic.List<Camera>> check = (context, cameras) =>
            {
                if (controller.InteractionCount == pressedAt) return;
                rendered++;
                if (view.IsShowing) stale++;
            };
            RenderPipelineManager.beginContextRendering += check;
            try
            {
                var cell = new GridPosition(0, 0);
                Vector2 point = inputCamera.WorldToScreenPoint(boardView.GetTileView(cell).transform.position);
                QueuePress(201, point);
                yield return null;
                yield return null;
                Assert.That(view.IsShowing, Is.False);
                Assert.That(view.Hint, Is.Null);
                yield return AssertNoHintFor(view, ShortDelay * 3f);
                Assert.That(controller.HasHeldGesture, Is.True);
                QueueRelease(201, point);
                yield return null;
                yield return null;
                Assert.That(controller.SelectedPosition, Is.EqualTo(cell), "The press that cancelled the hint still selects.");
                yield return AssertNoHintFor(view, ShortDelay * 3f);
                QueuePress(202, point); yield return null;
                QueueRelease(202, point); yield return null; yield return null;
                Assert.That(controller.SelectedPosition, Is.Null);
            }
            finally
            {
                RenderPipelineManager.beginContextRendering -= check;
            }

            Assert.That(rendered, Is.GreaterThan(0));
            Assert.That(stale, Is.Zero, "No frame was drawn with a hint the touch had cancelled.");
            yield return WaitForHint(view);
            Assert.That(view.PlanCount, Is.EqualTo(2));
        }

        // An invalid swap rolls back; a valid one resolves; recovery replaces a dead board. Each needs a new calculation.
        [UnityTest]
        public IEnumerator Hint_SwapsRollbackAndRecovery_DiscardTheOldMove()
        {
            var view = ShortenHints();
            yield return WaitForHint(view);
            MoveHint hint = view.Hint.Value;
            var invalid = FindInvalidMove();
            yield return SwipeAndExpectNoHintUntilSettled(view, invalid.first, invalid.second);
            yield return WaitForHint(view);
            Assert.That(view.Hint, Is.EqualTo(hint), "The rolled-back board is the same, so the fresh answer is too.");
            Assert.That(view.PlanCount, Is.EqualTo(2));

            yield return SwipeAndExpectNoHintUntilSettled(view, hint.First, hint.Second);
            Assert.That(bootstrap.LevelProgress.MovesRemaining, Is.EqualTo(bootstrapMoves - 1), "The hinted swap is a real move.");
            yield return WaitForHint(view);
            AssertLegal(view.Hint.Value);
            Assert.That(view.PlanCount, Is.EqualTo(3));

            string[] dead = { "PGGOYYOP", "BRYBGBGY", "OYBPYRPY", "PGRPRBGP", "PGOGBOYO", "OYRGGPPY", "BYPRYORR", "GRPBGPYR" };
            var board = Read<Board>(bootstrap, "board");
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    board.SetTile(new GridPosition(x, y), (TileType)(1 + "RGBYPO".IndexOf(dead[7 - y][x])));
            Assert.That(BoardPlayability.HasAnyLegalMove(board), Is.False);
            int renders = boardView.RenderCount;
            ReportMove(new ResolutionResult(Array.Empty<TileType>()));
            Assert.That(boardView.RenderCount, Is.EqualTo(renders + 1));
            yield return null;
            yield return null;
            Assert.That(view.IsShowing, Is.False);
            yield return WaitForHint(view);
            AssertLegal(view.Hint.Value);
            Assert.That(view.PlanCount, Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator Hint_NeverShowsOutsidePlay_AndNewSessionsStartFresh()
        {
            var view = ShortenHints();
            yield return WaitForHint(view);
            Assert.That(flow.OpenSettings(), Is.True);
            yield return null;
            Assert.That(view.IsShowing, Is.False);
            yield return AssertNoHintFor(view, ShortDelay * 2f);
            Assert.That(flow.CloseSettings(), Is.True);
            yield return WaitForHint(view);

            Assert.That(flow.Restart(), Is.True);
            yield return AssertNoHintFor(view, ShortDelay * 2f);
            var old = bootstrap.LevelProgress;
            Assert.That(flow.Confirm(), Is.True);
            Assert.That(bootstrap.LevelProgress, Is.Not.SameAs(old));
            Assert.That(view.Hint, Is.Null);
            yield return WaitForHint(view);

            LoseCurrentLevel();
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Outcome));
            yield return AssertNoHintFor(view, ShortDelay * 2f);
            Assert.That(flow.Retry(), Is.True);
            Assert.That(view.Hint, Is.Null);
            yield return WaitForHint(view);

            var level = bootstrap.LevelProgress;
            ReportMove(new ResolutionResult(Enumerable.Repeat(level.GoalTileType, level.GoalTarget)));
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Celebrating));
            yield return AssertNoHintFor(view, ShortDelay * 2f);
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Celebrating));
            Assert.That(bootstrap.SkipCelebration(), Is.True);
            yield return AssertNoHintFor(view, ShortDelay * 2f);
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Outcome));
            Assert.That(flow.Next(), Is.True);
            Assert.That(view.Hint, Is.Null);
            yield return WaitForHint(view);
            AssertLegal(view.Hint.Value);

            Assert.That(flow.ReturnToMenu() && flow.Confirm(), Is.True);
            yield return AssertNoHintFor(view, ShortDelay * 2f);
        }

        [UnityTest]
        public IEnumerator Hint_FocusLossAndPause_HideItAndRequireAFreshInterval([Values(false, true)] bool pause)
        {
            var view = ShortenHints();
            yield return WaitForHint(view);
            string message = pause ? "OnApplicationPause" : "OnApplicationFocus";
            view.SendMessage(message, pause);
            Assert.That(view.IsShowing, Is.False);
            yield return AssertNoHintFor(view, ShortDelay * 2f);
            view.SendMessage(message, !pause);
            float resumed = Time.time;
            yield return WaitForHint(view);
            Assert.That(Time.time - resumed, Is.GreaterThanOrEqualTo(ShortDelay * 0.9f));
        }

        // Hints must not change the game: the same moves with and without them end identically, random streams included.
        [UnityTest]
        public IEnumerator Hint_SameSeededMoves_GiveTheSameGameWithAndWithoutHints()
        {
            var view = ShortenHints();
            var results = new string[2];
            for (int run = 0; run < 2; run++)
            {
                view.enabled = run == 0;
                int plans = view.PlanCount;
                for (int move = 0; move < 4; move++)
                {
                    if (run == 0) yield return WaitForHint(view);
                    var best = MoveHintPlanner.FindBest(Read<Board>(bootstrap, "board"), bootstrap.LevelProgress.OutstandingGoal).Value;
                    Swipe(best.First, best.Second);
                    Assert.That(controller.IsInputLocked, Is.True);
                    float deadline = Time.realtimeSinceStartup + 10f;
                    while (bootstrap.IsBusy && Time.realtimeSinceStartup < deadline) yield return null;
                    Assert.That(bootstrap.IsBusy, Is.False);
                }

                Assert.That(view.PlanCount - plans, Is.EqualTo(run == 0 ? 4 : 0));
                var level = bootstrap.LevelProgress;
                Assert.That(level.Status, Is.EqualTo(LevelStatus.Playing));
                var runner = Read<BoardResolutionRunner>(controller, "resolution");
                results[run] = string.Join(",", SnapshotBoard().OrderBy(t => t.position.Y).ThenBy(t => t.position.X).Select(t => t.type))
                    + $" score={level.Score} moves={level.MovesRemaining} goal={level.GoalProgress}"
                    + $" refill={Read<Random>(bootstrap, "refillRandom").Next()} targeting={Read<Random>(runner, "targetingRandom").Next()}"
                    + $" celebration={Read<Random>(bootstrap, "celebrationRandom").Next()}";
                Assert.That(flow.Restart() && flow.Confirm(), Is.True);
                yield return null;
            }

            Debug.Log("HintEquivalence " + results[0]);
            Assert.That(results[1], Is.EqualTo(results[0]));
        }

        private int bootstrapMoves;

        private MoveHintView ShortenHints()
        {
            var view = MoveHints;
            foreach (string field in new[] { "firstDelay", "repeatDelay" })
                typeof(MoveHintView).GetField(field, Fields).SetValue(view, ShortDelay);
            // Long enough that a hint found by WaitForHint is still on screen when the test acts on it.
            typeof(MoveHintView).GetField("animationDuration", Fields).SetValue(view, 5f);
            FreshIdle(view);
            bootstrapMoves = bootstrap.LevelProgress.MovesRemaining;
            return view;
        }

        // An unfocused Editor may already have told the view it lost focus.
        private static void FreshIdle(MoveHintView view) => view.SendMessage("OnApplicationFocus", true);

        private static IEnumerator WaitForHint(MoveHintView view)
        {
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!view.IsShowing && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(view.IsShowing, Is.True, "The hint did not appear.");
        }

        private static IEnumerator AssertNoHintFor(MoveHintView view, float seconds)
        {
            yield return null;
            for (float end = Time.time + seconds; Time.time < end;)
            {
                Assert.That(view.IsShowing, Is.False);
                yield return null;
            }
        }

        private IEnumerator SwipeAndExpectNoHintUntilSettled(MoveHintView view, GridPosition first, GridPosition second)
        {
            Swipe(first, second);
            Assert.That(controller.IsInputLocked, Is.True);
            yield return null;
            while (bootstrap.IsBusy)
            {
                Assert.That(view.IsShowing, Is.False);
                Assert.That(view.Hint, Is.Null);
                yield return null;
            }

            Assert.That(view.IsShowing, Is.False);
        }

        private void Swipe(GridPosition first, GridPosition second)
        {
            Physics2D.SyncTransforms();
            controller.HandlePointerDown(inputCamera.WorldToScreenPoint(boardView.GetCellWorldPosition(first)));
            controller.HandlePointerMove(inputCamera.WorldToScreenPoint(boardView.GetCellWorldPosition(second)));
        }

        private (GridPosition first, GridPosition second) FindInvalidMove()
        {
            var scratch = new Board(8, 8);
            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 7; x++)
                {
                    var pair = (first: new GridPosition(x, y), second: new GridPosition(x + 1, y));
                    scratch.CopyTilesFrom(Read<Board>(bootstrap, "board"));
                    scratch.TrySwapAdjacent(pair.first, pair.second);
                    if (!SwapValidator.IsValidResult(scratch, pair.first, pair.second)) return pair;
                }
            }

            throw new InvalidOperationException("The board has no invalid swap.");
        }

        private void AssertLegal(MoveHint hint)
        {
            var board = Read<Board>(bootstrap, "board");
            var scratch = new Board(board.Width, board.Height);
            scratch.CopyTilesFrom(board);
            Assert.That(scratch.TrySwapAdjacent(hint.First, hint.Second), Is.True);
            Assert.That(SwapValidator.IsValidResult(scratch, hint.First, hint.Second), Is.True);
        }

        private Bounds[] ColliderBounds() =>
            boardView.GetComponentsInChildren<BoxCollider2D>().Select(collider => collider.bounds).ToArray();
    }
}
