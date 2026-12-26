using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Match3.Core;

static class Program
{
    static readonly TileType[] Palette =
    {
        TileType.Red, TileType.Green, TileType.Blue, TileType.Yellow, TileType.Purple, TileType.Orange
    };

    static GridPosition At(int x, int y) => new GridPosition(x, y);

    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        switch (args.Length == 1 ? args[0] : "")
        {
            case "check":
                // Run all three even if one fails, so one run shows everything that changed.
                bool passed = MatchedCells() & LegalMoves() & SpectrumPairs();
                Console.WriteLine(passed ? "All checks match." : "FAILED: see the differences above.");
                return passed ? 0 : 1;
            case "cost":
                Cost();
                return 0;
            default:
                Console.Error.WriteLine("Usage: dotnet run --project AlgorithmChecks -c Release -- check|cost");
                return 2;
        }
    }

    // Rule check: which cells are matched. One Random(1) stream fills all boards, so their order matters.
    static bool MatchedCells()
    {
        const int boards = 40000;
        var random = new Random(1);
        int withMatch = 0, mismatches = 0;
        for (int i = 0; i < boards; i++)
        {
            var board = new Board(8, 8);
            int colours = 3 + i % 4;
            double specialChance = i % 3 == 0 ? 0.05 : 0;
            for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                board.SetTile(At(x, y), random.NextDouble() < specialChance
                    ? TileType.HorizontalRocket + random.Next(5)
                    : Palette[random.Next(colours)]);

            var expected = Reference.MatchedCells(Reference.Snapshot(board));
            var actual = MatchFinder.FindMatches(board).Select(p => (p.X, p.Y)).ToHashSet();
            if (expected.Count > 0) withMatch++;
            if (!expected.SetEquals(actual) && ++mismatches <= 3)
                ShowMismatch($"matched-cell board {i}", board,
                    $"only the reference: {string.Join(" ", expected.Except(actual))}",
                    $"only the game:      {string.Join(" ", actual.Except(expected))}");
        }
        return Report("Matched cells", $"{boards} boards, {withMatch} with a match, {mismatches} mismatches",
            "40000 boards, 38639 with a match, 0 mismatches");
    }

    // Rule check: whether any legal move exists, on generated boards from 3x3 to 6x6.
    static bool LegalMoves()
    {
        const int boards = 6000;
        int dead = 0, mismatches = 0;
        for (int seed = 0; seed < boards; seed++)
        {
            var board = BoardGenerator.Generate(3 + seed % 4, 3 + seed / 4 % 4, Palette, seed);
            bool expected = Reference.HasLegalMove(Reference.Snapshot(board));
            bool actual = BoardPlayability.HasAnyLegalMove(board);
            if (!expected) dead++;
            if (expected != actual && ++mismatches <= 3)
                ShowMismatch($"legal-move board, seed {seed}", board, $"reference: {expected}", $"game:      {actual}");
        }
        return Report("Legal moves", $"{boards} boards, {dead} with no move, {mismatches} mismatches",
            "6000 boards, 891 with no move, 0 mismatches");
    }

    // Recorded design measurement, not a rule check: is swapping two Spectrum Cores better than using one?
    // Both sides use the game's own effects. A difference means the recorded numbers are out of date.
    static bool SpectrumPairs()
    {
        int boards = 0, sameColour = 0, hintedPair = 0, equal = 0, singleBetter = 0;
        int pairTotal = 0, singleTotal = 0, leftTotal = 0;
        for (int seed = 0; seed < 2000; seed++)
        {
            var board = BoardGenerator.GeneratePlayable(8, 8, Palette, seed);
            GridPosition left = At(3, 3), right = At(4, 3);
            board.SetTile(left, TileType.LightBall);
            board.SetTile(right, TileType.LightBall);
            if (MatchFinder.FindMatches(board).Count > 0) continue;
            boards++;

            if (MoveHintPlanner.FindBest(board)?.Category == MoveHintCategory.TwoSpecials) hintedPair++;
            int leftBest = BestSingle(board, left, At(2, 3), At(3, 2), At(3, 4));
            int rightBest = BestSingle(board, right, At(5, 3), At(4, 2), At(4, 4));
            int single = Math.Max(leftBest, rightBest);

            board.TrySwapAdjacent(left, right);
            var cleared = SwapValidator.Analyze(board, left, right).InitialActivations
                .Select(a => NormalCells(board, a).ToHashSet()).ToArray();
            if (cleared[0].SetEquals(cleared[1])) sameColour++;
            int pair = cleared[0].Union(cleared[1]).Count();

            pairTotal += pair;
            singleTotal += single;
            leftTotal += leftBest;
            if (single == pair) equal++;
            if (single > pair) singleBetter++;
        }
        Console.WriteLine($"  Average normal gems cleared at once: pair {(double)pairTotal / boards:F3}, " +
            $"better single core {(double)singleTotal / boards:F3}, left core only {(double)leftTotal / boards:F3}. " +
            $"One core clears as many on {100.0 * equal / boards:F2}% of boards.");
        return Report("Spectrum pairs",
            $"{boards} boards, same colour {sameColour}, hint chose pair {hintedPair}, cleared {pairTotal}/{singleTotal}/{leftTotal}, " +
            $"single equal {equal}, single better {singleBetter}",
            "2000 boards, same colour 2000, hint chose pair 2000, cleared 28356/27638/26088, single equal 1683, single better 0");
    }

    // Most normal gems one core clears when swapped with any of the given neighbours.
    static int BestSingle(Board board, GridPosition core, params GridPosition[] neighbours)
    {
        int best = 0;
        foreach (var neighbour in neighbours)
        {
            board.TrySwapAdjacent(core, neighbour);
            foreach (var activation in SwapValidator.Analyze(board, core, neighbour).InitialActivations)
                best = Math.Max(best, NormalCells(board, activation).Count());
            board.TrySwapAdjacent(core, neighbour);
        }
        return best;
    }

    static IEnumerable<GridPosition> NormalCells(Board board, SpecialActivation activation) =>
        SpecialEffects.GetFootprint(board, activation.Position, activation.TargetColor)
            .Where(p => TileRules.IsNormalMatchItem(board.GetTile(p)));

    static bool Report(string name, string actual, string expected)
    {
        bool same = actual == expected;
        Console.WriteLine($"{(same ? "ok  " : "FAIL")} {name}: {actual}");
        if (!same) Console.WriteLine($"     expected: {expected}");
        return same;
    }

    static void ShowMismatch(string title, Board board, params string[] details)
    {
        Console.WriteLine($"Mismatch on {title} (top row first):");
        for (int y = board.Height - 1; y >= 0; y--)
            Console.WriteLine("  " + string.Concat(Enumerable.Range(0, board.Width)
                .Select(x => ".RGBYPOHVFTL"[(int)board.GetTile(At(x, y))])));
        foreach (string detail in details) Console.WriteLine("  " + detail);
    }

    // Desktop timing and allocation. Printed for comparison only: it depends on the machine and never fails.
    static void Cost()
    {
        const int repeats = 3000;
        Console.WriteLine($"{RuntimeName()}, average of {repeats} calls after {repeats} warm-up calls");
        foreach (int seed in new[] { 42, 17, 73 })
        {
            var board = BoardGenerator.GeneratePlayable(8, 8, Palette, seed);
            var operations = new (string Name, Action Run)[]
            {
                ("first legal move", () => BoardPlayability.HasAnyLegalMove(board)),
                ("hint", () => MoveHintPlanner.FindBest(board)),
                ("one match analysis", () => MatchFinder.Analyze(board)),
                ("every swap", () => TryEverySwap(board)),
            };
            foreach (var (name, run) in operations)
            {
                for (int i = 0; i < repeats; i++) run();
                long before = GC.GetAllocatedBytesForCurrentThread();
                var watch = Stopwatch.StartNew();
                for (int i = 0; i < repeats; i++) run();
                watch.Stop();
                long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                Console.WriteLine($"seed {seed} {name,-18} {watch.Elapsed.TotalMicroseconds / repeats,8:F1} us " +
                    $"{bytes / repeats / 1024.0,8:F1} KB");
            }
        }
    }

    static string RuntimeName() => System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription;

    // The most a legal-move scan can cost: every swap is validated, with no early exit.
    // Allocates nothing of its own except the board copy, so the memory shown belongs to the game's code.
    static void TryEverySwap(Board source)
    {
        var board = new Board(source.Width, source.Height);
        board.CopyTilesFrom(source);
        for (int y = 0; y < board.Height; y++)
        for (int x = 0; x < board.Width; x++)
        {
            TrySwap(board, At(x, y), At(x + 1, y));
            TrySwap(board, At(x, y), At(x, y + 1));
        }
    }

    static void TrySwap(Board board, GridPosition first, GridPosition second)
    {
        if (!board.IsInBounds(second)) return;
        board.TrySwapAdjacent(first, second);
        SwapValidator.IsValidResult(board, first, second);
        board.TrySwapAdjacent(first, second);
    }
}
