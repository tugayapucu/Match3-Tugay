using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Match3.Core;
using static Catalog;

static class Sim
{
    enum Model { Expert, Casual, Novice }
    const int HistoryLength = 46; // Move zero and the original 45-move observation window.

    // Keep this order aligned with BoardResolutionRunner.ResolveUntilStableRoutine.
    static List<TileType> Resolve(Board board, SwapAnalysis move, Random refill, Random targeting, TargetPreference? goalPref)
    {
        var cleared = new List<TileType>();
        bool firstScan = true;
        while (true)
        {
            bool removedByEffects = false;
            if (firstScan && move.InitialActivations.Count > 0)
            {
                var plan = SpecialEffects.Plan(board, move.InitialActivations, targeting, goalPref);
                foreach (var tile in BoardResolution.ClearCells(board, plan.RemovedPositions))
                    if (TileRules.IsNormalMatchItem(tile)) cleared.Add(tile);
                removedByEffects = plan.RemovedPositions.Count > 0;
            }
            var analysis = MatchFinder.Analyze(board);
            var creations = SpecialCreationRules.FindCreations(analysis,
                firstScan ? move.First : null, firstScan ? move.Second : null);
            firstScan = false;
            if (analysis.MatchedPositions.Count == 0 && !removedByEffects) break;
            foreach (var tile in BoardResolution.ClearCells(board, analysis.MatchedPositions))
                if (TileRules.IsNormalMatchItem(tile)) cleared.Add(tile);
            BoardResolution.PlaceSpecials(board, creations);
            BoardResolution.ApplyGravity(board);
            BoardResolution.Refill(board, Palette, refill);
        }
        return cleared;
    }

    struct Candidate
    {
        public GridPosition A, B;
        public int Goal, Created, Total;
    }

    static List<Candidate> Candidates(Board board, TileType goal, TargetPreference? goalPref)
    {
        var list = new List<Candidate>();
        var clone = new Board(board.Width, board.Height);
        // One throwaway stream per candidate list, shared across its special swaps in scan order.
        var evalRandom = new Random(1);
        for (int y = 0; y < board.Height; y++)
        for (int x = 0; x < board.Width; x++)
        for (int d = 0; d < 2; d++)
        {
            var a = new GridPosition(x, y);
            var b = d == 0 ? new GridPosition(x + 1, y) : new GridPosition(x, y + 1);
            if (!board.IsInBounds(b)) continue;
            clone.CopyTilesFrom(board);
            if (!clone.TrySwapAdjacent(a, b)) continue;
            var swap = SwapValidator.Analyze(clone, a, b);
            if (swap.Kind == SwapKind.Invalid) continue;
            var candidate = new Candidate { A = a, B = b };
            if (swap.Kind == SwapKind.NormalMatch)
            {
                var matches = MatchFinder.Analyze(clone);
                candidate.Goal = matches.MatchedPositions.Count(p => clone.GetTile(p) == goal);
                candidate.Total = matches.MatchedPositions.Count;
                candidate.Created = SpecialCreationRules.FindCreations(matches, a, b).Count;
            }
            else
            {
                var plan = SpecialEffects.Plan(clone, swap.InitialActivations, evalRandom, goalPref);
                candidate.Goal = plan.RemovedPositions.Count(p => clone.GetTile(p) == goal);
                candidate.Total = plan.RemovedPositions.Count(p => TileRules.IsNormalMatchItem(clone.GetTile(p)));
            }
            list.Add(candidate);
        }
        return list;
    }

    static Candidate Choose(List<Candidate> cands, Model model, Random bot)
    {
        if (model == Model.Novice) return cands[bot.Next(cands.Count)];
        if (model == Model.Casual)
        {
            var goalMoves = cands.Where(c => c.Goal > 0).ToList();
            var pool = goalMoves.Count > 0 ? goalMoves : cands;
            return pool[bot.Next(pool.Count)];
        }
        int best = cands.Max(Score);
        var top = cands.Where(c => Score(c) == best).ToList();
        return top[bot.Next(top.Count)];
    }

