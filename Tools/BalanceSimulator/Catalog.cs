using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using Match3.Core;

record Level(int Number, int Seed, TileType Goal, int Target, int Moves);

static class Catalog
{
    public const int Width = 8, Height = 8, Points = 100;
    public static readonly TileType[] Palette =
    {
        TileType.Red, TileType.Green, TileType.Blue, TileType.Yellow, TileType.Purple, TileType.Orange
    };

    // Fixed inputs from the corrected Phase 18.6.1 experiment, in catalog order.
    public static readonly Level[] Levels =
    {
        new(1, 42, TileType.Red, 25, 20),
        new(2, 17, TileType.Green, 18, 28),
        new(3, 73, TileType.Blue, 21, 28),
        new(4, 111, TileType.Yellow, 22, 28),
        new(5, 202, TileType.Purple, 27, 28),
        new(6, 314, TileType.Orange, 30, 26),
        new(7, 478, TileType.Blue, 24, 26),
        new(8, 442, TileType.Red, 29, 28),
        new(9, 482, TileType.Orange, 28, 28),
        new(10, 410, TileType.Green, 24, 24),
        new(11, 423, TileType.Yellow, 31, 30),
        new(12, 424, TileType.Purple, 26, 26),
        new(13, 421, TileType.Orange, 30, 30),
        new(14, 435, TileType.Yellow, 26, 24),
        new(15, 476, TileType.Red, 29, 28),
        new(16, 481, TileType.Blue, 33, 30),
        new(17, 448, TileType.Purple, 32, 28),
        new(18, 432, TileType.Green, 26, 24),
        new(19, 400, TileType.Red, 31, 28),
        new(20, 429, TileType.Purple, 35, 30),
    };

    // Compare the exact fields Unity currently serializes. A format change requires review.
    public static void Verify()
    {
        const string asset = "../../Assets/Levels/InitialLevelCatalog.asset";
        var lines = File.ReadAllLines(asset);
        int index = Array.IndexOf(lines, "  levels:") + 1;
        if (index == 0 || lines.Length != index + Levels.Length * 4)
            throw new InvalidDataException("Expected the ordered 20-level collection catalog.");

        for (int i = 0; i < Levels.Length; i++)
        {
            var level = Levels[i];
            if (level.Number != i + 1 ||
                lines[index++] != $"  - startingMoveCount: {level.Moves}" ||
                lines[index++] != $"    goalTileType: {(int)level.Goal}" ||
                lines[index++] != $"    goalTarget: {level.Target}" ||
                lines[index++] != $"    seed: {level.Seed}")
                throw new InvalidDataException($"Catalog mismatch at level {i + 1}.");
        }

        var scene = File.ReadAllText("../../Assets/Scenes/SampleScene.unity").ReplaceLineEndings("\n");
        string[] Component(string name) => scene.Split("\n--- ")
            .Single(doc => doc.Contains($"  m_EditorClassIdentifier: Match3.Presentation::Match3.Presentation.{name}\n"))
            .Split('\n');

        var flow = Component("GameFlowController");
        var board = Component("BoardBootstrap");
        var guid = File.ReadLines(asset + ".meta").Single(line => line.StartsWith("guid: "));
        var id = board[0].Split('&').Last();
        var bytes = new byte[Palette.Length * sizeof(int)];
        for (int i = 0; i < Palette.Length; i++)
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(i * sizeof(int)), (int)Palette[i]);

        if (!flow.Contains($"  catalog: {{fileID: 11400000, {guid}, type: 2}}") ||
            !flow.Contains($"  bootstrap: {{fileID: {id}}}") ||
            !board.Contains($"  width: {Width}") || !board.Contains($"  height: {Height}") ||
            !board.Contains($"  pointsPerClearedTile: {Points}") ||
            !board.Contains($"  palette: {Convert.ToHexStringLower(bytes)}"))
            throw new InvalidDataException("SampleScene references or board configuration changed.");

        Console.WriteLine($"Verified {Levels.Length} levels, {Width}x{Height}, {string.Join(",", Palette)}, {Points} points per normal clear.");
    }
}
