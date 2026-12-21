#if UNITY_EDITOR
using System;
using System.Collections;
using System.Text.RegularExpressions;
using Match3.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Match3.Presentation.Tests
{
    // Step 18.6.3c: Victory Celebration integration. The real Bootstrap owns the run, the real flow saves and reveals,
    // and the real HUD holds the card. Only the optional celebration view is a fixture (its banner and Skip button
    // arrive in 3d); SampleScene does not assign one, so production still shows the outcome at once.
    public partial class BoardBootstrapTests
    {
        private VictoryCelebrationView celebrationView;

        // Without a timeout argument the production default (six seconds) applies.
        private void AssignCelebrationView(float? timeout = null)
        {
            var viewObject = new GameObject("TestCelebrationView");
            viewObject.transform.SetParent(bootstrapObject.transform, false);
            celebrationView = viewObject.AddComponent<VictoryCelebrationView>();
            Set("celebrationView", celebrationView);
            if (timeout.HasValue)
            {
                Set("celebrationTimeout", timeout.Value);
            }
        }

        private CelebrationRun CurrentCelebration()
        {
            return (CelebrationRun)typeof(BoardBootstrap).GetField("celebration", Fields).GetValue(bootstrap);
        }

        // What the owner loop reports when its run stops ticking.
        private void ReportCelebrationEnded(CelebrationRun run)
        {
            typeof(BoardBootstrap).GetMethod("CompleteCelebration", Fields).Invoke(bootstrap, new object[] { run });
        }

        private IEnumerator WaitForCelebrationEnd()
        {
            float deadline = Time.realtimeSinceStartup + 30f;
            while (bootstrap.IsCelebrating)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The celebration did not end.");
                yield return null;
            }
        }

        private static bool SameTiles(TileType[,] first, TileType[,] second)
        {
            for (int x = 0; x < first.GetLength(0); x++)
            {
                for (int y = 0; y < first.GetLength(1); y++)
                {
                    if (first[x, y] != second[x, y])
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static int CountOf(Func<string, bool> match, System.Collections.Generic.List<string> commands)
        {
            return commands.FindAll(command => match(command)).Count;
        }

        [UnityTest]
        public IEnumerator Celebration_RealWin_SavesFirst_HoldsAndRefusesEverything_ThenRevealsTheFinalScoreOnce()
        {
            using var audio = new AudioCueProbe();
            Set("soundEffects", audio.Owner);
            AssignCelebrationView();
            PrepareFlow(); InitializeFlow(); flow.Play();
            yield return null;
            var board = CurrentBoard();
            // The same controlled earned-special win as GameFlow_RealWin: one move left to celebrate.
            board.SetTile(new GridPosition(1, 1), TileType.LightBall);
            board.SetTile(new GridPosition(2, 1), TileType.Red);
            boardView.Render(board);
            yield return null;

            var callbackField = typeof(BoardBootstrap).GetField("onLevelEnded", Fields);
            var original = (Action<LevelStatus>)callbackField.GetValue(bootstrap);
            int ended = 0;
            int winFrame = -1;
            int winningScore = -1;
            TileType[,] tilesAtWin = null;
            CelebrationRun run = null;
            callbackField.SetValue(bootstrap, new Action<LevelStatus>(status =>
            {
                ended++;
                Assert.That(bootstrap.IsCelebrating, Is.True, "Bootstrap decides before the flow hears of the win.");
                Assert.That(PlayerPrefs.GetInt(flowKey), Is.Zero);
                original(status);
                Assert.That(PlayerPrefs.GetInt(flowKey), Is.EqualTo(1), "Saved synchronously, inside the winning move.");
                Assert.That(flow.Progression, Is.EqualTo(1));
                Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Celebrating));
                run = CurrentCelebration();
                Assert.That(run.ActivationPasses + run.RoundsCompleted, Is.Zero);
                Assert.That(celebrationView.IsShowing, Is.True);
                winFrame = Time.frameCount;
                winningScore = bootstrap.LevelProgress.Score;
                tilesAtWin = ReadTiles();
            }));

            Click(new GridPosition(1, 1)); Click(new GridPosition(2, 1));
            float deadline = Time.realtimeSinceStartup + 30f;
            int firstChangeFrame = -1;
            bool keyRemoved = false;
            while (ended == 0 || bootstrap.IsCelebrating)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The win and its celebration did not end.");
                // No transient unlocked state: busy every frame from the move to the reveal.
                Assert.That(bootstrap.IsBusy, Is.True);
                if (ended == 1)
                {
                    Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Celebrating));
                    Assert.That(controller.enabled, Is.False);
                    Assert.That(hud.OutcomePanel.activeSelf || hud.OutcomeDimmer.activeSelf, Is.False, "The card is held.");
                    Assert.That(hud.PlayAgain.interactable || hud.OutcomeMenu.interactable, Is.False);
                    Assert.That(hud.Restart.interactable || hud.GameplayMenu.interactable, Is.False);
                    Assert.That(hud.Moves.text, Is.EqualTo("1"), "The real remaining moves stay on screen.");
                    Assert.That(hud.Score.text, Is.EqualTo(winningScore.ToString()), "No bonus before the reveal.");
                    Assert.That(flow.Next() || flow.Retry() || flow.PlayAgain() || flow.ReturnToMenu() || flow.Restart()
                        || flow.OpenSettings() || flow.Play() || flow.Confirm() || flow.CancelConfirmation()
                        || flow.CloseSettings() || flow.OpenPrivacyPolicy(), Is.False);
                    Assert.That(audio.Commands, Has.No.Member("victory"), "The victory sound waits for the reveal.");
                    if (!keyRemoved)
                    {
                        // From here on, any second save would recreate the key.
                        PlayerPrefs.DeleteKey(flowKey);
                        keyRemoved = true;
                    }

                    if (firstChangeFrame < 0 && !SameTiles(tilesAtWin, ReadTiles()))
                    {
                        firstChangeFrame = Time.frameCount;
                    }
                }

                yield return null;
            }

            Assert.That(ended, Is.EqualTo(1));
            Assert.That(winFrame, Is.GreaterThan(0));
            Assert.That(firstChangeFrame, Is.GreaterThan(winFrame), "The first celebration step follows the saving frame.");
            var level = bootstrap.LevelProgress;
            Assert.That(run.State, Is.EqualTo(CelebrationRun.RunState.Completed));
            Assert.That(level.IsCelebrationApplied, Is.True);
            Assert.That(level.CelebrationBonus, Is.GreaterThan(0));
            Assert.That(level.Score, Is.EqualTo(winningScore + level.CelebrationBonus));
            Assert.That(level.MovesRemaining, Is.EqualTo(1), "The counter keeps its real value.");
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Outcome));
            Assert.That(hud.OutcomePanel.activeSelf && hud.OutcomeDimmer.activeSelf, Is.True);
            Assert.That(hud.OutcomeScore.text, Is.EqualTo(level.Score.ToString()));
            Assert.That(hud.Score.text, Is.EqualTo(level.Score.ToString()));
            Assert.That(hud.OutcomeTitle.text, Is.EqualTo("Level Complete!"));
            Assert.That(hud.OutcomeAction.text, Is.EqualTo("Next Level"));
            Assert.That(hud.PlayAgain.interactable && hud.OutcomeMenu.interactable, Is.True);
            Assert.That(celebrationView.IsShowing, Is.False);
            Assert.That(audio.Owner.IsSuppressed, Is.False);
            Assert.That(CountOf(command => command == "victory", audio.Commands), Is.EqualTo(1));
            Assert.That(audio.Commands[audio.Commands.Count - 1], Is.EqualTo("victory"), "The reveal's sound comes last.");
            Assert.That(PlayerPrefs.HasKey(flowKey), Is.False, "Progression was saved once, at the win.");

            // Duplicate completions from either side change nothing.
            int score = level.Score;
            ReportCelebrationEnded(run);
            typeof(GameFlowController).GetMethod("HandleCelebrationEnded", Fields).Invoke(flow, null);
            Assert.That(level.Score, Is.EqualTo(score));
            Assert.That(CountOf(command => command == "victory", audio.Commands), Is.EqualTo(1));
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Outcome));

            Assert.That(flow.Next(), Is.True);
            Assert.That(flow.CurrentLevelIndex, Is.EqualTo(1));
            Assert.That(bootstrap.LevelProgress.Score, Is.Zero);
            Assert.That(hud.OutcomePanel.activeSelf, Is.False);
            yield return null;
            AssertViewsMatchBoard();
        }

        [UnityTest]
        public IEnumerator Celebration_WatchedAndSkipped_EndOnTheSameBoardAndScore_AndRestartReplaysIt()
        {
            ConfigureLevel(startingMoveCount: 4, goalTarget: 3);
            AssignCelebrationView(timeout: 1000f);
            bootstrapObject.SetActive(true);
            int ended = 0;
            bootstrap.StartLevel(definition, _ => { }, () => ended++);
            yield return null;

            ReportValidMove(TileType.Red, TileType.Red, TileType.Red);
            var watched = CurrentCelebration();
            Assert.That(watched, Is.Not.Null, "Three moves are left to convert.");
            yield return WaitForCelebrationEnd();
            Assert.That(watched.State, Is.EqualTo(CelebrationRun.RunState.Completed));
            Assert.That(watched.IsSkipping, Is.False);
            var watchedTiles = ReadTiles();
            var watchedLevel = bootstrap.LevelProgress;

            // The same definition: the same session, win and plan. This time Skip comes before the first step.
            bootstrap.StartLevel(definition, _ => { }, () => ended++);
            yield return null;
            ReportValidMove(TileType.Red, TileType.Red, TileType.Red);
            var skipped = CurrentCelebration();
            Assert.That(bootstrap.SkipCelebration(), Is.True);
            Assert.That(bootstrap.SkipCelebration(), Is.False, "A repeated Skip is harmless.");
            yield return WaitForCelebrationEnd();

            Assert.That(skipped.State, Is.EqualTo(CelebrationRun.RunState.Completed));
            Assert.That(skipped.IsSkipping, Is.True);
            Assert.That(ended, Is.EqualTo(2));
            Assert.That(ReadTiles(), Is.EqualTo(watchedTiles));
            Assert.That(skipped.RoundsCompleted, Is.EqualTo(watched.RoundsCompleted));
            Assert.That(skipped.ActivationPasses, Is.EqualTo(watched.ActivationPasses));
            Assert.That(skipped.Cleared.ClearedTiles, Is.EqualTo(watched.Cleared.ClearedTiles));
            var level = bootstrap.LevelProgress;
            Assert.That(level, Is.Not.SameAs(watchedLevel));
            Assert.That(level.CelebrationBonus, Is.EqualTo(watchedLevel.CelebrationBonus));
            Assert.That(level.Score, Is.EqualTo(watchedLevel.Score));
            Assert.That(hud.OutcomeScore.text, Is.EqualTo(level.Score.ToString()));
            yield return null;
            AssertViewsMatchBoard();
        }

        [UnityTest]
        public IEnumerator Celebration_SkipByBackOrView_StopsItsSounds_RepeatsHarmlessly_AndRevealsWithOneVictory(
            [Values] bool viaBack)
        {
            using var audio = new AudioCueProbe();
            Set("soundEffects", audio.Owner);
            AssignCelebrationView(timeout: 1000f);
            PrepareFlow(); InitializeFlow(); flow.Play();
            yield return null;
            audio.Commands.Clear();

            ReportValidMove(TileType.Red);
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Celebrating));
            var run = CurrentCelebration();
            float deadline = Time.realtimeSinceStartup + 10f;
            while (!audio.Commands.Contains("create"))
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The first conversion did not sound.");
                yield return null;
            }

            audio.Commands.Clear();
            if (viaBack)
            {
                Assert.That(flow.HandleBack(), Is.True, "Android Back skips the celebration.");
            }
            else
            {
                celebrationView.RequestSkip();
            }

            Assert.That(run.IsSkipping, Is.True);
            Assert.That(audio.Owner.IsSuppressed, Is.True);
            Assert.That(audio.Commands, Is.EqualTo(new[] { "stop-special", "stop-shared" }), "Playing sounds stop at once.");
            Assert.That(flow.HandleBack(), Is.False, "A repeated Skip is harmless.");
            celebrationView.RequestSkip();
            Assert.That(bootstrap.SkipCelebration(), Is.False);
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Celebrating));
            yield return WaitForCelebrationEnd();

            Assert.That(run.State, Is.EqualTo(CelebrationRun.RunState.Completed));
            Assert.That(audio.Commands, Is.EqualTo(new[] { "stop-special", "stop-shared", "stop-special", "stop-shared", "victory" }),
                "Nothing sounds between the skip and the reveal's victory.");
            Assert.That(audio.Owner.IsSuppressed, Is.False);
            Assert.That(audio.Owner.IsMuted, Is.False);
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Outcome));
            Assert.That(bootstrap.LevelProgress.IsCelebrationApplied, Is.True);
            Assert.That(hud.OutcomePanel.activeSelf, Is.True);
            celebrationView.RequestSkip();
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Outcome), "A late view Skip reaches nothing.");
        }

        [UnityTest]
        public IEnumerator Celebration_Timeout_SkipsOnce_AndKeepsTheSavedMute([Values] bool muted)
        {
            using var audio = new AudioCueProbe();
            Set("soundEffects", audio.Owner);
            AssignCelebrationView(timeout: 0.05f);
            PrepareFlow(); InitializeFlow();
            if (muted)
            {
                audio.Owner.SetMuted(true);
            }

            flow.Play();
            yield return null;
            audio.Commands.Clear();
            ReportValidMove(TileType.Red);
            var run = CurrentCelebration();
            yield return WaitForCelebrationEnd();

            Assert.That(run.IsSkipping, Is.True, "The timeout requested the skip.");
            Assert.That(run.State, Is.EqualTo(CelebrationRun.RunState.Completed));
            Assert.That(bootstrap.LevelProgress.IsCelebrationApplied, Is.True);
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Outcome));
            Assert.That(audio.Owner.IsSuppressed, Is.False);
            Assert.That(audio.Owner.IsMuted, Is.EqualTo(muted));
            if (muted)
            {
                Assert.That(AudioListener.volume, Is.Zero);
                Assert.That(CountOf(command => !command.StartsWith("stop-"), audio.Commands), Is.Zero, "Muted plays nothing.");
            }
            else
            {
                Assert.That(CountOf(command => command == "victory", audio.Commands), Is.EqualTo(1));
            }
        }

        // Without a view (moves left) or with one but nothing to celebrate (no moves, no specials): today's outcome.
        [UnityTest]
        public IEnumerator Celebration_NotDue_ShowsTheOutcomeAndVictoryAtOnce([Values] bool viewAssigned)
        {
            using var audio = new AudioCueProbe();
            Set("soundEffects", audio.Owner);
            if (viewAssigned)
            {
                AssignCelebrationView(timeout: 1000f);
            }

            // Level 2 of 2 has one move, so its win leaves none; level 1 leaves one.
            PrepareFlow(viewAssigned ? 1 : 0); InitializeFlow(); flow.Play();
            yield return null;
            audio.Commands.Clear();
            Assert.That(VictoryCelebration.SpecialActivations(CurrentBoard()), Is.Empty);

            ReportValidMove(viewAssigned ? TileType.Blue : TileType.Red);

            Assert.That(bootstrap.LevelProgress.Status, Is.EqualTo(LevelStatus.Won));
            Assert.That(bootstrap.LevelProgress.MovesRemaining, Is.EqualTo(viewAssigned ? 0 : 1));
            Assert.That(bootstrap.IsCelebrating || bootstrap.IsBusy, Is.False);
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Outcome));
            Assert.That(hud.OutcomePanel.activeSelf && hud.PlayAgain.interactable, Is.True);
            Assert.That(hud.OutcomeAction.text, Is.EqualTo(viewAssigned ? "Play Again" : "Next Level"));
            Assert.That(audio.Commands, Is.EqualTo(new[] { "stop-special", "stop-shared", "victory" }));
            Assert.That(PlayerPrefs.GetInt(flowKey), Is.EqualTo(viewAssigned ? 2 : 1));
            Assert.That(bootstrap.LevelProgress.IsCelebrationApplied, Is.False);
            if (viewAssigned)
            {
                Assert.That(celebrationView.IsShowing, Is.False);
            }
        }

        [UnityTest]
        public IEnumerator Celebration_FinalLevelWithZeroMoves_FiresTheSpecialsLeft_ThenOffersPlayAgain()
        {
            AssignCelebrationView(timeout: 1000f);
            PrepareFlow(1); InitializeFlow(); flow.Play();
            yield return null;
            var board = CurrentBoard();
            board.SetTile(new GridPosition(2, 2), TileType.TNT);
            boardView.Render(board);
            yield return null;

            ReportValidMove(TileType.Blue);
            var level = bootstrap.LevelProgress;
            Assert.That(level.MovesRemaining, Is.Zero);
            Assert.That(bootstrap.IsCelebrating, Is.True, "Zero moves, but a special is left to fire.");
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Celebrating));
            Assert.That(PlayerPrefs.GetInt(flowKey), Is.EqualTo(2), "The final level's completion is saved at once.");
            Assert.That(hud.OutcomePanel.activeSelf, Is.False);
            var plan = (CelebrationConversionPlan)typeof(BoardBootstrap).GetField("celebrationPlan", Fields).GetValue(bootstrap);
            Assert.That(plan.Conversions, Is.Empty);
            Assert.That(plan.UnconvertedMoves, Is.Zero);
            var run = CurrentCelebration();
            int winningScore = level.Score;

            Assert.That(flow.HandleBack(), Is.True);
            yield return WaitForCelebrationEnd();

            Assert.That(run.State, Is.EqualTo(CelebrationRun.RunState.Completed));
            Assert.That(run.Cleared.ClearedCount, Is.GreaterThan(0));
            Assert.That(level.CelebrationBonus, Is.EqualTo(run.Cleared.ClearedCount * 100), "Only the specials' clears score.");
            Assert.That(level.Score, Is.EqualTo(winningScore + level.CelebrationBonus));
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Outcome));
            Assert.That(hud.OutcomeTitle.text, Is.EqualTo("All Levels Complete"));
            Assert.That(hud.OutcomeAction.text, Is.EqualTo("Play Again"));
            Assert.That(hud.OutcomeScore.text, Is.EqualTo(level.Score.ToString()));

            Assert.That(flow.PlayAgain(), Is.True);
            Assert.That(flow.CurrentLevelIndex, Is.Zero);
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Playing));
            Assert.That(PlayerPrefs.GetInt(flowKey), Is.EqualTo(2));
            yield return null;
            AssertViewsMatchBoard();
        }

        // Teardown (app closing): the work stops and releases what it holds, nothing is scored or revealed, and the
        // win saved at the start survives a reopen.
        [UnityTest]
        public IEnumerator Celebration_Teardown_StopsWithoutScoring_AndTheSavedWinSurvivesAReopen(
            [Values] bool deactivateObject)
        {
            using var audio = new AudioCueProbe();
            Set("soundEffects", audio.Owner);
            AssignCelebrationView(timeout: 1000f);
            PrepareFlow(); InitializeFlow(); flow.Play();
            yield return null;
            audio.Commands.Clear();
            ReportValidMove(TileType.Red);
            var run = CurrentCelebration();
            var level = bootstrap.LevelProgress;
            int winningScore = level.Score;
            yield return null;
            yield return null;
            // Skipped, so the teardown must also release the sound suppression.
            Assert.That(bootstrap.SkipCelebration(), Is.True);

            if (deactivateObject)
            {
                bootstrapObject.SetActive(false);
            }
            else
            {
                bootstrap.enabled = false;
            }

            Assert.That(run.State, Is.EqualTo(CelebrationRun.RunState.Cancelled));
            Assert.That(bootstrap.IsCelebrating || bootstrap.IsBusy, Is.False);
            Assert.That(level.IsCelebrationApplied, Is.False);
            Assert.That(level.Score, Is.EqualTo(winningScore));
            Assert.That(audio.Owner.IsSuppressed, Is.False);
            Assert.That(celebrationView.IsShowing, Is.False);
            Assert.That(boardView.SkipAnimations, Is.False);
            Assert.That(boardView.PendingObjectCount, Is.Zero);
            Assert.That(hud.OutcomePanel.activeSelf, Is.False, "Teardown reveals nothing.");
            Assert.That(audio.Commands, Has.No.Member("victory"));
            Assert.That(new ProgressionStore(flowCatalog.Count, flowKey).Load(), Is.EqualTo(1), "Reopened, the level is complete.");

            yield return null;
            ReportCelebrationEnded(run);
            Assert.That(level.Score, Is.EqualTo(winningScore), "Nothing of the stopped run arrives later.");
            Assert.That(audio.Commands, Has.No.Member("victory"));
            Assert.That(hud.OutcomePanel.activeSelf, Is.False);
        }

        // The current session's celebration fails, has its final redraw fail, or is cancelled because something else
        // redrew its board: no bonus, the winning score is revealed, and the outcome action works.
        [UnityTest]
        public IEnumerator Celebration_FailedOrCancelledRun_RevealsTheWinningScore_AndThePlayerCanGoOn(
            [Values("step", "redraw", "cancel")] string fault)
        {
            using var audio = new AudioCueProbe();
            Set("soundEffects", audio.Owner);
            ConfigureLevel(startingMoveCount: 4, goalTarget: 3);
            AssignCelebrationView(timeout: 1000f);
            bootstrapObject.SetActive(true);
            int ended = 0;
            bootstrap.StartLevel(definition, _ => { }, () => ended++);
            yield return null;
            audio.Commands.Clear();

            ReportValidMove(TileType.Red, TileType.Red, TileType.Red);
            var run = CurrentCelebration();
            var level = bootstrap.LevelProgress;
            int winningScore = level.Score;
            var prefabField = typeof(BoardView).GetField("tilePrefab", Fields);
            object template = prefabField.GetValue(boardView);
            if (fault == "redraw")
            {
                // After a skip only the final redraw needs the prefab, so removing it fails exactly that step.
                Assert.That(bootstrap.SkipCelebration(), Is.True);
                prefabField.SetValue(boardView, null);
            }
            else
            {
                // Wait for the first conversion (a Beam on the Board), then interfere during the gap before the next.
                float deadline = Time.realtimeSinceStartup + 10f;
                while (!HasBeam(CurrentBoard()))
                {
                    Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The first conversion did not happen.");
                    yield return null;
                }

                if (fault == "step")
                {
                    foreach (var view in boardObject.GetComponentsInChildren<TileView>(true))
                    {
                        UnityEngine.Object.DestroyImmediate(view.gameObject);
                    }
                }
                else
                {
                    boardView.Render(CurrentBoard());
                }
            }

            if (fault != "cancel")
            {
                LogAssert.Expect(LogType.Exception, new Regex("."));
            }

            yield return WaitForCelebrationEnd();
            prefabField.SetValue(boardView, template);

            Assert.That(run.State, Is.EqualTo(fault == "cancel"
                ? CelebrationRun.RunState.Cancelled : CelebrationRun.RunState.Failed));
            Assert.That(ended, Is.EqualTo(1), "The outcome is released once.");
            Assert.That(level.IsCelebrationApplied, Is.False);
            Assert.That(level.Score, Is.EqualTo(winningScore));
            Assert.That(hud.OutcomePanel.activeSelf, Is.True);
            Assert.That(hud.OutcomeScore.text, Is.EqualTo(winningScore.ToString()));
            Assert.That(hud.PlayAgain.interactable && hud.OutcomeMenu.interactable, Is.True);
            Assert.That(bootstrap.IsBusy, Is.False);
            Assert.That(boardView.SkipAnimations, Is.False);
            Assert.That(audio.Owner.IsSuppressed, Is.False);
            Assert.That(celebrationView.IsShowing, Is.False);

            // The fixture routes the outcome action to a fresh session.
            hud.PlayAgain.onClick.Invoke();
            Assert.That(bootstrap.LevelProgress.Status, Is.EqualTo(LevelStatus.Playing));
            Assert.That(bootstrap.LevelProgress.Score, Is.Zero);
            Assert.That(hud.OutcomePanel.activeSelf, Is.False);
            yield return null;
            AssertViewsMatchBoard();
        }

        [UnityTest]
        public IEnumerator Celebration_ReplacedSession_EndsSilently_AndALateCompletionChangesNothing()
        {
            using var audio = new AudioCueProbe();
            Set("soundEffects", audio.Owner);
            ConfigureLevel(startingMoveCount: 4, goalTarget: 3);
            AssignCelebrationView(timeout: 1000f);
            bootstrapObject.SetActive(true);
            int oldEnded = 0;
            int newEnded = 0;
            bootstrap.StartLevel(definition, _ => { }, () => oldEnded++);
            yield return null;
            ReportValidMove(TileType.Red, TileType.Red, TileType.Red);
            var oldRun = CurrentCelebration();
            var oldLevel = bootstrap.LevelProgress;
            yield return null;
            yield return null;
            // Skipped, so the replacement must also release the suppression.
            Assert.That(bootstrap.SkipCelebration(), Is.True);
            audio.Commands.Clear();

            bootstrap.StartLevel(definition, _ => { }, () => newEnded++);

            Assert.That(oldRun.State, Is.EqualTo(CelebrationRun.RunState.Cancelled));
            Assert.That(oldLevel.IsCelebrationApplied, Is.False);
            Assert.That(bootstrap.IsCelebrating || bootstrap.IsBusy, Is.False);
            Assert.That(audio.Owner.IsSuppressed, Is.False);
            Assert.That(celebrationView.IsShowing, Is.False);
            var level = bootstrap.LevelProgress;
            Assert.That(level, Is.Not.SameAs(oldLevel));
            Assert.That(level.Status, Is.EqualTo(LevelStatus.Playing));
            Assert.That(hud.OutcomePanel.activeSelf, Is.False);
            Assert.That(hud.Restart.interactable && controller.enabled, Is.True);

            // A late completion of the old run, as its owner loop would report it, reaches nothing.
            ReportCelebrationEnded(oldRun);
            Assert.That(oldEnded + newEnded, Is.Zero);
            Assert.That(level.Score, Is.Zero);
            Assert.That(hud.OutcomePanel.activeSelf, Is.False);
            Assert.That(audio.Commands, Is.Empty, "No sound, and no victory, for the replaced session.");

            // The new session celebrates on its own; the old run still cannot end it.
            ReportValidMove(TileType.Red, TileType.Red, TileType.Red);
            var newRun = CurrentCelebration();
            ReportCelebrationEnded(oldRun);
            Assert.That(bootstrap.IsCelebrating, Is.True);
            Assert.That(bootstrap.SkipCelebration(), Is.True);
            yield return WaitForCelebrationEnd();
            Assert.That(newRun.State, Is.EqualTo(CelebrationRun.RunState.Completed));
            Assert.That(newEnded, Is.EqualTo(1));
            Assert.That(oldEnded, Is.Zero);
            Assert.That(level.IsCelebrationApplied, Is.True);
            int score = level.Score;
            ReportCelebrationEnded(newRun);
            Assert.That(newEnded, Is.EqualTo(1), "A finished run is reported once.");
            Assert.That(level.Score, Is.EqualTo(score));
            yield return null;
            AssertViewsMatchBoard();
        }

        private static bool HasBeam(Board board)
        {
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    TileType tile = board.GetTile(new GridPosition(x, y));
                    if (tile == TileType.HorizontalRocket || tile == TileType.VerticalRocket)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
#endif
