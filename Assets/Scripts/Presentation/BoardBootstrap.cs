using System;
using System.Collections;
using Match3.Core;
using UnityEngine;

namespace Match3.Presentation
{
    // Composition root: the one place that wires the logical board to its view, input and resolution at startup.
    // BoardGenerator and BoardView never reference each other; this class connects them.
    public sealed class BoardBootstrap : MonoBehaviour
    {
        // Board generation settings, editable in the Inspector.
        [SerializeField] private int width = 8;
        [SerializeField] private int height = 8;
        [SerializeField] private TileType[] palette =
        {
            TileType.Red, TileType.Green, TileType.Blue,
            TileType.Yellow, TileType.Purple, TileType.Orange
        };

        // Seconds for the gravity and refill animations during match resolution.
        [SerializeField] private float fallDuration = 0.15f;
        [SerializeField] private float refillDuration = 0.15f;

        // Scoring remains a game-wide rule.
        [SerializeField] private int pointsPerClearedTile = 100;

        // The view that will display the generated board; assign it in the Inspector.
        [SerializeField] private BoardView boardView;
        // Explicit scene references keep startup wiring here instead of using global lookups.
        [SerializeField] private BoardInputController inputController;
        [SerializeField] private Camera inputCamera;
        // Shows moves, score, goal and outcome, and offers Restart.
        [SerializeField] private LevelHudView levelHud;
        [SerializeField] private GameSoundEffects soundEffects;
        // Optional, like soundEffects: without it a win shows the outcome at once, as before Victory Celebration.
        [SerializeField] private VictoryCelebrationView celebrationView;
        // Optional: without it the game simply never suggests a move.
        [SerializeField] private MoveHintView moveHint;
        // Seconds of watched celebration before it is skipped automatically. Presentation time only: the logical
        // round budget (VictoryCelebration.MaxResolutionRounds) is separate and unchanged by this.
        [SerializeField] private float celebrationTimeout = 6f;

        // The current session's authoritative instance, shared by the view, input and resolution runner.
        private Board board;
        // A private copy of the validated starting tiles, kept for dead-board recovery. It is never shown, never handed
        // to input or resolution, and never changed; every restart replaces it with a new copy.
        private Board startingBoard;
        // The session's refill stream, the same instance the resolution runner uses. Dead-board recovery draws from it
        // only when it actually replaces a board, so a game without recovery replays exactly as before.
        private System.Random refillRandom;
        // The session's own stream for the celebration's conversions; it never advances refill or targeting.
        private System.Random celebrationRandom;
        private BoardResolutionRunner resolution;
        private LevelProgress levelProgress;
        private Action<LevelStatus> onLevelEnded;
        private Action onCelebrationEnded;
        private bool inputAvailable = true;

        // The current session's celebration, from the winning move until it ends; all three are null otherwise.
        // A run that is no longer this field belongs to a replaced or torn-down session and changes nothing.
        private CelebrationRun celebration;
        private CelebrationConversionPlan celebrationPlan;
        private Coroutine celebrationOwner;

        // Null until a session is created; replaced on every successful StartLevel, including same-level retry.
        public LevelProgress LevelProgress => levelProgress;
        // A celebration counts as busy from the winning move until its outcome is revealed, so no frame in between
        // offers input, Restart or navigation.
        public bool IsBusy => celebration != null || (inputController != null && inputController.IsInputLocked);
        public bool IsCelebrating => celebration != null;
        public GameSoundEffects SoundEffects => soundEffects;

        // Unity calls Start once, before the first frame, after every object's Awake.
        private void Start()
        {
            // Android ignores vSyncCount; request 60 fps once, leaving Editor/desktop pacing unchanged.
            if (Application.platform == RuntimePlatform.Android)
            {
                Application.targetFrameRate = 60;
            }

            // GameFlow owns launch. With no supplied session, board input stays unavailable.
            ApplyInputAvailability();
        }