    static int Score(Candidate c) => c.Goal * 10 + c.Created * 15 + c.Total;

    record Attempt(int[] Goals, int[] Clears, int Recoveries, LevelStatus Outcome, int Used, int Score);

    static Attempt Run(Level level, Model model, int botSeed, bool objectiveTargeting)
    {
        var board = BoardGenerator.GeneratePlayable(Width, Height, Palette, level.Seed);
        var start = new Board(Width, Height);
        start.CopyTilesFrom(board);
        var refill = new Random(level.Seed);
        var targeting = new Random(unchecked(level.Seed ^ 0x5EED1234));
        var bot = new Random(botSeed);
        var progress = new LevelProgress(level.Moves, level.Goal, level.Target, Points);
        var goals = new int[HistoryLength];
        var clears = new int[HistoryLength];
        int recoveries = 0, used = 0;
        while (progress.Status == LevelStatus.Playing)
        {
            var preference = objectiveTargeting ? progress.OutstandingGoal : null;
            var candidates = Candidates(board, level.Goal, preference);
            if (candidates.Count == 0) throw new InvalidOperationException("Dead board reached the player.");
            var choice = Choose(candidates, model, bot);
            if (!board.TrySwapAdjacent(choice.A, choice.B))
                throw new InvalidOperationException("Selected swap could not be applied.");
            var move = SwapValidator.Analyze(board, choice.A, choice.B);
            if (move.Kind == SwapKind.Invalid) throw new InvalidOperationException("Selected swap was invalid.");

            var result = new ResolutionResult(Resolve(board, move, refill, targeting, preference));
            progress.ApplyValidMove(result);
            used++;
            // Historical counters include overshoot on the winning move. Core caps the playable goal.
            goals[used] = goals[used - 1] + result.CountOf(level.Goal);
            clears[used] = clears[used - 1] + result.ClearedCount;
            if (progress.Status == LevelStatus.Playing && DeadBoardRecovery.RecoverIfDead(board, Palette, refill, start))
                recoveries++;
        }

        // Repeat the final observations without playing extra moves.
        Array.Fill(goals, goals[used], used + 1, HistoryLength - used - 1);
        Array.Fill(clears, clears[used], used + 1, HistoryLength - used - 1);
        return new Attempt(goals, clears, recoveries, progress.Status, used, progress.Score);
    }

    // Replays BoardBootstrapTests' seed-93 fixture: ten moves must reach Seed93DeadRows with 33 cleared and 3 Red.
    static void VerifySeed93()
    {
        int[,] moves = { { 5, 7, 6, 7 }, { 2, 7, 3, 7 }, { 5, 6, 5, 7 }, { 1, 6, 1, 7 }, { 0, 7, 1, 7 },
                         { 3, 7, 4, 7 }, { 2, 6, 3, 6 }, { 3, 6, 3, 7 }, { 1, 6, 1, 7 }, { 4, 5, 5, 5 } };
        string[] rows = { "PGGOYYOP", "BRYBGBGY", "OYBPYRPY", "PGRPRBGP", "PGOGBOYO", "OYRGGPPY", "BYPRYORR", "GRPBGPYR" };
        const int seed = 93;
        var board = BoardGenerator.GeneratePlayable(Width, Height, Palette, seed);
        var refill = new Random(seed);
        var targeting = new Random(unchecked(seed ^ 0x5EED1234));
        int cleared = 0, red = 0;
        for (int i = 0; i < 10; i++)
        {
            var a = new GridPosition(moves[i, 0], moves[i, 1]);
            var b = new GridPosition(moves[i, 2], moves[i, 3]);
            if (!board.TrySwapAdjacent(a, b)) throw new InvalidOperationException("Seed 93 swap failed at index " + i);
            var move = SwapValidator.Analyze(board, a, b);
            if (move.Kind == SwapKind.Invalid) throw new InvalidOperationException("Invalid seed 93 move at index " + i);
            var removed = Resolve(board, move, refill, targeting, null);
            cleared += removed.Count;
            red += removed.Count(t => t == TileType.Red);
        }
        const string symbols = ".RGBYPO";
        bool same = true;
        for (int row = 0; row < 8; row++)
        for (int x = 0; x < 8; x++)
            same &= board.GetTile(new GridPosition(x, 7 - row)) == (TileType)symbols.IndexOf(rows[row][x]);
        if (!same || cleared != 33 || red != 3 || BoardPlayability.HasAnyLegalMove(board))
            throw new InvalidOperationException("Seed 93 failed the ten-move dead-board replay.");
    }

