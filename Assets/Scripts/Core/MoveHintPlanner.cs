using System;
using System.Collections.Generic;

namespace Match3.Core
{
    // Why a move is recommended, best first: a lower value always wins.
    public enum MoveHintCategory
    {
        CompletesGoal,
        TwoSpecials,
        CreatesSpectrum,
        CreatesNova,
        CreatesWisp,
        CreatesBeam,
        ActivatesSpecial,
        MatchesGoal,
        Match
    }

    // One legal swap and what it is certain to clear at once.
    public readonly struct MoveHint
    {
        public GridPosition First { get; }
        public GridPosition Second { get; }
        public MoveHintCategory Category { get; }
        // Goal tiles cleared at once, capped at the number still needed.
        public int GoalTiles { get; }
        public int NormalTiles { get; }

        internal MoveHint(GridPosition first, GridPosition second, MoveHintCategory category, int goalTiles, int normalTiles)
        {
            First = first;
            Second = second;
            Category = category;
            GoalTiles = goalTiles;
            NormalTiles = normalTiles;
        }
    }

    // Chooses one legal move to suggest. Read-only and deterministic: trial swaps use private copies and nothing here
    // takes a Random. It looks at the swap's immediate result only: no refill, gravity or cascade. Where a special
    // sets off other specials, or a Wisp's target could change the outcome, it counts only what is certain either way.
    public static class MoveHintPlanner
    {
        // `board` must be stable, as it is whenever input is unlocked. Returns null when no move is legal.
        public static MoveHint? FindBest(Board board, TargetPreference? goal = null)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            // default(TargetPreference) skips its constructor; with nothing outstanding every move would "complete" it.
            if (goal.HasValue && goal.Value.Remaining <= 0)
            {
                throw new ArgumentException("A goal preference needs at least one remaining tile.", nameof(goal));
            }

