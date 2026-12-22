using System.Collections;
using System.Linq;
using Match3.Core;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Match3.Presentation.Tests
{
    // Step 18.6.3d: the production scene's Victory Celebration. SampleScene assigns the GALACTIC BONUS bar to Bootstrap,
    // so a real winning move celebrates, and a real touch on the real Skip button ends it.
    public partial class SceneTouchInputTests
    {
        private VictoryCelebrationView SceneCelebration => Read<VictoryCelebrationView>(bootstrap, "celebrationView");

        [UnityTest]
        public IEnumerator Celebration_RealWinningTouch_SavesFirst_StaysLocked_AndOnlyTheRealSkipTouchEndsIt()
        {
            var celebration = SceneCelebration;
            Assert.That(celebration, Is.Not.Null, "SampleScene assigns the celebration view.");
            Assert.That(celebration.isActiveAndEnabled && bootstrap.isActiveAndEnabled && flow.isActiveAndEnabled, Is.True);
            var bar = Read<RectTransform>(celebration, "content");
            var skip = Read<Button>(celebration, "skipButton");
            var controls = Read<CanvasGroup>(celebration, "gameplayControls");
            Assert.That(bar.gameObject.activeSelf, Is.False, "Hidden outside a celebration.");
            Assert.That(celebration.IsShowing, Is.False);

            // One goal tile short of the target, through the same resolved-move facts other scene tests report; the
            // winning move itself is a real touch swap through the real controller.
            var level = bootstrap.LevelProgress;
            ReportMove(new ResolutionResult(Enumerable.Repeat(level.GoalTileType, level.GoalTarget - 1)));
            Assert.That(level.Status, Is.EqualTo(LevelStatus.Playing));
            yield return null;
            Physics2D.SyncTransforms();
            var move = FindGoalMove();
            Assert.That(move.first, Is.Not.EqualTo(move.second), "The board must offer a goal match.");
            int movesBeforeWin = level.MovesRemaining;
            string victory = Read<AudioClip>(bootstrap.SoundEffects, "victory").name;
            Vector2 firstPoint = inputCamera.WorldToScreenPoint(boardView.GetTileView(move.first).transform.position);
            Vector2 secondPoint = inputCamera.WorldToScreenPoint(boardView.GetTileView(move.second).transform.position);
            QueuePress(1, firstPoint); yield return null;
            QueueRelease(1, firstPoint); yield return null;
            Assert.That(controller.SelectedPosition, Is.EqualTo(move.first));
            QueuePress(2, secondPoint); yield return null;
            QueueRelease(2, secondPoint); yield return null;
            Assert.That(bootstrap.IsBusy, Is.True, "The touch must enter normal move resolution.");

            // From the move into the celebration, every frame stays busy: no unlocked gap, and no save before the win.
            float deadline = Time.realtimeSinceStartup + 10f;
            while (flow.Mode != GameFlowMode.Celebrating)
            {
                Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Playing));
                Assert.That(bootstrap.IsBusy, Is.True, "The move lock must hand over to the celebration without a gap.");
                Assert.That(PlayerPrefs.HasKey(progressKey), Is.False);
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The winning move did not start a celebration.");
                yield return null;
            }

            // The win is saved by the frame the celebration exists, before any activation pass or round of it.
            var run = Read<CelebrationRun>(bootstrap, "celebration");
            var plan = Read<CelebrationConversionPlan>(bootstrap, "celebrationPlan");
            Assert.That(PlayerPrefs.GetInt(progressKey), Is.EqualTo(1));
            Assert.That(flow.Progression, Is.EqualTo(1));
            Assert.That(run.ActivationPasses, Is.Zero);
            Assert.That(run.RoundsCompleted, Is.Zero);
            Assert.That(level.Status, Is.EqualTo(LevelStatus.Won));
            int moves = level.MovesRemaining;
            int winningScore = level.Score;
            Assert.That(moves, Is.EqualTo(movesBeforeWin - 1));
            Assert.That(plan.Conversions.Count, Is.EqualTo(Mathf.Min(moves, VictoryCelebration.MaxConversions)));
            Assert.That(plan.UnconvertedMoves, Is.EqualTo(moves - plan.Conversions.Count));

            // Banner and Skip are up; the gameplay row underneath is hidden and takes no touches.
            Assert.That(celebration.IsShowing && bar.gameObject.activeInHierarchy, Is.True);
            Assert.That(Read<TMP_Text>(celebration, "titleText").text, Is.EqualTo("GALACTIC BONUS"));
            Assert.That(Read<TMP_Text>(celebration, "detailText").text,
                Is.EqualTo(VictoryCelebrationView.DetailText(plan.Conversions.Count, plan.UnconvertedMoves)));
            Assert.That(bar.GetComponentsInChildren<Graphic>().Where(g => g.raycastTarget), Is.EquivalentTo(new[] { skip.image }),
                "Only the Skip button takes touches; the banner is decorative.");
            Assert.That(skip.interactable, Is.True);
            Assert.That((controls.alpha, controls.interactable, controls.blocksRaycasts), Is.EqualTo((0f, false, false)));

            // Watched frames: everything else is refused, and the HUD keeps the real moves and the winning score.
            var gameplayMenu = Read<Button>(hud, "gameplayMenuButton");
            var restart = Read<Button>(hud, "restartButton");
            deadline = Time.realtimeSinceStartup + 10f;
            while (run.ActivationPasses == 0)
            {
                AssertCelebrationLocked(moves, winningScore);
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The first activation pass did not start.");
                yield return null;
            }
            AssertCelebrationLocked(moves, winningScore);

            // Real touches on the board and on the hidden gameplay buttons reach nothing.
            Vector2 tile = inputCamera.WorldToScreenPoint(boardView.GetTileView(new GridPosition(3, 3)).transform.position);
            QueuePress(3, tile); yield return null; yield return null;
            QueueRelease(3, tile); yield return null; yield return null;
            Assert.That(controller.SelectedPosition, Is.Null);
            foreach (var hidden in new[] { gameplayMenu, restart })
            {
                Vector2 point = CenterOf(hidden);
                Assert.That(HitsAt(point).Any(hit => hit.gameObject.transform.IsChildOf(hidden.transform)), Is.False,
                    hidden.name + " is hidden under the celebration.");
                QueuePress(4, point); yield return null; yield return null;
                QueueRelease(4, point); yield return null; yield return null;
            }
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Celebrating));
            AssertCelebrationLocked(moves, winningScore);
            Assert.That(run.State, Is.EqualTo(CelebrationRun.RunState.Running), "This celebration must still be running for the Skip touch.");

            // The real Skip button acts on release, once.
            int playbackBeforeSkip = playbackCommands.Count;
            Canvas.ForceUpdateCanvases();
            Vector2 skipPoint = CenterOf(skip);
            Assert.That(HitsAt(skipPoint).FirstOrDefault().gameObject, Is.SameAs(skip.image.gameObject));
            QueuePress(5, skipPoint); yield return null; yield return null;
            Assert.That(run.IsSkipping, Is.False, "Skip acts on release.");
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Celebrating));
            QueueRelease(5, skipPoint); yield return null;
            deadline = Time.realtimeSinceStartup + 10f;
            while (flow.Mode == GameFlowMode.Celebrating)
            {
                Assert.That(run.IsSkipping, Is.True);
                Assert.That(skip.interactable, Is.False, "One Skip per celebration.");
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The skipped celebration did not reveal.");
                yield return null;
            }

            // The outcome appears only now, with the final score; the celebration UI is gone and takes no touches.
            Assert.That(run.State, Is.EqualTo(CelebrationRun.RunState.Completed));
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Outcome));
            Assert.That(bootstrap.IsBusy, Is.False);
            Assert.That(celebration.IsShowing || bar.gameObject.activeInHierarchy, Is.False);
            Assert.That(HitsAt(skipPoint).Any(hit => hit.gameObject.transform.IsChildOf(bar)), Is.False);
            Assert.That((controls.alpha, controls.interactable, controls.blocksRaycasts), Is.EqualTo((1f, true, true)));
            Assert.That(Read<GameObject>(hud, "outcomePanel").activeSelf, Is.True);
            Assert.That(level.IsCelebrationApplied, Is.True);
            Assert.That(level.Score, Is.GreaterThan(winningScore));
            Assert.That(Read<TMP_Text>(hud, "outcomeScoreText").text, Is.EqualTo(level.Score.ToString()));
            Assert.That(level.MovesRemaining, Is.EqualTo(moves), "The moves counter keeps its real value.");
            Assert.That(PlayerPrefs.GetInt(progressKey), Is.EqualTo(1), "Saved once, at the win.");
            Assert.That(playbackCommands.Skip(playbackBeforeSkip).Count(command => command == victory), Is.EqualTo(1));
            Assert.That(playbackCommands.Last(), Is.EqualTo(victory), "The victory sound plays once, at the reveal.");
            // Step 18.6.4b: suppression during Skip is SFX-only; the music was never paused or restarted.
            Assert.That(music.IsMuted, Is.False);
            Assert.That(musicCommands, Is.EqualTo(new[] { "play" }), "Skip and the reveal leave the music playing.");
            yield return VerifyOutcomeTouch(1);
        }

        private void AssertCelebrationLocked(int moves, int score)
        {
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Celebrating));
            Assert.That(bootstrap.IsBusy, Is.True);
            Assert.That(controller.enabled, Is.False);
            Assert.That(flow.Restart() || flow.OpenSettings() || flow.ReturnToMenu() || flow.Next() || flow.Retry()
                || flow.PlayAgain(), Is.False, "Navigation is refused while celebrating.");
            Assert.That(Read<Button>(hud, "restartButton").interactable, Is.False);
            Assert.That(Read<GameObject>(hud, "outcomePanel").activeSelf, Is.False, "The outcome waits for the reveal.");
            Assert.That(Read<GameObject>(hud, "outcomeDimmer").activeSelf, Is.False, "No dimmer covers the board.");
            Assert.That(bootstrap.LevelProgress.MovesRemaining, Is.EqualTo(moves));
            Assert.That(bootstrap.LevelProgress.Score, Is.EqualTo(score));
        }

        [UnityTest]
        public IEnumerator Celebration_FinalLevel_IsSavedAtTheWin_AndRevealsAllLevelsCompleteAfterTheRealSkip()
        {
            int count = Read<LevelCatalog>(flow, "catalog").Count;
            for (int index = 0; index + 1 < count; index++)
            {
                yield return WinCurrentLevel();
                Assert.That(flow.Next(), Is.True);
            }

            Assert.That(flow.CurrentLevelIndex, Is.EqualTo(count - 1));
            var level = bootstrap.LevelProgress;
            ReportMove(new ResolutionResult(Enumerable.Repeat(level.GoalTileType, level.GoalTarget)));
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Celebrating), "The final level celebrates its moves left.");
            Assert.That(PlayerPrefs.GetInt(progressKey), Is.EqualTo(count), "Saved at the win, before the celebration.");
            Assert.That(Read<GameObject>(hud, "outcomePanel").activeSelf, Is.False);
            Assert.That(SceneCelebration.IsShowing, Is.True);

            yield return CompleteCelebration();
            Assert.That(Read<TMP_Text>(hud, "outcomeTitleText").text, Is.EqualTo("All Levels Complete"));
            Assert.That(Read<TMP_Text>(hud, "outcomeActionText").text, Is.EqualTo("Play Again"));
            Assert.That(Read<GameObject>(hud, "outcomePanel").activeSelf, Is.True);
            Assert.That(level.IsCelebrationApplied, Is.True);
            Assert.That(PlayerPrefs.GetInt(progressKey), Is.EqualTo(count));
            yield return VerifyOutcomeTouch(0);
            Assert.That(PlayerPrefs.GetInt(progressKey), Is.EqualTo(count), "Play Again keeps the completed save.");
        }

        // The bar replaces the gameplay row in every tier: inside the SafeArea, clear of the board panel and the top HUD,
        // with the longest supported message on one line and a full-size Skip target. Measurements go to the log.
        [UnityTest]
        public IEnumerator CelebrationBar_FitsEveryTier_InsideTheSafeArea_ClearOfTheBoardAndHud_WithTheLongestMessage()
        {
            var celebration = SceneCelebration;
            var bar = Read<RectTransform>(celebration, "content");
            var title = Read<TMP_Text>(celebration, "titleText");
            var detail = Read<TMP_Text>(celebration, "detailText");
            var skip = Read<Button>(celebration, "skipButton");
            var shell = bar.Find("Banner/Shell") as RectTransform;
            Assert.That(shell, Is.Not.Null);
            var layout = hud.GetComponentInParent<SafeAreaLayout>();
            var row = layout.BottomControls;

            var areas = new[]
            {
                (HudTier.Regular, new Rect(0, 0, 1080, 1920)),
                (HudTier.Compact, new Rect(0, 0, 1080, 1200)),
                (HudTier.Compact, new Rect(190, 260, 700, 1400)),
                // The narrowest supported gameplay profile, where the gameplay buttons reach their 220 u minimum.
                (HudTier.Compact, new Rect(268, 0, 544, 1920)),
                (HudTier.Tall, new Rect(88, 30, 904, 1860)),
            };
            var cells = new float[areas.Length];
            for (int i = 0; i < areas.Length; i++)
            {
                yield return ApplySafeArea(areas[i].Item2);
                cells[i] = BoardCellPixels();
            }

            yield return ApplySafeArea(areas[0].Item2);
            yield return WinWithoutCompleting();
            // Catalog level moves top out at 30: twelve Beams and eighteen flat-point moves is the longest reward message.
            // The specials-only message is the longest message that offers no reward.
            string longest = VictoryCelebrationView.DetailText(VictoryCelebration.MaxConversions, 18);
            Assert.That(longest, Is.EqualTo("+12 Beams · +1800 points"));
            string specialsOnly = VictoryCelebrationView.DetailText(0, 0);
            Assert.That(specialsOnly, Is.EqualTo("Remaining specials fire"));

            for (int i = 0; i < areas.Length; i++)
            {
                var (tier, area) = areas[i];
                yield return ApplySafeArea(area);
                Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Celebrating), "The measurement must finish within the celebration.");
                AssertActiveStats(tier);
                Assert.That(BoardCellPixels(), Is.EqualTo(cells[i]).Within(.01f), "The celebration never changes the board size.");
                Canvas.ForceUpdateCanvases();
                title.ForceMeshUpdate();
                float scale = layout.GetComponentInParent<Canvas>().scaleFactor;

                Rect safe = ScreenRect(layout.SafeAreaRoot);
                Rect content = ScreenRect(bar);
                Rect shellRect = ScreenRect(shell);
                Rect skipRect = ScreenRect((RectTransform)skip.transform);
                Rect touch = EffectiveTouchRect(skip.image);
                Rect top = ScreenRect(layout.TopBar);
                Rect rowRect = ScreenRect(row);
                Rect board = BoardPanelScreenRect();
                string where = tier + " " + area;

                Assert.That(content.yMin, Is.EqualTo(rowRect.yMin).Within(.5f), where + ": the bar takes the row's place.");
                Assert.That(content.height, Is.EqualTo(rowRect.height).Within(.5f), where);
                Assert.That(content.width, Is.EqualTo(top.width).Within(.5f), where + ": as wide as the top HUD.");
                Assert.That(Inside(safe, content) && Inside(safe, touch), Is.True, where + ": inside the SafeArea.");
                Assert.That(content.yMax, Is.LessThan(board.yMin), where + ": clear of the board panel.");
                Assert.That(content.Overlaps(top), Is.False, where + ": clear of the top HUD.");
                Assert.That(shellRect.Overlaps(skipRect), Is.False, where + ": banner and Skip never overlap.");
                Assert.That(touch.height / scale, Is.GreaterThanOrEqualTo(144f - .5f), where + ": Skip keeps the 144 u target.");
                Assert.That(HitsAt(skipRect.center).FirstOrDefault().gameObject, Is.SameAs(skip.image.gameObject), where);
                Assert.That(row.sizeDelta, Is.EqualTo(HudTierLayout.FitControls(tier, area.width).ButtonHeight * Vector2.up
                    + HudTierLayout.FitControls(tier, area.width).RowWidth * Vector2.right), where + ": the row geometry is unchanged.");
                bool narrow = content.width / scale < VictoryCelebrationView.NarrowBelowWidth;
                Assert.That(skipRect.width / scale, Is.EqualTo(narrow ? HudTierLayout.MinButtonWidth : VictoryCelebrationView.SkipWidth)
                    .Within(.5f), where + ": Skip width.");
                Assert.That((skipRect.xMin - shellRect.xMax) / scale, Is.EqualTo(narrow ? VictoryCelebrationView.NarrowGap
                    : VictoryCelebrationView.Gap).Within(.5f), where + ": gap between banner and Skip.");
                Rect titleGlyphs = GlyphScreenRect(title);
                AssertFitsBanner(title, titleGlyphs, shellRect, where);
                string sizes = "title=" + title.fontSize.ToString("0.#") + "pt";
                foreach (string message in new[] { longest, specialsOnly })
                {
                    detail.text = message;
                    detail.ForceMeshUpdate();
                    Rect detailGlyphs = GlyphScreenRect(detail);
                    AssertFitsBanner(detail, detailGlyphs, shellRect, where + " '" + message + "'");
                    Assert.That(titleGlyphs.yMin, Is.GreaterThanOrEqualTo(detailGlyphs.yMax - .5f), where + ": the two lines do not overlap.");
                    sizes += " '" + message + "'=" + detail.fontSize.ToString("0.#") + "pt";
                }

                Debug.Log($"CELEBRATION-LAYOUT {where} scale={scale:0.###} narrow={narrow} bar={content.width / scale:0.#}x{content.height / scale:0.#} " +
                    $"shell={shellRect.width / scale:0.#} skip={skipRect.width / scale:0.#}x{skipRect.height / scale:0.#} " +
                    $"touch={touch.height / scale:0.#} gapBoard={(board.yMin - content.yMax) / scale:0.#} " +
                    $"gapHud={(top.yMin - content.yMax) / scale:0.#} safeBottom={(content.yMin - safe.yMin) / scale:0.#} {sizes}");
            }

            yield return ApplySafeArea(areas[0].Item2);
            yield return CompleteCelebration();
            Assert.That(bar.gameObject.activeInHierarchy, Is.False);
        }

        // One line, nothing cut off, every glyph inside the banner shell.
        private static void AssertFitsBanner(TMP_Text text, Rect glyphs, Rect banner, string where)
        {
            Assert.That(text.textInfo.lineCount, Is.EqualTo(1), where + ": " + text.name + " stays on one line.");
            Assert.That(text.isTextOverflowing, Is.False, where + ": " + text.name + " fits at or above its minimum size.");
            Assert.That(Inside(banner, glyphs), Is.True, where + ": " + text.name + " draws inside the banner.");
        }

        // A synthetic win on the current level that leaves the celebration running.
        private IEnumerator WinWithoutCompleting()
        {
            var level = bootstrap.LevelProgress;
            ReportMove(new ResolutionResult(Enumerable.Repeat(level.GoalTileType, level.GoalTarget)));
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Celebrating));
            yield return null;
        }

        // The visible board panel: 8.4 cells square around the 8x8 grid's centre.
        private Rect BoardPanelScreenRect()
        {
            Vector3 first = boardView.GetTileView(new GridPosition(0, 0)).transform.position;
            Vector3 last = boardView.GetTileView(new GridPosition(7, 7)).transform.position;
            Vector3 center = (first + last) / 2f;
            Vector2 low = inputCamera.WorldToScreenPoint(center - new Vector3(4.2f, 4.2f));
            Vector2 high = inputCamera.WorldToScreenPoint(center + new Vector3(4.2f, 4.2f));
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        private static Rect GlyphScreenRect(TMP_Text text)
        {
            float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
            TMP_TextInfo info = text.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo character = info.characterInfo[i];
                if (!character.isVisible) continue;
                Vector2 low = RectTransformUtility.WorldToScreenPoint(null, text.transform.TransformPoint(character.vertex_BL.position));
                Vector2 high = RectTransformUtility.WorldToScreenPoint(null, text.transform.TransformPoint(character.vertex_TR.position));
                xMin = Mathf.Min(xMin, low.x);
                yMin = Mathf.Min(yMin, low.y);
                xMax = Mathf.Max(xMax, high.x);
                yMax = Mathf.Max(yMax, high.y);
            }
            Assert.That(xMax, Is.GreaterThan(xMin), text.name + " must draw visible characters.");
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private static bool Inside(Rect outer, Rect inner)
        {
            const float tolerance = .5f;
            return inner.xMin >= outer.xMin - tolerance && inner.xMax <= outer.xMax + tolerance
                && inner.yMin >= outer.yMin - tolerance && inner.yMax <= outer.yMax + tolerance;
        }
    }
}
