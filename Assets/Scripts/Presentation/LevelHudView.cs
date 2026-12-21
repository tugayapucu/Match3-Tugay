using System;
using Match3.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.Presentation
{
    // Shows the current level's numbers and outcome, and forwards navigation clicks. It owns no rules:
    // LevelProgress calculates values, Bootstrap shows them, and GameFlow supplies navigation callbacks.
    // The scene owns the static labels (MOVES, GOAL, SCORE, FINAL SCORE); only the changing values are written.
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class LevelHudView : MonoBehaviour
    {
        // Writes level and progress values; this view picks the goal sprite and decides when.
        [SerializeField] private HudStatsView stats;
        [SerializeField] private HudStatsView regularStats;
        [SerializeField] private HudStatsView tallStats;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button gameplayMenuButton;

        // One shared panel for both outcomes: hidden while Playing, titled by LevelProgress's status otherwise.
        [SerializeField] private GameObject outcomePanel;
        [SerializeField] private TMP_Text outcomeTitleText;
        [SerializeField] private TMP_Text outcomeScoreText;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private TMP_Text outcomeActionText;
        [SerializeField] private Button outcomeMenuButton;
        // Full-screen dimmer under the root Canvas, outside SafeArea (like ConfirmationDimmer). It and the
        // outcome panel are active only while the level is over and the HUD is visible.
        [SerializeField] private GameObject outcomeDimmer;

        // Which gem to collect. The HUD keeps its own references to the same PNGs as the tiles,
        // so it does not depend on TileView just to borrow its sprite mapping.
        [SerializeField] private Sprite redGoalSprite;
        [SerializeField] private Sprite greenGoalSprite;
        [SerializeField] private Sprite blueGoalSprite;
        [SerializeField] private Sprite yellowGoalSprite;
        [SerializeField] private Sprite purpleGoalSprite;
        [SerializeField] private Sprite orangeGoalSprite;

        // What a Restart click does; replaced (never added to) on every Initialize.
        private Action onRestartRequested;
        private Action onOutcomeRequested;
        private Action onMenuRequested;
        private Action onSettingsRequested;
        private CanvasGroup visibility;
        private bool actionsAvailable = true;
        private bool gameplayActionsAvailable = true;
        private bool levelOver;
        private bool hudVisible = true;
        // A celebrating win keeps its finished outcome hidden, and its buttons unusable, until Bootstrap releases it.
        private bool outcomeHeld;

        public void Initialize(Action onRestartRequested, Action onOutcomeRequested, Action onMenuRequested,
            Action onSettingsRequested = null)
        {
            if (onRestartRequested == null)
            {
                throw new ArgumentNullException(nameof(onRestartRequested));
            }
            if (onOutcomeRequested == null)
            {
                throw new ArgumentNullException(nameof(onOutcomeRequested));
            }
            if (onMenuRequested == null)
            {
                throw new ArgumentNullException(nameof(onMenuRequested));
            }
            ValidateConfiguration();
            this.onRestartRequested = onRestartRequested;
            this.onOutcomeRequested = onOutcomeRequested;
            this.onMenuRequested = onMenuRequested;
            this.onSettingsRequested = onSettingsRequested;
        }

        public void ValidateConfiguration()
        {
            if (stats == null || regularStats == null || tallStats == null
                || stats == regularStats || stats == tallStats || regularStats == tallStats
                || restartButton == null || gameplayMenuButton == null
                || outcomePanel == null || outcomeTitleText == null || outcomeScoreText == null || playAgainButton == null
                || outcomeActionText == null || outcomeMenuButton == null || outcomeDimmer == null)
            {
                throw new InvalidOperationException(
                    "Assign all three distinct stats views, every outcome text, all four buttons, the outcome panel and its dimmer before initializing.");
            }
            stats.ValidateConfiguration();
            regularStats.ValidateConfiguration(requireGoalDetails: true);
            tallStats.ValidateConfiguration(requireGoalDetails: true);

            // Every goal color is checked now, so a missing sprite fails at startup rather than on some later level.
            if (redGoalSprite == null || greenGoalSprite == null || blueGoalSprite == null
                || yellowGoalSprite == null || purpleGoalSprite == null || orangeGoalSprite == null)
            {
                throw new InvalidOperationException("Assign all six goal sprites before initializing.");
            }
        }

        // Unity calls Awake once per component, so each button listener is added exactly once,
        // however many times the level restarts. Restart and the contextual outcome action are separate routes.
        private void Awake()
        {
            visibility = GetComponent<CanvasGroup>();
            if (restartButton != null)
            {
                restartButton.onClick.AddListener(HandleRestartClicked);
            }

            if (playAgainButton != null)
            {
                playAgainButton.onClick.AddListener(HandleOutcomeClicked);
            }
            if (outcomeMenuButton != null)
            {
                outcomeMenuButton.onClick.AddListener(HandleMenuClicked);
            }
            if (gameplayMenuButton != null)
            {
                gameplayMenuButton.onClick.AddListener(HandleSettingsClicked);
            }
        }

        private void OnDestroy()
        {
            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(HandleRestartClicked);
            }

            if (playAgainButton != null)
            {
                playAgainButton.onClick.RemoveListener(HandleOutcomeClicked);
            }
            if (outcomeMenuButton != null)
            {
                outcomeMenuButton.onClick.RemoveListener(HandleMenuClicked);
            }
            if (gameplayMenuButton != null)
            {
                gameplayMenuButton.onClick.RemoveListener(HandleSettingsClicked);
            }
        }

        // Reads the already-calculated values; never changes them.
        public void Show(LevelProgress progress)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            // Checked first, so a missing sprite changes nothing on screen.
            Sprite goalSprite = GetGoalSprite(progress.GoalTileType);
            if (goalSprite == null)
            {
                throw new InvalidOperationException($"Assign the {progress.GoalTileType} goal sprite before showing it.");
            }

            bool finished = progress.Status != LevelStatus.Playing;
            string title = finished ? OutcomeTitle(progress.Status) : null;
            // Tall formats all shared fields and goal details before writing. The other views
            // receive the same validated values even when inactive.
            tallStats.Show(progress, goalSprite);
            regularStats.Show(progress, goalSprite);
            stats.Show(progress, goalSprite);

            levelOver = finished;
            if (levelOver)
            {
                outcomeTitleText.text = title;
                outcomeScoreText.text = progress.Score.ToString();
            }

            RefreshOutcome();
            RefreshActionAvailability();
        }

        // The card has its own sorting Canvas, which stops UI raycasts from consulting this HUD's
        // CanvasGroup, and the dimmer lives outside it. So both are deactivated, not just faded, while hidden.
        private void RefreshOutcome()
        {
            bool showOutcome = levelOver && hudVisible && !outcomeHeld;
            outcomePanel.SetActive(showOutcome);
            outcomeDimmer.SetActive(showOutcome);
        }

        // False while a move is animating, so a player click can never ask for a restart mid-move.
        // One busy gate covers every action; Restart also requires a Playing level.
        public void SetRestartAvailable(bool isAvailable)
        {
            actionsAvailable = isAvailable;
            RefreshActionAvailability();
        }

        private void RefreshActionAvailability()
        {
            restartButton.interactable = actionsAvailable && !levelOver && gameplayActionsAvailable;
            gameplayMenuButton.interactable = actionsAvailable && !levelOver && gameplayActionsAvailable;
            playAgainButton.interactable = actionsAvailable && levelOver && !outcomeHeld;
            outcomeMenuButton.interactable = actionsAvailable && levelOver && !outcomeHeld;
        }

        // Values keep updating while held: the stats show the real moves and score, and the hidden card is ready.
        public void HoldOutcome(bool held)
        {
            outcomeHeld = held;
            RefreshOutcome();
            RefreshActionAvailability();
        }

        // Flow can suppress gameplay commands for a prompt without changing the move's existing busy gate.
        public void SetGameplayActionsAvailable(bool isAvailable)
        {
            gameplayActionsAvailable = isAvailable;
            RefreshActionAvailability();
        }

        private void HandleRestartClicked()
        {
            onRestartRequested?.Invoke();
        }

        private void HandleSettingsClicked() => onSettingsRequested?.Invoke();

        private void HandleOutcomeClicked()
        {
            onOutcomeRequested?.Invoke();
        }

        private void HandleMenuClicked()
        {
            onMenuRequested?.Invoke();
        }

        // Flow supplies the one-based catalog position and total; this only forwards display values.
        public void SetLevel(int number, int count)
        {
            tallStats.ShowLevel(number, count);
            regularStats.ShowLevel(number, count);
            stats.ShowLevel(number, count);
        }

        // Flow knows the catalog position; this view does not decide whether the final level was won.
        public void SetOutcomePresentation(string title, string actionLabel)
        {
            outcomeTitleText.text = title;
            outcomeActionText.text = actionLabel;
        }

        // Keep layout objects active: the camera fitter still reads their rectangles behind flow UI.
        public void SetVisible(bool visible)
        {
            visibility.alpha = visible ? 1f : 0f;
            visibility.interactable = visible;
            visibility.blocksRaycasts = visible;
            hudVisible = visible;
            RefreshOutcome();
        }

        // LevelProgress only accepts a normal color as the goal, so anything else is a programming error.
        private Sprite GetGoalSprite(TileType goal)
        {
            switch (goal)
            {
                case TileType.Red: return redGoalSprite;
                case TileType.Green: return greenGoalSprite;
                case TileType.Blue: return blueGoalSprite;
                case TileType.Yellow: return yellowGoalSprite;
                case TileType.Purple: return purpleGoalSprite;
                case TileType.Orange: return orangeGoalSprite;
                default: throw new ArgumentOutOfRangeException(nameof(goal), goal, "The goal must be a normal color.");
            }
        }

        private static string OutcomeTitle(LevelStatus status)
        {
            switch (status)
            {
                case LevelStatus.Won: return "Level Complete!";
                case LevelStatus.Lost: return "Out of Moves";
                default: throw new ArgumentOutOfRangeException(nameof(status), status, "Only a finished level has an outcome.");
            }
        }
    }
}
