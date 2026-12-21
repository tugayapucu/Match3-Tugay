using System;
using System.Collections;
using System.Collections.Generic;
using Match3.Core;

namespace Match3.Presentation
{
    // Sequences the resolution of a valid move: clear → fall → refill, repeated while matches remain (cascades).
    // It owns no rules: MatchFinder and BoardResolution decide what happens, BoardView shows it.
    // This class only decides the order, so each logical step is followed by its visual step.
    public sealed class BoardResolutionRunner
    {
        private readonly Board board;
        private readonly BoardView boardView;
        private readonly TileType[] palette;
        private readonly Random random;
        private readonly Random targetingRandom;
        private readonly float fallDuration;
        private readonly float refillDuration;
        private readonly GameSoundEffects soundEffects;
        private readonly LevelProgress levelProgress;

        // `random` is owned by the caller, so every refill in the game continues one reproducible sequence.
        // The palette itself is validated by Core (generation at startup and Refill on use).
        // `levelProgress` is the session's rules object; Core reads its outstanding goal for Propeller targeting.
        public BoardResolutionRunner(
            Board board, BoardView boardView, IReadOnlyList<TileType> palette, Random random,
            float fallDuration, float refillDuration, Random targetingRandom, GameSoundEffects soundEffects = null,
            LevelProgress levelProgress = null)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (boardView == null)
            {
                throw new ArgumentNullException(nameof(boardView));
            }

            if (palette == null)
            {
                throw new ArgumentNullException(nameof(palette));
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            if (targetingRandom == null)
            {
                throw new ArgumentNullException(nameof(targetingRandom));
            }

            if (ReferenceEquals(random, targetingRandom))
            {
                throw new ArgumentException("Targeting and refill must use separate Random instances.", nameof(targetingRandom));
            }

            ValidateDuration(fallDuration, nameof(fallDuration));
            ValidateDuration(refillDuration, nameof(refillDuration));

            this.board = board;
            this.boardView = boardView;
            // Copy, so later edits to the caller's array (e.g. in the Inspector) cannot change a game in progress.
            this.palette = new TileType[palette.Count];
            for (int i = 0; i < palette.Count; i++)
            {
                this.palette[i] = palette[i];
            }

            this.random = random;
            // Only Propeller requires this stream; the caller owns its session lifetime, just like refill.
            this.targetingRandom = targetingRandom;
            this.fallDuration = fallDuration;
            this.refillDuration = refillDuration;
            this.soundEffects = soundEffects;
            this.levelProgress = levelProgress;
        }

        // Runs until MatchFinder finds nothing. The caller keeps input locked for the whole time.
        // When the board is stable, `onResolved` receives every tile type cleared by this whole resolution
        // (all cascade rounds together), exactly once. The callback is checked now; the work runs when iterated.
        public IEnumerator ResolveUntilStable(Action<ResolutionResult> onResolved)
        {
            if (onResolved == null)
            {
                throw new ArgumentNullException(nameof(onResolved));
            }

            return ResolveUntilStableRoutine(NoActivations, null, null, onResolved, null);
        }

        // Player context applies to the first scan only; the callback-only overload resolves standalone cascades.
        public IEnumerator ResolveUntilStable(SwapAnalysis move, Action<ResolutionResult> onResolved)
        {
            if (move == null)
            {
                throw new ArgumentNullException(nameof(move));
            }

            if (move.Kind == SwapKind.Invalid)
            {
                throw new ArgumentException("An invalid swap cannot be resolved.", nameof(move));
            }

            if (move.Kind != SwapKind.NormalMatch && move.Kind != SwapKind.SpecialSwap)
            {
                throw new ArgumentException("Unknown swap kind.", nameof(move));
            }

            if (onResolved == null)
            {
                throw new ArgumentNullException(nameof(onResolved));
            }

            return ResolveUntilStableRoutine(move.InitialActivations, move.First, move.Second, onResolved, null);
        }

        // Victory Celebration: applies the conversions, then fires every special on the board (converted Beams and the
        // ones already there) through the same loop as a move, with no swap. A second pass fires specials the first
        // pass's cascades created. One budget of MaxResolutionRounds rounds covers both passes. The returned run is
        // stepped by its owner (Tick), which can skip it or cancel it; nothing happens until the first Tick.
        public CelebrationRun StartCelebration(CelebrationConversionPlan plan,
            int roundBudget = VictoryCelebration.MaxResolutionRounds)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            if (roundBudget < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(roundBudget), roundBudget, "The round budget cannot be negative.");
            }