        // Teardown (the app closing or this object going away): the celebration stops and releases what it holds, but
        // nothing is scored or revealed. Progression was already saved when the level was won.
        private void OnDisable()
        {
            EndCelebration(reveal: false);
        }

        // Flow availability is separate from the resolving move's lock. Disabling the component does not stop
        // its coroutine; a terminal level can never be re-enabled by this gate.
        public void SetInputAvailable(bool available)
        {
            if (inputController == null)
            {
                throw new InvalidOperationException("Assign a BoardInputController before gating input.");
            }

            inputAvailable = available;
            ApplyInputAvailability();
        }

        // The same supplied definition creates a deterministic fresh session. Navigation belongs to the caller.
        // onCelebrationEnded is called once when a celebrating win reveals its outcome; never for a replaced session.
        public void StartLevel(LevelDefinition definition, Action<LevelStatus> onLevelEnded,
            Action onCelebrationEnded = null)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (onLevelEnded == null)
            {
                throw new ArgumentNullException(nameof(onLevelEnded));
            }
            if (boardView == null)
            {
                throw new InvalidOperationException("Assign a BoardView before starting.");
            }

            if (inputController == null)
            {
                throw new InvalidOperationException("Assign a BoardInputController before starting.");
            }

            if (inputCamera == null)
            {
                throw new InvalidOperationException("Assign an input Camera before starting.");
            }

            if (levelHud == null)
            {
                throw new InvalidOperationException("Assign a LevelHudView before starting.");
            }

            // A running move still owns the board and its views; there is no safe way to swap them mid-animation.
            if (inputController.IsInputLocked)
            {
                throw new InvalidOperationException("Wait for the current move to finish before starting the level.");
            }

            if (!(celebrationTimeout > 0f) || float.IsInfinity(celebrationTimeout))
            {
                throw new InvalidOperationException("Celebration timeout must be finite and positive.");
            }

            // A cross-setting rule only this class can check: a goal colour that never spawns could never be won.
            if (Array.IndexOf(palette, definition.GoalTileType) < 0)
            {
                throw new InvalidOperationException($"The goal tile type {definition.GoalTileType} is not in the palette.");
            }

            // Inspector values a move would otherwise read only after input locks: fail here, before the first move.
            boardView.ValidateConfiguration(palette);
            levelHud.ValidateConfiguration();
            if (celebrationView != null)
            {
                celebrationView.ValidateConfiguration();
            }

            if (moveHint != null)
            {
                moveHint.ValidateConfiguration();
            }

            // Build and validate the new session first, so a bad setting fails before the current level is touched.
            var newProgress = new LevelProgress(definition.StartingMoveCount, definition.GoalTileType,
                definition.GoalTarget, pointsPerClearedTile);
            // Stable and playable: no match now and at least one legal move.
            var newBoard = BoardGenerator.GeneratePlayable(width, height, palette, definition.Seed);
            var newStartingBoard = new Board(newBoard.Width, newBoard.Height);
            newStartingBoard.CopyTilesFrom(newBoard);
            // Recreate the independent streams per session: targeting draws must never advance refill.
            var newRefillRandom = new System.Random(definition.Seed);
            var targetingRandom = new System.Random(unchecked(definition.Seed ^ 0x5EED1234));
            // A third stream, used only by a celebrating win, so a celebration can never change gameplay draws.
            var newCelebrationRandom = new System.Random(unchecked(definition.Seed ^ 0x0CE1EB8A));
            var newResolution = new BoardResolutionRunner(
                newBoard, boardView, palette, newRefillRandom, fallDuration, refillDuration, targetingRandom, soundEffects,
                newProgress);

            // The replaced session's celebration ends silently: no bonus, outcome, sound or callback reaches anyone.
            EndCelebration(reveal: false);