    static int Main(string[] args)
    {
        if (args.Length != 1 || args[0] is not ("quick" or "endpoints" or "full" or "control"))
        {
            Console.Error.WriteLine("Usage: dotnet run -c Release -- quick|endpoints|full|control");
            return 2;
        }

        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        string mode = args[0];
        int runs = mode == "quick" ? 10 : 2000;
        string filename = mode + ".tsv";
        string expected;
        try
        {
            expected = File.ReadLines("expected.sha256").Single(line => line.EndsWith("  " + filename)).Split(' ')[0];
            Catalog.Verify();
            VerifySeed93();
        }
        catch (Exception error) when (error is InvalidDataException or IOException or InvalidOperationException)
        {
            Console.Error.WriteLine($"Preflight failed: {error.Message}");
            return 1;
        }

        Directory.CreateDirectory("results");
        string path = Path.Combine("results", filename);
        int attempts = 0, wins = 0, recoveries = 0;
        Console.WriteLine($"{mode}, bot seeds 1000-{999 + runs}. Seed 93 replay passed.");
        Console.WriteLine("Level Model  Wins/attempts  Rate   Median  Mean moves  Max score  Recoveries");
        using (var writer = new StreamWriter(path) { NewLine = "\r\n" })
        {
            writer.WriteLine("level\tseed\tgoal\tmodel\trun\trecoveries\toutcome\tmovesUsed\tgoalCum\tclearedCum");
            foreach (var level in Levels)
            {
                if (mode == "endpoints" && level.Number is not (1 or 20)) continue;
                foreach (var model in Enum.GetValues<Model>())
                {
                    var results = new Attempt[runs];
                    Parallel.For(0, runs, r => results[r] = Run(level, model, 1000 + r, mode != "control"));
                    for (int r = 0; r < runs; r++)
                    {
                        var play = results[r];
                        writer.WriteLine($"L{level.Number}\t{level.Seed}\t{level.Goal}\t{model}\t{r}\t{play.Recoveries}\t" +
                            $"{play.Outcome}\t{play.Used}\t{string.Join(",", play.Goals)}\t{string.Join(",", play.Clears)}");
                    }

                    // common.py used the upper middle winning move, even for an even number of wins.
                    var winning = results.Where(p => p.Outcome == LevelStatus.Won).Select(p => p.Used).Order().ToArray();
                    string median = winning.Length == 0 ? "-" : winning[winning.Length / 2].ToString();
                    int recovered = results.Sum(p => p.Recoveries);
                    Console.WriteLine($"L{level.Number,-4} {model,-6} {winning.Length,4}/{runs,-4} {100.0 * winning.Length / runs,7:F2}% " +
                        $"{median,5} {results.Average(p => p.Used),11:F4} {results.Max(p => p.Score),10} {recovered,10}");
                    attempts += runs;
                    wins += winning.Length;
                    recoveries += recovered;
                }
            }
        }

        using var file = File.OpenRead(path);
        string actual = Convert.ToHexStringLower(SHA256.HashData(file));
        Console.WriteLine($"{wins}/{attempts} wins, dead-board recoveries {recoveries}. {path} SHA-256 {actual}");
        if (actual == expected)
        {
            Console.WriteLine("Exact match.");
            return 0;
        }
        Console.Error.WriteLine($"Historical result mismatch. Expected {expected}.");
        return 1;
    }
}
