using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Match3.Core.Tests
{
    // Step 18.6.5. Sparse boards ('.' is Empty) keep each case to the few swaps it is about.
    public class MoveHintPlannerTests
    {
        private static readonly TileType[] Palette =
        {
            TileType.Red, TileType.Green, TileType.Blue, TileType.Yellow, TileType.Purple, TileType.Orange
        };

        // Every board here also offers a plain three-match, which must lose to the creation.
        [TestCase("..R..|RRGRR", MoveHintCategory.CreatesSpectrum, 2, 0, 2, 1, TestName = "FindBest_PrefersCreatingSpectrum")]
        [TestCase("R...|R...|GRR.|R...|....|BBGB", MoveHintCategory.CreatesNova, 0, 2, 0, 3, TestName = "FindBest_PrefersCreatingNova")]
        [TestCase("RR..|RGR.|....|BBGB", MoveHintCategory.CreatesWisp, 1, 2, 2, 2, TestName = "FindBest_PrefersCreatingWisp")]
        [TestCase("..R.|RRGR", MoveHintCategory.CreatesBeam, 2, 0, 2, 1, TestName = "FindBest_PrefersCreatingHorizontalBeam")]
        [TestCase("R...|R...|GR..|R...|....|BBGB", MoveHintCategory.CreatesBeam, 0, 3, 1, 3, TestName = "FindBest_PrefersCreatingVerticalBeam")]
        public void FindBest_CreationBeatsAnOrdinaryMatch(
            string rows, MoveHintCategory category, int firstX, int firstY, int secondX, int secondY)
        {
            AssertHint(Find(rows), category, firstX, firstY, secondX, secondY);
        }

        [Test]
        public void FindBest_TwoSpecialsBeatACreation_AndCountASharedRowOnce()
        {
            MoveHint? hint = Find("..R..|RRGRR|.....|HHRG.");
            AssertHint(hint, MoveHintCategory.TwoSpecials, 0, 0, 1, 0);
            Assert.That(hint.Value.NormalTiles, Is.EqualTo(2));
        }

        [Test]
        public void FindBest_SingleSpecial_BeatsAnOrdinaryMatch()
        {
            AssertHint(Find("HRG.|....|BBGB"), MoveHintCategory.ActivatesSpecial, 0, 2, 1, 2);
        }

        // The Beam clears the lower row and the four Reds survive above it, so the move also creates a new Beam.
        [Test]
        public void FindBest_SpecialSwapThatAlsoCreates_RanksAsTheCreation_AndCountsTheAnchorTile()
        {
            MoveHint? hint = Find("RRHR|..R.", TileType.Red, 9);
            AssertHint(hint, MoveHintCategory.CreatesBeam, 2, 0, 2, 1);
            Assert.That((hint.Value.GoalTiles, hint.Value.NormalTiles), Is.EqualTo((4, 4)));
        }

        // The same swap with a vertical Beam destroys that line, so the plain activation that keeps three Reds wins.
        [Test]
        public void FindBest_MatchBrokenByTheSpecial_GetsNoCredit()
        {
            MoveHint? hint = Find("RRVR|..R.");
            AssertHint(hint, MoveHintCategory.ActivatesSpecial, 2, 1, 3, 1);
            Assert.That(hint.Value.NormalTiles, Is.EqualTo(3));
        }

        // Blue is the most common colour, but a Spectrum swapped with a Green clears Green.
        [Test]
        public void FindBest_Spectrum_UsesItsPartnersColour()
        {
            MoveHint? hint = Find("LG.B|BB.G", TileType.Green, 5);
            AssertHint(hint, MoveHintCategory.ActivatesSpecial, 0, 1, 1, 1);
            Assert.That(hint.Value.GoalTiles, Is.EqualTo(2));
        }

        [TestCase("FB.R", 1, MoveHintCategory.CompletesGoal, 1, TestName = "FindBest_LoneWisp_IsCertainToReachTheGoalTile")]
        [TestCase("FB.R", 2, MoveHintCategory.ActivatesSpecial, 1, TestName = "FindBest_LoneWisp_CountsOneGoalTile")]
        [TestCase("FB.G", 1, MoveHintCategory.ActivatesSpecial, 0, TestName = "FindBest_LoneWisp_WithoutAGoalTile_CountsNone")]
        [TestCase("FF.R", 1, MoveHintCategory.TwoSpecials, 0, TestName = "FindBest_TwoWisps_PromiseNoRemoteTile")]
        public void FindBest_WispRemoteTarget(string rows, int needed, MoveHintCategory category, int goalTiles)
        {
            MoveHint? hint = Find(rows, TileType.Red, needed);
            Assert.That((hint.Value.Category, hint.Value.GoalTiles), Is.EqualTo((category, goalTiles)));
        }

        [Test]
        public void FindBest_CertainGoalCompletion_ComesFirst()
        {
            const string rows = "RRGR|....|HV..";
            AssertHint(Find(rows, TileType.Red, 4), MoveHintCategory.TwoSpecials, 0, 0, 1, 0);
            AssertHint(Find(rows, TileType.Red, 3), MoveHintCategory.CompletesGoal, 2, 2, 3, 2);
        }

        [Test]
        public void FindBest_OrdinaryMatches_PreferTheGoal_ThenTheLowestCell()
        {
            const string rows = "RRGR|....|BBGB";
            AssertHint(Find(rows, TileType.Red, 9), MoveHintCategory.MatchesGoal, 2, 2, 3, 2);
            AssertHint(Find(rows, TileType.Yellow, 9), MoveHintCategory.Match, 2, 0, 3, 0);
            AssertHint(Find(rows), MoveHintCategory.Match, 2, 0, 3, 0);
        }

        [Test]
        public void FindBest_NoLegalMove_ReturnsNull_AndBadInputThrows()
        {
            Assert.That(Find("RGB|YPO|GBR"), Is.Null);
            Assert.Throws<ArgumentNullException>(() => MoveHintPlanner.FindBest(null));
            Assert.Throws<ArgumentException>(() => MoveHintPlanner.FindBest(new Board(2, 2), default(TargetPreference)));
        }

        // Runs each suggestion through the real rules: it must be legal and deliver at least what it promised,
        // whatever the Wisps draw. Also covers repeatability and an untouched input board.
        [Test]
        public void FindBest_SeededBoards_AreLegalRepeatableReadOnly_AndNeverOverpromise()
        {
            var seen = new HashSet<MoveHintCategory>();
            for (int seed = 0; seed < 60; seed++)
            {
                Board board = BoardGenerator.GeneratePlayable(8, 8, Palette, seed);
                var random = new Random(seed);
                for (int i = 0; i < seed % 5; i++)
                {
                    board.SetTile(new GridPosition(random.Next(8), random.Next(8)),
                        (TileType)random.Next((int)TileType.HorizontalRocket, (int)TileType.LightBall + 1));
                }

                if (MatchFinder.FindMatches(board).Count > 0)
                {
                    continue;
                }

                var goal = new TargetPreference(Palette[seed % Palette.Length], 1 + seed % 12);
                TileType[] before = Tiles(board);
                MoveHint hint = MoveHintPlanner.FindBest(board, goal).Value;
                Assert.That(MoveHintPlanner.FindBest(board, goal).Value, Is.EqualTo(hint), $"seed {seed}");
                Assert.That(Tiles(board), Is.EqualTo(before), $"seed {seed}");
                seen.Add(hint.Category);

                for (int draw = 0; draw < 4; draw++)
                {
                    var played = new Board(8, 8);
                    played.CopyTilesFrom(board);
                    played.TrySwapAdjacent(hint.First, hint.Second);
                    SwapAnalysis swap = SwapValidator.Analyze(played, hint.First, hint.Second);
                    Assert.That(swap.Kind, Is.Not.EqualTo(SwapKind.Invalid), $"seed {seed}");
                    var cleared = new List<TileType>();
                    if (swap.Kind == SwapKind.SpecialSwap)
                    {
                        cleared.AddRange(BoardResolution.ClearCells(played, SpecialEffects.Plan(
                            played, swap.InitialActivations, new Random(draw), goal).RemovedPositions));
                    }

                    MatchAnalysis matches = MatchFinder.Analyze(played);
                    var created = SpecialCreationRules.FindCreations(matches, hint.First, hint.Second).Select(c => c.Type).ToArray();
                    cleared.AddRange(BoardResolution.ClearCells(played, matches.MatchedPositions));

                    string context = $"seed {seed} draw {draw} {hint.Category}";
                    int goalCleared = cleared.Count(type => type == goal.Color);
                    Assert.That(goalCleared, Is.GreaterThanOrEqualTo(hint.GoalTiles), context);
                    Assert.That(cleared.Count(TileRules.IsNormalMatchItem), Is.GreaterThanOrEqualTo(hint.NormalTiles), context);
                    switch (hint.Category)
                    {
                        case MoveHintCategory.CompletesGoal: Assert.That(goalCleared, Is.GreaterThanOrEqualTo(goal.Remaining), context); break;
                        case MoveHintCategory.CreatesSpectrum: Assert.That(created, Does.Contain(TileType.LightBall), context); break;
                        case MoveHintCategory.CreatesNova: Assert.That(created, Does.Contain(TileType.TNT), context); break;
                        case MoveHintCategory.CreatesWisp: Assert.That(created, Does.Contain(TileType.Propeller), context); break;
                        case MoveHintCategory.CreatesBeam:
                            Assert.That(created, Has.Some.EqualTo(TileType.HorizontalRocket).Or.Some.EqualTo(TileType.VerticalRocket), context);
                            break;
                    }
                }
            }

            Assert.That(seen.Count, Is.GreaterThanOrEqualTo(5), string.Join(", ", seen));
        }

        private static MoveHint? Find(string rows, TileType? goal = null, int needed = 0)
        {
            return MoveHintPlanner.FindBest(TestBoards.Create(rows.Split('|')),
                goal.HasValue ? new TargetPreference(goal.Value, needed) : (TargetPreference?)null);
        }

        private static void AssertHint(MoveHint? hint, MoveHintCategory category, int firstX, int firstY, int secondX, int secondY)
        {
            Assert.That(hint, Is.Not.Null);
            Assert.That((hint.Value.Category, hint.Value.First, hint.Value.Second),
                Is.EqualTo((category, new GridPosition(firstX, firstY), new GridPosition(secondX, secondY))));
        }

        private static TileType[] Tiles(Board board)
        {
            return (from y in Enumerable.Range(0, board.Height) from x in Enumerable.Range(0, board.Width)
                    select board.GetTile(new GridPosition(x, y))).ToArray();
        }
    }
}