            // Cycle enabled input so OnEnable re-arms the same-update UI-tap guard for the new session.
            inputController.enabled = false;
            this.onLevelEnded = onLevelEnded;
            this.onCelebrationEnded = onCelebrationEnded;
            levelProgress = newProgress;
            board = newBoard;
            startingBoard = newStartingBoard;
            refillRandom = newRefillRandom;
            celebrationRandom = newCelebrationRandom;
            resolution = newResolution;
            // Render destroys the previous level's tile views and registers new ones.
            boardView.Render(board);
            // Pass the same authoritative instance after its tile visuals have been created.
            // Initialize replaces the callback (it is never added twice) and clears any selection.
            inputController.Initialize(
                board, boardView, inputCamera, resolution, HandleValidMoveResolved, HandleBusyChanged, soundEffects);
            if (moveHint != null)
            {
                moveHint.BeginSession(board, boardView, inputController, levelProgress);
            }

            ApplyInputAvailability();
            levelHud.HoldOutcome(false);
            levelHud.Show(levelProgress);
            levelHud.SetRestartAvailable(true);
        }

        // Called by the input controller once per valid move, after the board is stable again.
        private void HandleValidMoveResolved(ResolutionResult result)
        {
            levelProgress.ApplyValidMove(result);
            // Before the HUD shows the win, so a celebrating win never flashes its outcome card.
            if (levelProgress.Status == LevelStatus.Won)
            {
                PrepareCelebration();
            }

            levelHud.Show(levelProgress);

            // Won or Lost: no new move may start. This is the level's outcome, not the controller's
            // per-move lock; the controller still finishes its own cleanup after this returns.
            if (levelProgress.Status != LevelStatus.Playing)
            {
                ApplyInputAvailability();
                // Synchronous notification while FinishSwap still owns the lock. Never navigate here.
                // The flow saves progression here, before the celebration takes its first step.
                try
                {
                    onLevelEnded(levelProgress.Status);
                }
                catch
                {
                    // The flow did not accept the win: show it plainly rather than leave a held outcome behind.
                    EndCelebration(reveal: false);
                    levelHud.HoldOutcome(false);
                    throw;
                }

                if (celebration != null)
                {
                    celebrationOwner = StartCoroutine(OwnCelebration(celebration));
                }

                return;
            }

            // Still playing on a settled board: if no legal move is left, Core replaces the tiles in place.
            // Moves, score and goal are untouched. The controller still holds the input lock until this returns,
            // so the player never sees an unlocked dead board.
            if (DeadBoardRecovery.RecoverIfDead(board, palette, refillRandom, startingBoard))
            {
                boardView.Render(board);
            }
        }

        // Restart is offered only while no move is running: the button mirrors the controller's busy state,
        // pushed to us at the start and end of each move instead of polled every frame.
        private void HandleBusyChanged(bool isBusy)
        {
            // The winning move's cleanup reports "not busy" while its celebration is still running.
            levelHud.SetRestartAvailable(!isBusy && celebration == null);
        }

        // Back and the celebration view's Skip both come here. Returns false when there is nothing new to skip, so a
        // repeated request is harmless. The run finishes the same Core steps, with the same draws, without views or sound.
        public bool SkipCelebration()
        {
            if (celebration == null || celebration.IsSkipping || celebration.State != CelebrationRun.RunState.Running)
            {
                return false;
            }

            // Silence first: the sounds already playing stop, and later requests are dropped until the celebration ends.
            if (soundEffects != null)
            {
                soundEffects.SetSuppressed(true);
            }

            celebration.Skip();
            return true;
        }

