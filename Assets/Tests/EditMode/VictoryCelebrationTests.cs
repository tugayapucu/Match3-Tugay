using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Match3.Core.Tests
{
    public class VictoryCelebrationTests
    {
        private static readonly TileType[] Palette =
        {
            TileType.Red, TileType.Green, TileType.Blue, TileType.Yellow, TileType.Purple, TileType.Orange
        };

        [Test]
        public void ZeroMoves_PlansNothing_AndDrawsNothing()
        {
            var random = new Random(7);

            var plan = VictoryCelebration.PlanConversions(FullBoard(1), 0, random);

            Assert.That(plan.Conversions, Is.Empty);
            Assert.That(plan.UnconvertedMoves, Is.Zero);
            Assert.That(random.Next(), Is.EqualTo(new Random(7).Next()), "No draw may be consumed.");
        }

        [TestCase(1)]
        [TestCase(5)]
        [TestCase(12)]
        public void MovesUpToTheCap_EachBecomeOneBeam(int moves)
        {
            var plan = VictoryCelebration.PlanConversions(FullBoard(2), moves, new Random(3));

            Assert.That(plan.Conversions.Count, Is.EqualTo(moves));
            Assert.That(plan.UnconvertedMoves, Is.Zero);
        }

        [TestCase(13, 1)]
        [TestCase(20, 8)]
        public void MovesBeyondTheCap_AreUnconverted(int moves, int expectedUnconverted)
        {
            var plan = VictoryCelebration.PlanConversions(FullBoard(4), moves, new Random(5));

            Assert.That(plan.Conversions.Count, Is.EqualTo(VictoryCelebration.MaxConversions));
            Assert.That(plan.UnconvertedMoves, Is.EqualTo(expectedUnconverted));
        }

        [Test]
        public void FewerEligibleCellsThanMoves_ConvertsEveryEligibleCell_AndCountsTheRest()
        {
            // Only (0,0) Red and (2,2) Blue are normal tiles; specials and holes are never converted.
            var board = TestBoards.Create(
                "HTB",
                "F.L",
                "RV.");

            var plan = VictoryCelebration.PlanConversions(board, 5, new Random(11));

            Assert.That(Positions(plan), Is.EquivalentTo(new[] { new GridPosition(0, 0), new GridPosition(2, 2) }));
            Assert.That(plan.UnconvertedMoves, Is.EqualTo(3));
        }

        [Test]
        public void NoEligibleCells_ConvertsNothing_AndDrawsNothing()
        {
            var board = TestBoards.Create("HV", "T.");
            var random = new Random(13);

            var plan = VictoryCelebration.PlanConversions(board, 4, random);

            Assert.That(plan.Conversions, Is.Empty);
            Assert.That(plan.UnconvertedMoves, Is.EqualTo(4));
            Assert.That(random.Next(), Is.EqualTo(new Random(13).Next()), "No draw may be consumed.");
        }

        [Test]
        public void Conversions_AreDistinctNormalCells_BecomingBeams()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var board = FullBoard(seed);
                board.SetTile(new GridPosition(3, 3), TileType.TNT);
                board.SetTile(new GridPosition(4, 4), TileType.LightBall);
                board.SetTile(new GridPosition(5, 5), TileType.Empty);

                var plan = VictoryCelebration.PlanConversions(board, 20, new Random(seed));

                Assert.That(new HashSet<GridPosition>(Positions(plan)).Count, Is.EqualTo(plan.Conversions.Count),
                    $"Seed {seed}: a cell was chosen twice.");
                foreach (TileSpawn conversion in plan.Conversions)
                {
                    Assert.That(TileRules.IsNormalMatchItem(board.GetTile(conversion.Position)), Is.True,
                        $"Seed {seed}: {conversion} is not on a normal tile.");
                    Assert.That(conversion.Type,
                        Is.EqualTo(TileType.HorizontalRocket).Or.EqualTo(TileType.VerticalRocket));
                }
            }
        }

        [Test]
        public void BothOrientations_OccurAcrossSeeds()
        {
            var seen = new HashSet<TileType>();
            for (int seed = 0; seed < 20; seed++)
            {
                foreach (TileSpawn conversion in VictoryCelebration.PlanConversions(FullBoard(1), 12, new Random(seed)).Conversions)
                {
                    seen.Add(conversion.Type);
                }
            }

            Assert.That(seen, Is.EquivalentTo(new[] { TileType.HorizontalRocket, TileType.VerticalRocket }));
        }

        [Test]
        public void Plan_FollowsTheDocumentedDrawOrder_AndLeavesTheStreamAfterExactlyThoseDraws()
        {
            var board = TestBoards.Create(
                "RGBY",
                "PHOR",
                "G.BY",
                "TPRO");
            const int seed = 29;
            var random = new Random(seed);

            var plan = VictoryCelebration.PlanConversions(board, 6, random);

            // Reference: Y-then-X normal cells; per conversion, Next(i, count) picks the cell, then Next(2) orients it.
            var oracle = new Random(seed);
            var candidates = new List<GridPosition>();
            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                    if (TileRules.IsNormalMatchItem(board.GetTile(new GridPosition(x, y))))
                        candidates.Add(new GridPosition(x, y));
            var expected = new List<TileSpawn>();
            for (int i = 0; i < 6; i++)
            {
                int pick = oracle.Next(i, candidates.Count);
                (candidates[i], candidates[pick]) = (candidates[pick], candidates[i]);
                expected.Add(new TileSpawn(candidates[i],
                    oracle.Next(2) == 0 ? TileType.HorizontalRocket : TileType.VerticalRocket));
            }

            Assert.That(plan.Conversions, Is.EqualTo(expected));
            Assert.That(random.Next(), Is.EqualTo(oracle.Next()), "The stream must stop after exactly two draws per conversion.");
        }

        [Test]
        public void SameSeed_ReplaysTheSamePlan()
        {
            var first = VictoryCelebration.PlanConversions(FullBoard(8), 9, new Random(41));
            var replay = VictoryCelebration.PlanConversions(FullBoard(8), 9, new Random(41));

            Assert.That(replay.Conversions, Is.EqualTo(first.Conversions));
            Assert.That(replay.UnconvertedMoves, Is.EqualTo(first.UnconvertedMoves));
        }

        [Test]
        public void Planning_LeavesTheBoardUnchanged()
        {
            var board = FullBoard(17);
            board.SetTile(new GridPosition(0, 0), TileType.Propeller);
            var copy = new Board(board.Width, board.Height);
            copy.CopyTilesFrom(board);

            VictoryCelebration.PlanConversions(board, 15, new Random(17));

            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                {
                    var cell = new GridPosition(x, y);
                    Assert.That(board.GetTile(cell), Is.EqualTo(copy.GetTile(cell)), $"Cell {cell} changed.");
                }
        }

        [Test]
        public void NullBoard_Throws()
        {
            var exception = Assert.Throws<ArgumentNullException>(
                () => VictoryCelebration.PlanConversions(null, 3, new Random(1)));
            Assert.That(exception.ParamName, Is.EqualTo("board"));
        }

        [Test]
        public void NegativeMoves_ThrowsWithoutDrawing()
        {
            var random = new Random(23);

            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => VictoryCelebration.PlanConversions(FullBoard(1), -1, random));

            Assert.That(exception.ParamName, Is.EqualTo("remainingMoves"));
            Assert.That(random.Next(), Is.EqualTo(new Random(23).Next()));
        }

        [Test]
        public void NullRandom_Throws_EvenWithNothingToConvert()
        {
            var exception = Assert.Throws<ArgumentNullException>(
                () => VictoryCelebration.PlanConversions(FullBoard(1), 0, null));
            Assert.That(exception.ParamName, Is.EqualTo("random"));
        }

        [Test]
        public void SpecialActivations_ListEverySpecialInYThenXOrder_WithoutTargetColours()
        {
            var board = TestBoards.Create(
                "RLGF",
                "B.TY",
                "HRGV");

            var activations = VictoryCelebration.SpecialActivations(board);

            var positions = new List<GridPosition>();
            foreach (SpecialActivation activation in activations)
            {
                positions.Add(activation.Position);
                Assert.That(activation.TargetColor, Is.Null, "A Spectrum aims at the most common colour, as when hit.");
            }

            Assert.That(positions, Is.EqualTo(new[]
            {
                new GridPosition(0, 0), new GridPosition(3, 0), new GridPosition(2, 1),
                new GridPosition(1, 2), new GridPosition(3, 2)
            }));
        }

        [Test]
        public void SpecialActivations_NullBoard_Throws()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => VictoryCelebration.SpecialActivations(null));
            Assert.That(exception.ParamName, Is.EqualTo("board"));
        }

        // An 8x8 board of normal colours (matches do not matter here: planning ignores them).
        private static Board FullBoard(int seed)
        {
            var board = new Board(8, 8);
            var random = new Random(seed + 1000);
            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                    board.SetTile(new GridPosition(x, y), Palette[random.Next(Palette.Length)]);
            return board;
        }

        private static List<GridPosition> Positions(CelebrationConversionPlan plan)
        {
            var positions = new List<GridPosition>();
            foreach (TileSpawn conversion in plan.Conversions)
            {
                positions.Add(conversion.Position);
            }

            return positions;
        }
    }
}