            // Check every conversion before the Board changes: only a normal tile becomes a Beam, once.
            var cells = new HashSet<GridPosition>();
            foreach (TileSpawn conversion in plan.Conversions)
            {
                if (!board.IsInBounds(conversion.Position) || !TileRules.IsNormalMatchItem(board.GetTile(conversion.Position))
                    || (conversion.Type != TileType.HorizontalRocket && conversion.Type != TileType.VerticalRocket)
                    || !cells.Add(conversion.Position))
                {
                    throw new ArgumentException("Each conversion must turn a distinct normal tile into a Beam.", nameof(plan));
                }
            }

            var budget = new RoundBudget(roundBudget);
            return new CelebrationRun(board, boardView, budget, run => CelebrationRoutine(plan, budget, run));
        }

        private IEnumerator CelebrationRoutine(CelebrationConversionPlan plan, RoundBudget budget, CelebrationRun run)
        {
            // Core first: every conversion is on the Board before anything is shown. The replaced colours are not clears.
            var converted = new List<GridPosition>();
            foreach (TileSpawn conversion in plan.Conversions)
            {
                converted.Add(conversion.Position);
            }

            BoardResolution.ClearCells(board, converted);
            BoardResolution.PlaceSpecials(board, plan.Conversions);

            // The view catches up one conversion at a time. A skip leaves the rest to the final redraw.
            var single = new TileSpawn[1];
            foreach (TileSpawn conversion in plan.Conversions)
            {
                if (boardView.SkipAnimations)
                {
                    break;
                }

                single[0] = conversion;
                boardView.RemoveViews(new[] { conversion.Position });
                boardView.PlaceSpecialViews(single);
                soundEffects?.Request(GameSoundEffects.SharedCue.Create);
                for (float elapsed = 0f; elapsed < ConversionInterval && !boardView.SkipAnimations; elapsed += UnityEngine.Time.deltaTime)
                {
                    yield return null;
                }
            }

            var cleared = new List<TileType>();
            int passes = 0;
            while (passes < VictoryCelebration.MaxActivationPasses)
            {
                var activations = VictoryCelebration.SpecialActivations(board);
                if (activations.Count == 0)
                {
                    break;
                }

                // Specials remain but no round is left: stop here, on a full board, without drawing anything.
                if (budget.Remaining == 0)
                {
                    budget.Exhausted = true;
                    break;
                }

                passes++;
                run.ActivationPasses = passes;
                yield return ResolveUntilStableRoutine(activations, null, null, result => cleared.AddRange(result.ClearedTiles),
                    budget);
                if (budget.Exhausted)
                {
                    break;
                }
            }

            run.Finish(new ResolutionResult(cleared));
        }

        // `activations` and the swap cells apply to the first scan only. `budget` is null for a player move (unlimited, as
        // always); a celebration passes its shared budget, which is checked only before a round starts.
        // While BoardView.SkipAnimations is set (a skipped celebration), every Core step still runs in the same order with
        // the same draws, but no view work or sound is started; the owner redraws the final Board.
        private IEnumerator ResolveUntilStableRoutine(IReadOnlyList<SpecialActivation> activations, GridPosition? first,
            GridPosition? second, Action<ResolutionResult> onResolved, RoundBudget budget)
        {
            // Collected across every round, so one player move produces one result.
            var cleared = new List<TileType>();
            bool firstScan = true;
            int cascade = 0;
            while (true)
            {
                bool removedByEffects = false;
                if (firstScan && activations.Count > 0)
                {
                    if (budget != null && budget.Remaining == 0)
                    {
                        budget.Exhausted = true;
                        break;
                    }

                    // Plan the complete chain on the stable Board before removing anything. The goal is read before
                    // this move is scored, so it is the one outstanding when the move started.
                    var plan = SpecialEffects.Plan(board, activations, targetingRandom, levelProgress?.OutstandingGoal);
                    // Show the supplied chain, effect by effect, while its views still exist; input remains locked.
                    if (!boardView.SkipAnimations)
                    {
                        yield return boardView.AnimateSpecialEffects(plan,
                            soundEffects == null ? null : soundEffects.RequestSpecial);
                    }

                    AddNormalClears(cleared, BoardResolution.ClearCells(board, plan.RemovedPositions));
                    if (plan.RemovedPositions.Count > 0 && !boardView.SkipAnimations)
                    {
                        // Same as matched tiles: the Board is already cleared, the old views shrink and fade first.
                        yield return boardView.AnimateClearViews(plan.RemovedPositions);
                    }

                    if (!boardView.SkipAnimations)
                    {
                        boardView.RemoveViews(plan.RemovedPositions);
                    }

                    removedByEffects = plan.RemovedPositions.Count > 0;
                }

                // Only surviving normal patterns qualify; effects may have broken an earlier match.
                var analysis = MatchFinder.Analyze(board);
                var creations = SpecialCreationRules.FindCreations(analysis,
                    firstScan ? first : null, firstScan ? second : null);
                // Expire preference after the first scan, including an empty scan.
                firstScan = false;
                if (analysis.MatchedPositions.Count == 0 && !removedByEffects)
                {
                    break;
                }

                // A cascade round would start: with no round left, stop between rounds on the full, stable-or-not Board.
                // Reading the matches above drew nothing, so no random stream has advanced.
                if (budget != null && !removedByEffects && budget.Remaining == 0)
                {
                    budget.Exhausted = true;
                    break;
                }

                // Each pair: Core changes the Board first, then BoardView catches up.
                AddNormalClears(cleared, BoardResolution.ClearCells(board, analysis.MatchedPositions));
                BoardResolution.PlaceSpecials(board, creations);
                if (analysis.MatchedPositions.Count > 0 && !boardView.SkipAnimations)
                {
                    if (creations.Count == 0)
                    {
                        soundEffects?.Request(cascade switch
                        {
                            0 => GameSoundEffects.SharedCue.Clear,
                            1 => GameSoundEffects.SharedCue.Cascade1,
                            2 => GameSoundEffects.SharedCue.Cascade2,
                            3 => GameSoundEffects.SharedCue.Cascade3,
                            _ => GameSoundEffects.SharedCue.Cascade4
                        });
                    }

                    // The Board is already ahead (cleared, specials placed); the old views shrink and fade first.
                    // Visual delay only: input stays locked by the caller, and nothing is scored until the move ends.
                    yield return boardView.AnimateClearViews(analysis.MatchedPositions);
                }

                if (!boardView.SkipAnimations)
                {
                    boardView.RemoveViews(analysis.MatchedPositions);
                    boardView.PlaceSpecialViews(creations);
                    if (creations.Count > 0)
                        soundEffects?.Request(GameSoundEffects.SharedCue.Create);
                }

                var moves = BoardResolution.ApplyGravity(board);
                if (!boardView.SkipAnimations)
                {
                    yield return boardView.AnimateFalls(moves, fallDuration);
                }

                var spawns = BoardResolution.Refill(board, palette, random);
                if (!boardView.SkipAnimations)
                {
                    yield return boardView.AnimateRefill(spawns, refillDuration);
                }

                // Every completed refill advances the pitch, including a special-only round.
                cascade = Math.Min(cascade + 1, 4);
                budget?.CompleteRound();

                // Refill may have created new patterns; the same loop handles every cascade.
            }

            // Stable: hand over the facts. Scoring and goals are decided by whoever receives them.
            onResolved(new ResolutionResult(cleared));
        }

        private static readonly IReadOnlyList<SpecialActivation> NoActivations = Array.Empty<SpecialActivation>();
        // Seconds between two conversions appearing on the board.
        private const float ConversionInterval = 0.06f;

        // The celebration's shared round budget. A round is one completed refill; checked only before a round starts.
        internal sealed class RoundBudget
        {
            public RoundBudget(int limit)
            {
                Remaining = limit;
            }

            public int Remaining { get; private set; }
            public int Completed { get; private set; }
            // Set when a round would have started but none was left.
            public bool Exhausted { get; set; }

            public void CompleteRound()
            {
                Remaining--;
                Completed++;
            }
        }

        // Both effects and matches report physical removals; the move result accepts only normal colors.
        private static void AddNormalClears(List<TileType> cleared, IReadOnlyList<TileType> removed)
        {
            foreach (TileType type in removed)
            {
                if (TileRules.IsNormalMatchItem(type))
                {
                    cleared.Add(type);
                }
            }
        }

        private static void ValidateDuration(float duration, string parameterName)
        {
            if (duration < 0f || float.IsNaN(duration) || float.IsInfinity(duration))
            {
                throw new ArgumentOutOfRangeException(parameterName, duration, "Duration must be finite and nonnegative.");
            }
        }
    }
}
