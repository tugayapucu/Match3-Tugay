using System;

namespace Match3.Core
{
    // The rules of one level: moves, score, a single collection goal, and the Won / Lost outcome.
    // Pure C#: it only receives facts about finished moves, so it is fully testable without Unity.
    public sealed class LevelProgress
    {
        // Victory Celebration: flat points for each remaining move that could not become a special
        // (beyond the conversion cap, or no eligible cell). Celebration clears use pointsPerClearedTile.
        public const int PointsPerUnconvertedMove = 100;

        private readonly int pointsPerClearedTile;

        public LevelProgress(int startingMoveCount, TileType goalTileType, int goalTarget, int pointsPerClearedTile)
        {
            if (startingMoveCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startingMoveCount), startingMoveCount, "Starting move count must be positive.");
            }

            // Only normal colors are collectible; palette membership is the composition root's check.
            if (!TileRules.IsNormalMatchItem(goalTileType))
            {
                throw new ArgumentException("The goal must be a normal collectible color.", nameof(goalTileType));
            }

            if (goalTarget <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(goalTarget), goalTarget, "The goal target must be positive.");
            }

            if (pointsPerClearedTile < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(pointsPerClearedTile), pointsPerClearedTile, "Points per cleared tile cannot be negative.");
            }

            MovesRemaining = startingMoveCount;
            GoalTileType = goalTileType;
            GoalTarget = goalTarget;
            this.pointsPerClearedTile = pointsPerClearedTile;
            Status = LevelStatus.Playing;
        }

        public int MovesRemaining { get; private set; }
        public int Score { get; private set; }
        public TileType GoalTileType { get; }
        public int GoalTarget { get; }
        // Capped at GoalTarget; Score still counts every cleared tile.
        public int GoalProgress { get; private set; }
        public LevelStatus Status { get; private set; }

        // The part of Score added by the Victory Celebration; Score - CelebrationBonus is the winning score.
        public int CelebrationBonus { get; private set; }
        // True once the celebration bonus has been applied, even a zero bonus; it can be applied only once.
        public bool IsCelebrationApplied { get; private set; }

        // What a Propeller should favour during the next move: the goal colour and how many are still needed.
        // Null once the level has ended; while Playing the goal is always incomplete (reaching it wins).
        public TargetPreference? OutstandingGoal => Status == LevelStatus.Playing
            ? new TargetPreference(GoalTileType, GoalTarget - GoalProgress)
            : (TargetPreference?)null;

        // Called once per valid player move, after its whole resolution (all cascades) has finished.
        public void ApplyValidMove(ResolutionResult result)
        {
            // Check everything first, so a rejected call changes nothing.
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            // A finished level accepting another move is a caller bug: fail loudly instead of ignoring it.
            if (Status != LevelStatus.Playing)
            {
                throw new InvalidOperationException($"The level is already {Status}; no more moves can be applied.");
            }

            // Compute first, assign after: if the checked score overflows, nothing has changed yet.
            // checked: an overflowing score fails loudly instead of silently wrapping to a negative number.
            int newScore = checked(Score + result.ClearedCount * pointsPerClearedTile);
            int newGoalProgress = Math.Min(GoalTarget, GoalProgress + result.CountOf(GoalTileType));

            // One player action costs exactly one move, however many cascades it caused.
            MovesRemaining--;
            Score = newScore;
            GoalProgress = newGoalProgress;

            // Win is checked first, so a last move that completes the goal is a win, not a loss.
            if (GoalProgress >= GoalTarget)
            {
                Status = LevelStatus.Won;
            }
            else if (MovesRemaining == 0)
            {
                Status = LevelStatus.Lost;
            }
        }

        // Called at most once, after a win: adds the Victory Celebration bonus to Score. `celebrationResult` holds the
        // normal tiles the celebration cleared; `unconvertedMoves` are remaining moves that did not become specials.
        // Moves, goal progress and status describe the finished level and never change here.
        public void ApplyCelebration(ResolutionResult celebrationResult, int unconvertedMoves)
        {
            // Check everything first, so a rejected call changes nothing.
            if (celebrationResult == null)
            {
                throw new ArgumentNullException(nameof(celebrationResult));
            }

            if (unconvertedMoves < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(unconvertedMoves), unconvertedMoves, "Unconverted moves cannot be negative.");
            }

            if (Status != LevelStatus.Won)
            {
                throw new InvalidOperationException($"Only a won level can be celebrated; the level is {Status}.");
            }

            if (IsCelebrationApplied)
            {
                throw new InvalidOperationException("The celebration bonus has already been applied.");
            }

            // Only moves the player actually had left can earn the flat bonus.
            if (unconvertedMoves > MovesRemaining)
            {
                throw new ArgumentOutOfRangeException(nameof(unconvertedMoves), unconvertedMoves,
                    "Unconverted moves cannot exceed the moves remaining.");
            }

            // Compute first, assign after: an overflow leaves every value, including the applied flag, unchanged.
            int bonus = checked(celebrationResult.ClearedCount * pointsPerClearedTile
                + unconvertedMoves * PointsPerUnconvertedMove);
            int newScore = checked(Score + bonus);

            Score = newScore;
            CelebrationBonus = bonus;
            IsCelebrationApplied = true;
        }
    }
}