        // Decides at the win, inside the move lock, whether to celebrate: only with a view, and only if there is something
        // to show (moves left to convert, or specials on the board). The run is created now, so the session is busy
        // without a gap; it takes its first step a frame later, after the move's cleanup.
        private void PrepareCelebration()
        {
            if (celebrationView == null || !isActiveAndEnabled)
            {
                return;
            }

            int moves = levelProgress.MovesRemaining;
            if (moves == 0 && VictoryCelebration.SpecialActivations(board).Count == 0)
            {
                return;
            }

            try
            {
                CelebrationConversionPlan plan = VictoryCelebration.PlanConversions(board, moves, celebrationRandom);
                celebration = resolution.StartCelebration(plan);
                celebrationPlan = plan;
                levelHud.HoldOutcome(true);
                levelHud.SetRestartAvailable(false);
                celebrationView.Show(plan.Conversions.Count, plan.UnconvertedMoves, () => SkipCelebration());
            }
            catch (Exception exception)
            {
                // A celebration that cannot start must not cost the win: fall back to the immediate outcome.
                Debug.LogException(exception, this);
                EndCelebration(reveal: false);
                levelHud.HoldOutcome(false);
            }
        }

        // The owner loop. Presentation time is measured in frame time from the first step; past the timeout the
        // celebration is skipped once, which still completes the same logical calculation.
        private IEnumerator OwnCelebration(CelebrationRun run)
        {
            yield return null;
            float elapsed = 0f;
            while (TickCelebration(run))
            {
                yield return null;
                elapsed += Time.deltaTime;
                if (elapsed >= celebrationTimeout)
                {
                    SkipCelebration();
                }
            }

            CompleteCelebration(run);
        }

        // Tick reports step failures through the run's state. Anything it throws itself must still end the celebration
        // (an exception escaping a coroutine would leave the session busy forever): the run is then cancelled at the end.
        private bool TickCelebration(CelebrationRun run)
        {
            try
            {
                return run.Tick();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                return false;
            }
        }

        // Only the current session's run can reveal an outcome; a replaced or torn-down run, or a second call, does nothing.
        private void CompleteCelebration(CelebrationRun run)
        {
            if (run != null && ReferenceEquals(run, celebration))
            {
                celebrationOwner = null; // Called from that coroutine, which is ending: never stop it from inside.
                EndCelebration(reveal: true);
            }
        }

        // Ends the current celebration once; later calls find nothing. Every cleanup step runs even if another fails.
        // reveal: the session is still current, so it is scored and its outcome shown. Otherwise (teardown, a replacing
        // session, or a celebration that could not start) nothing of the session changes: no bonus, no outcome, no sound.
        private void EndCelebration(bool reveal)
        {
            CelebrationRun run = celebration;
            if (run == null)
            {
                return;
            }

            CelebrationConversionPlan plan = celebrationPlan;
            Coroutine owner = celebrationOwner;
            celebration = null;
            celebrationPlan = null;
            celebrationOwner = null;

            if (owner != null)
            {
                StopCoroutine(owner);
            }

            // A finished run ignores Cancel. An unfinished one disposes its steps and redraws the Board as it stands.
            Attempt(run.Cancel);
            Attempt(() =>
            {
                if (soundEffects != null)
                {
                    soundEffects.SetSuppressed(false);
                }
            });
            Attempt(() =>
            {
                if (celebrationView != null)
                {
                    celebrationView.Hide();
                }
            });

            if (!reveal)
            {
                return;
            }

            // Completed: the bonus from what the run actually cleared, once. Failed or cancelled: the winning score stays.
            if (run.State == CelebrationRun.RunState.Completed)
            {
                Attempt(() => levelProgress.ApplyCelebration(run.Cleared, plan.UnconvertedMoves));
            }
            else if (run.Failure != null)
            {
                Debug.LogException(run.Failure, this);
            }

            try
            {
                levelHud.HoldOutcome(false);
                levelHud.Show(levelProgress);
                levelHud.SetRestartAvailable(!IsBusy);
            }
            finally
            {
                // The flow reveals the outcome and plays the victory sound even if the HUD failed above.
                onCelebrationEnded?.Invoke();
            }
        }

        private void Attempt(Action step)
        {
            try
            {
                step();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        private void ApplyInputAvailability()
        {
            inputController.enabled = inputAvailable && levelProgress != null
                && levelProgress.Status == LevelStatus.Playing;
        }
    }
}