            var scratch = new Board(board.Width, board.Height);
            scratch.CopyTilesFrom(board);
            var afterEffects = new Board(board.Width, board.Height);
            MoveHint? best = null;
            // Right then upper neighbour, in Y-then-X order, visits each pair once. Only a strictly better move
            // replaces the best, so this order is also the final tie-break.
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    var cell = new GridPosition(x, y);
                    Consider(scratch, afterEffects, cell, new GridPosition(x + 1, y), goal, ref best);
                    Consider(scratch, afterEffects, cell, new GridPosition(x, y + 1), goal, ref best);
                }
            }

            return best;
        }

        private static void Consider(Board scratch, Board afterEffects, GridPosition first, GridPosition second,
            TargetPreference? goal, ref MoveHint? best)
        {
            if (!scratch.IsInBounds(second))
            {
                return;
            }

            // The validator judges the board after the swap, so swap, ask, then swap back.
            scratch.TrySwapAdjacent(first, second);
            SwapAnalysis swap = SwapValidator.Analyze(scratch, first, second);
            if (swap.Kind != SwapKind.Invalid)
            {
                MoveHint candidate = Evaluate(scratch, afterEffects, swap, goal);
                if (!best.HasValue || IsBetter(candidate, best.Value))
                {
                    best = candidate;
                }
            }

            scratch.TrySwapAdjacent(first, second);
        }

        private static bool IsBetter(MoveHint candidate, MoveHint best)
        {
            if (candidate.Category != best.Category)
            {
                return candidate.Category < best.Category;
            }

            return candidate.GoalTiles != best.GoalTiles
                ? candidate.GoalTiles > best.GoalTiles
                : candidate.NormalTiles > best.NormalTiles;
        }

        private static MoveHint Evaluate(Board swapped, Board afterEffects, SwapAnalysis swap, TargetPreference? goal)
        {
            TileType? goalColor = goal?.Color;
            int needed = goal?.Remaining ?? 0;
            int goalTiles = 0;
            int normalTiles = 0;
            bool matchesAreCertain = true;
            TileType? uncertainColor = null;
            Board matchBoard = swapped;

            if (swap.Kind == SwapKind.SpecialSwap)
            {
                // Same order as the game: effects remove tiles first, then surviving matches are read on that board,
                // before gravity. Clearing a copy also counts a cell shared by two footprints only once.
                afterEffects.CopyTilesFrom(swapped);
                bool hasWisp = false;
                foreach (SpecialActivation activation in swap.InitialActivations)
                {
                    hasWisp |= swapped.GetTile(activation.Position) == TileType.Propeller;
                    foreach (GridPosition cell in SpecialEffects.GetFootprint(
                        swapped, activation.Position, activation.TargetColor))
                    {
                        TileType type = afterEffects.GetTile(cell);
                        CountTile(type, goalColor, ref goalTiles, ref normalTiles);
                        // Another special sets off a chain. It can only remove more tiles, but it may break a match.
                        if (TileRules.IsSpecial(type) && cell != swap.First && cell != swap.Second)
                        {
                            matchesAreCertain = false;
                        }

                        afterEffects.SetTile(cell, TileType.Empty);
                    }
                }

                if (hasWisp)
                {
                    // A lone Wisp's remote flight must take a goal tile while the goal is still short and one is left.
                    // That tile counts, but which one it is stays unknown, so goal-coloured matches do not. In any
                    // other case the target could be anything.
                    if (swap.InitialActivations.Count == 1 && goalColor.HasValue && goalTiles < needed
                        && Contains(afterEffects, goalColor.Value))
                    {
                        goalTiles++;
                        normalTiles++;
                        uncertainColor = goalColor;
                    }
                    else
                    {
                        matchesAreCertain = false;
                    }
                }

                matchBoard = afterEffects;
            }

            MoveHintCategory category = swap.Kind == SwapKind.NormalMatch ? MoveHintCategory.Match
                : swap.InitialActivations.Count == 2 ? MoveHintCategory.TwoSpecials : MoveHintCategory.ActivatesSpecial;
            if (matchesAreCertain)
            {
                MatchAnalysis matches = MatchFinder.Analyze(matchBoard);
                foreach (MatchGroup group in matches.Groups)
                {
                    if (group.Color == uncertainColor)
                    {
                        continue;
                    }

                    // Every matched tile is cleared and counted, including the one a new special replaces.
                    foreach (GridPosition cell in group.Positions)
                    {
                        CountTile(matchBoard.GetTile(cell), goalColor, ref goalTiles, ref normalTiles);
                    }
                }

                foreach (TileSpawn creation in SpecialCreationRules.FindCreations(matches, swap.First, swap.Second))
                {
                    MoveHintCategory created = CreationCategory(creation.Type);
                    if (matchBoard.GetTile(creation.Position) != uncertainColor && created < category)
                    {
                        category = created;
                    }
                }
            }

            if (goalColor.HasValue && goalTiles >= needed)
            {
                category = MoveHintCategory.CompletesGoal;
            }
            else if (category == MoveHintCategory.Match && goalTiles > 0)
            {
                category = MoveHintCategory.MatchesGoal;
            }

            return new MoveHint(swap.First, swap.Second, category, Math.Min(goalTiles, needed), normalTiles);
        }

        private static MoveHintCategory CreationCategory(TileType special)
        {
            switch (special)
            {
                case TileType.LightBall: return MoveHintCategory.CreatesSpectrum;
                case TileType.TNT: return MoveHintCategory.CreatesNova;
                case TileType.Propeller: return MoveHintCategory.CreatesWisp;
                case TileType.HorizontalRocket:
                case TileType.VerticalRocket: return MoveHintCategory.CreatesBeam;
                default: throw new ArgumentOutOfRangeException(nameof(special), special, "Not a created special.");
            }
        }

        private static void CountTile(TileType type, TileType? goalColor, ref int goalTiles, ref int normalTiles)
        {
            if (!TileRules.IsNormalMatchItem(type))
            {
                return;
            }

            normalTiles++;
            if (type == goalColor)
            {
                goalTiles++;
            }
        }

        private static bool Contains(Board board, TileType type)
        {
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    if (board.GetTile(new GridPosition(x, y)) == type)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
