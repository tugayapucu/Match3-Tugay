using System.Collections.Generic;
using System.Linq;
using Match3.Core;

// A second, separately written answer to two questions the game's rules also answer.
// It copies the board into a plain array once and then calls no Core rule. A mistake in MatchFinder, TileRules,
// SwapValidator, BoardPlayability or Board's swap therefore shows up as a difference instead of being repeated here.
static class Reference
{
    public static TileType[,] Snapshot(Board board)
    {
        var tiles = new TileType[board.Width, board.Height];
        for (int y = 0; y < board.Height; y++)
        for (int x = 0; x < board.Width; x++)
            tiles[x, y] = board.GetTile(new GridPosition(x, y));
        return tiles;
    }

    // MatchFinder walks each line and measures runs. This tests every group of three and every 2x2 square instead.
    public static HashSet<(int X, int Y)> MatchedCells(TileType[,] tiles)
    {
        var matched = new HashSet<(int X, int Y)>();
        for (int y = 0; y < tiles.GetLength(1); y++)
        for (int x = 0; x < tiles.GetLength(0); x++)
        {
            if (!IsNormal(tiles[x, y])) continue;
            AddIfSameColour(tiles, matched, (x, y), (x + 1, y), (x + 2, y));
            AddIfSameColour(tiles, matched, (x, y), (x, y + 1), (x, y + 2));
            AddIfSameColour(tiles, matched, (x, y), (x + 1, y), (x, y + 1), (x + 1, y + 1));
        }
        return matched;
    }

    // Tries every neighbouring swap. Empty cells cannot move, a special gem can always be swapped,
    // and two normal gems need a match that includes one of the swapped cells.
    public static bool HasLegalMove(TileType[,] tiles)
    {
        for (int y = 0; y < tiles.GetLength(1); y++)
        for (int x = 0; x < tiles.GetLength(0); x++)
        foreach (var (otherX, otherY) in new[] { (x + 1, y), (x, y + 1) })
        {
            if (otherX >= tiles.GetLength(0) || otherY >= tiles.GetLength(1)) continue;
            TileType first = tiles[x, y], second = tiles[otherX, otherY];
            if (first == TileType.Empty || second == TileType.Empty) continue;
            if (!IsNormal(first) || !IsNormal(second)) return true;

            (tiles[x, y], tiles[otherX, otherY]) = (second, first);
            var matched = MatchedCells(tiles);
            (tiles[x, y], tiles[otherX, otherY]) = (first, second);
            if (matched.Contains((x, y)) || matched.Contains((otherX, otherY))) return true;
        }
        return false;
    }

    static void AddIfSameColour(TileType[,] tiles, HashSet<(int X, int Y)> matched, params (int X, int Y)[] cells)
    {
        var (x, y) = cells[0];
        if (cells.All(c => c.X < tiles.GetLength(0) && c.Y < tiles.GetLength(1) && tiles[c.X, c.Y] == tiles[x, y]))
            matched.UnionWith(cells);
    }

    static bool IsNormal(TileType tile) => tile >= TileType.Red && tile <= TileType.Orange;
}
