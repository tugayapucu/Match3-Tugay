using System;
using System.Collections.Generic;

namespace Match3.Core
{
    // Victory Celebration rules that need no Unity: which remaining moves become Beams, and on which cells.
    // Planning only reads the Board; the caller applies the plan and resolves it.
    public static class VictoryCelebration
    {
        // At most this many remaining moves become Beams; the rest earn LevelProgress.PointsPerUnconvertedMove.
        public const int MaxConversions = 12;

        // Activation passes: every special on the board after the conversions, then one sweep for specials that the
        // celebration's own cascades created. Anything left after that stays on the board.
        public const int MaxActivationPasses = 2;

        // One budget for the whole celebration: at most this many resolution rounds (each ends with a completed refill).
        // The budget is checked only before a round starts, so it never interrupts a clear, fall or refill.
        public const int MaxResolutionRounds = 24;

        // Every special on the board, in Y-then-X order, as activation requests. None carries a target colour, so a
        // Spectrum aims at the board's most common colour, as when it is hit by another effect.
        public static IReadOnlyList<SpecialActivation> SpecialActivations(Board board)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            var activations = new List<SpecialActivation>();
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    var position = new GridPosition(x, y);
                    if (TileRules.IsSpecial(board.GetTile(position)))
                    {
                        activations.Add(new SpecialActivation(position));
                    }
                }
            }

            return activations.AsReadOnly();
        }

        // Candidates are the normal tiles in Y-then-X order. For each conversion the stream draws, in this order:
        // the cell (a partial Fisher-Yates shuffle, so without replacement), then the Beam's orientation.
        // Exactly two draws per conversion; nothing is drawn when there is nothing to convert.
        public static CelebrationConversionPlan PlanConversions(Board board, int remainingMoves, Random random)
        {
            // Check everything first, so invalid input draws nothing.
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (remainingMoves < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(remainingMoves), remainingMoves, "Remaining moves cannot be negative.");
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random), "The celebration needs its own random stream.");
            }

            // Specials already on the board and empty cells are not eligible: only a normal tile becomes a Beam.
            var candidates = new List<GridPosition>();
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    var position = new GridPosition(x, y);
                    if (TileRules.IsNormalMatchItem(board.GetTile(position)))
                    {
                        candidates.Add(position);
                    }
                }
            }

            int count = Math.Min(remainingMoves, Math.Min(MaxConversions, candidates.Count));
            var conversions = new List<TileSpawn>(count);
            for (int i = 0; i < count; i++)
            {
                // Pick from the cells not chosen yet (indexes i and above), then move the pick into slot i.
                int pick = random.Next(i, candidates.Count);
                GridPosition cell = candidates[pick];
                candidates[pick] = candidates[i];
                candidates[i] = cell;

                TileType beam = random.Next(2) == 0 ? TileType.HorizontalRocket : TileType.VerticalRocket;
                conversions.Add(new TileSpawn(cell, beam));
            }

            return new CelebrationConversionPlan(conversions, remainingMoves - count);
        }
    }

    // The planned conversions, in draw order, and the remaining moves that could not be converted.
    public sealed class CelebrationConversionPlan
    {
        public IReadOnlyList<TileSpawn> Conversions { get; }
        // Moves beyond MaxConversions or beyond the eligible cells; each earns the flat bonus.
        public int UnconvertedMoves { get; }

        internal CelebrationConversionPlan(IEnumerable<TileSpawn> conversions, int unconvertedMoves)
        {
            Conversions = new List<TileSpawn>(conversions).AsReadOnly();
            UnconvertedMoves = unconvertedMoves;
        }
    }
}
