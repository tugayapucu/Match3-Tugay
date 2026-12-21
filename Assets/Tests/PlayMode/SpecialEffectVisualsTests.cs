using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Match3.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Match3.Presentation.Tests
{
    // Phase 18.6.2: presentation-only special-effect visuals. They dispatch per special type from Core's plan, stay in
    // bounded pools, clean up on expiry, StopAll and Render, follow Core's Wisp target, and leave the resolution, its
    // random streams, the activation order and the blocking timeline exactly as without them.
    public class SpecialEffectVisualsTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly TileType[] Palette =
            { TileType.Red, TileType.Green, TileType.Blue, TileType.Yellow, TileType.Purple, TileType.Orange };
        // No two equal colours touch in a row or column, so nothing matches before a move.
        private static readonly string[] Colours = { "RGBYP", "YPRGB", "GBYPR", "PRGBY", "BYPRG" };

        private readonly List<Object> created = new List<Object>();
        private TileView template;

        [SetUp]
        public void SetUp()
        {
            template = TestTiles.CreateTemplate("VfxTestTileTemplate");
            created.Add(template.gameObject);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var item in created)
            {
                if (item != null) Object.Destroy(item);
            }

            created.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayActivation_ShowsTheApprovedVisualForEachSpecialType()
        {
            var (view, visuals) = CreateBoardView("VfxDispatch", Vector3.zero, withVisuals: true);
            yield return null;

            // Beam: two outward halves of glow and core, a centre flash and 20 directional sparks.
            AssertVisual(view, visuals, TileType.HorizontalRocket, pulses: 5, arcs: 0, particles: 20);
            AssertVisual(view, visuals, TileType.VerticalRocket, pulses: 5, arcs: 0, particles: 20);
            // Nova: centre flash and shockwave ring, 24 radial sparks.
            AssertVisual(view, visuals, TileType.TNT, pulses: 2, arcs: 0, particles: 24);
            // Wisp takeoff: a glow and 10 sparks (flight and impact come from the feedback).
            AssertVisual(view, visuals, TileType.Propeller, pulses: 1, arcs: 0, particles: 10);
            // Spectrum aimed at Red: one arc per Red target (five on this board), bursts only when each arc arrives.
            AssertVisual(view, visuals, TileType.LightBall, pulses: 1, arcs: 5, particles: 0);
        }

        [UnityTest]
        public IEnumerator Pools_StayBounded_ByRecyclingTheOldestEffects()
        {
            var (view, visuals) = CreateBoardView("VfxBounds", Vector3.zero, withVisuals: true);
            var board = new Board(7, 7);
            for (int y = 0; y < 7; y++)
                for (int x = 0; x < 7; x++)
                    board.SetTile(new GridPosition(x, y), TileType.Red);
            board.SetTile(new GridPosition(3, 3), TileType.LightBall);
            view.Render(board);
            yield return null;

            var spectrum = SpecialEffects.Plan(board, new[] { new SpecialActivation(new GridPosition(3, 3), TileType.Red) });
            Assert.That(spectrum.Effects[0].Footprint.Count, Is.EqualTo(49), "48 targets plus the Spectrum Core.");
            visuals.PlayActivation(spectrum.Effects[0]);
            Assert.That(visuals.ActiveArcCount, Is.EqualTo(SpecialEffectVisuals.ArcCapacity));

            board.SetTile(new GridPosition(3, 3), TileType.TNT);
            var nova = SpecialEffects.Plan(board, new[] { new SpecialActivation(new GridPosition(3, 3)) });
            for (int i = 0; i < 20; i++) visuals.PlayActivation(nova.Effects[0]);
            Assert.That(visuals.ActivePulseCount, Is.EqualTo(SpecialEffectVisuals.PulseCapacity));
            Assert.That(visuals.ParticleCount, Is.LessThanOrEqualTo(SpecialEffectVisuals.ParticleCapacity));
            Assert.That(visuals.transform.Find("SpecialEffectVisuals").childCount,
                Is.EqualTo(SpecialEffectVisuals.PulseCapacity + SpecialEffectVisuals.ArcCapacity
                    + SpecialEffectVisuals.FlyerCapacity + 1), "The pool never grows.");
        }

        [UnityTest]
        public IEnumerator Effects_Expire_AndStopAllAndRenderClearEverything()
        {
            var (view, visuals) = CreateBoardView("VfxCleanup", Vector3.zero, withVisuals: true);
            var board = BoardWith(new GridPosition(2, 2), TileType.TNT);
            view.Render(board);
            yield return null;
            var nova = SpecialEffects.Plan(board, new[] { new SpecialActivation(new GridPosition(2, 2)) }).Effects[0];

            visuals.PlayActivation(nova);
            Assert.That(visuals.ActivePulseCount, Is.GreaterThan(0));
            yield return new WaitForSeconds(0.9f);
            Assert.That(visuals.ActivePulseCount, Is.Zero, "Every pulse expires after its lifetime.");
            Assert.That(visuals.ParticleCount, Is.Zero);

            visuals.PlayActivation(nova);
            visuals.StopAll();
            Assert.That(visuals.ActivePulseCount + visuals.ActiveArcCount + visuals.ParticleCount, Is.Zero);

            visuals.PlayActivation(nova);
            view.Render(board);
            Assert.That(visuals.ActivePulseCount + visuals.ParticleCount, Is.Zero, "A new level or restart leaves nothing.");
        }

        [UnityTest]
        public IEnumerator WispFlight_CurvesToCoresTarget_ThenItsPooledCopyReturnsWithAClearedTrail()
        {
            var (view, visuals) = CreateBoardView("VfxWisp", Vector3.zero, withVisuals: true);
            var board = BoardWith(new GridPosition(0, 0), TileType.Propeller);
            view.Render(board);
            yield return null;
            var plan = SpecialEffects.Plan(board, new[] { new SpecialActivation(new GridPosition(0, 0)) }, new System.Random(5));
            Vector3 start = view.GetCellWorldPosition(new GridPosition(0, 0));
            Vector3 end = view.GetCellWorldPosition(plan.Effects[0].RemoteTarget.Value);

            bool finished = false;
            // The first step runs at once and creates the pool, so its pooled copies can be found right after.
            view.StartCoroutine(Run(view.AnimateSpecialEffects(plan), () => finished = true));
            var flyer = visuals.transform.Find("SpecialEffectVisuals").GetComponentsInChildren<TrailRenderer>(true);
            float farthestFromLine = 0f;
            Vector3 lastFlying = Vector3.zero;
            Vector3 low = view.GetCellWorldPosition(new GridPosition(0, 0));
            Vector3 high = view.GetCellWorldPosition(new GridPosition(4, 4));
            while (!finished)
            {
                foreach (var trail in flyer)
                {
                    var renderer = trail.GetComponent<SpriteRenderer>();
                    if (trail.gameObject.activeSelf && renderer.enabled)
                    {
                        Vector3 p = trail.transform.position;
                        lastFlying = p;
                        Assert.That(p.x, Is.InRange(low.x - 1e-4f, high.x + 1e-4f), "The flight stays over the board.");
                        Assert.That(p.y, Is.InRange(low.y - 1e-4f, high.y + 1e-4f), "The flight stays over the board.");
                        Vector3 along = (end - start).normalized;
                        farthestFromLine = Mathf.Max(farthestFromLine, Vector3.Cross(along, p - start).magnitude);
                    }
                }

                yield return null;
            }

            Assert.That(Vector3.Distance(lastFlying, end), Is.LessThan(1e-4f), "The copy lands exactly on Core's target.");
            Assert.That(farthestFromLine, Is.GreaterThan(0.05f), "The flight curves instead of following the straight line.");
            yield return new WaitForSeconds(0.35f);
            Assert.That(visuals.ActiveFlyerCount, Is.Zero, "After its trail fades the copy returns to the pool.");

            // A reused copy never draws its previous flight's trail.
            var origin = view.GetTileView(new GridPosition(0, 0));
            var copy = visuals.AcquireFlyer(origin, Vector3.one);
            copy.position += Vector3.right * 2f;
            yield return null;
            copy.position += Vector3.right * 2f;
            yield return null;
            visuals.ReleaseFlyer(copy);
            Transform again = null;
            for (int i = 0; i < SpecialEffectVisuals.FlyerCapacity; i++)
            {
                again = visuals.AcquireFlyer(origin, Vector3.one);
                Assert.That(again.GetComponent<TrailRenderer>().positionCount, Is.Zero);
                visuals.ReleaseFlyer(again);
            }
        }

        // The same chain (Beam -> Nova and Wisp) on two identical boards, one with visuals: the Board, the result, both
        // random streams and the frame on which the move finishes are identical, as are the activation order and frame.
        [UnityTest]
        public IEnumerator Resolution_WithAndWithoutVisuals_IsIdentical()
        {
            var (plain, _) = CreateBoardView("VfxPlain", Vector3.zero, withVisuals: false);
            var (rich, visuals) = CreateBoardView("VfxRich", new Vector3(30f, 0f, 0f), withVisuals: true);
            var boards = new[] { ChainBoard(), ChainBoard() };
            // As in a real move, the Board is swapped and the views show the swapped Board before resolution starts.
            var moves = new[] { Swap(boards[0]), Swap(boards[1]) };
            plain.Render(boards[0]);
            rich.Render(boards[1]);
            yield return null;

            var refill = new[] { new System.Random(7), new System.Random(7) };
            var targeting = new[] { new System.Random(2), new System.Random(2) };
            var results = new ResolutionResult[2];
            var finishedAt = new int[2];
            var views = new[] { plain, rich };
            for (int i = 0; i < 2; i++)
            {
                int index = i;
                var runner = new BoardResolutionRunner(boards[i], views[i], Palette, refill[i], 0.05f, 0.05f, targeting[i]);
                views[i].StartCoroutine(runner.ResolveUntilStable(moves[i], r => { results[index] = r; finishedAt[index] = Time.frameCount; }));
            }

            float deadline = Time.realtimeSinceStartup + 10f;
            bool sawEffects = false;
            while (results[0] == null || results[1] == null)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Resolution did not finish.");
                sawEffects |= visuals.ActivePulseCount + visuals.ParticleCount > 0;
                yield return null;
            }

            Assert.That(sawEffects, Is.True, "The rich board did show effects during the move.");
            Assert.That(Tiles(boards[1]), Is.EqualTo(Tiles(boards[0])));
            Assert.That(Sorted(results[1].ClearedTiles), Is.EqualTo(Sorted(results[0].ClearedTiles)));
            Assert.That(finishedAt[1], Is.EqualTo(finishedAt[0]), "Visuals add no blocking time.");
            Assert.That(refill[1].Next(), Is.EqualTo(refill[0].Next()));
            Assert.That(targeting[1].Next(), Is.EqualTo(targeting[0].Next()));

            // Activation callbacks (the sound hook) fire in the same order and on the same frames.
            var chains = new[] { ChainBoard(), ChainBoard() };
            var orders = new[] { new List<string>(), new List<string>() };
            var done = new int[2];
            for (int i = 0; i < 2; i++)
            {
                int index = i;
                var move = Swap(chains[i]);
                views[i].Render(chains[i]);
                var plan = SpecialEffects.Plan(chains[i], move.InitialActivations, new System.Random(2));
                views[i].StartCoroutine(Run(views[i].AnimateSpecialEffects(plan,
                    type => orders[index].Add(type + "@" + Time.frameCount)), () => done[index] = Time.frameCount));
            }

            while (done[0] == 0 || done[1] == 0)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline + 10f));
                yield return null;
            }

            Assert.That(orders[0].Count, Is.EqualTo(3), "Beam, then Nova and Wisp.");
            Assert.That(orders[1], Is.EqualTo(orders[0]));
            Assert.That(done[1], Is.EqualTo(done[0]));
        }

        private (BoardView, SpecialEffectVisuals) CreateBoardView(string name, Vector3 position, bool withVisuals)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            created.Add(go);
            var view = go.AddComponent<BoardView>();
            typeof(BoardView).GetField("tilePrefab", Fields).SetValue(view, template);
            if (!withVisuals)
            {
                return (view, null);
            }

            var visuals = go.AddComponent<SpecialEffectVisuals>();
            var texture = new Texture2D(8, 8);
            created.Add(texture);
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            foreach (var field in new[] { "glowSprite", "ringSprite", "streakSprite" })
            {
                var sprite = Sprite.Create(texture, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f);
                created.Add(sprite);
                typeof(SpecialEffectVisuals).GetField(field, Fields).SetValue(visuals, sprite);
            }

            foreach (var field in new[] { "spriteMaterial", "particleMaterial", "lineMaterial" })
            {
                var material = new Material(shader);
                created.Add(material);
                typeof(SpecialEffectVisuals).GetField(field, Fields).SetValue(visuals, material);
            }

            typeof(BoardView).GetField("effectVisuals", Fields).SetValue(view, visuals);
            return (view, visuals);
        }

        private static void AssertVisual(BoardView view, SpecialEffectVisuals visuals, TileType type, int pulses, int arcs,
            int particles)
        {
            var origin = new GridPosition(2, 2);
            var board = BoardWith(origin, type);
            view.Render(board);
            var activation = type == TileType.LightBall ? new SpecialActivation(origin, TileType.Red) : new SpecialActivation(origin);
            var plan = SpecialEffects.Plan(board, new[] { activation }, new System.Random(3));
            visuals.PlayActivation(plan.Effects[0]);
            Assert.That(visuals.ActivePulseCount, Is.EqualTo(pulses), type + " pulses");
            Assert.That(visuals.ActiveArcCount, Is.EqualTo(arcs), type + " arcs");
            Assert.That(visuals.ParticleCount, Is.EqualTo(particles), type + " sparks");
            Assert.That(board.GetTile(origin), Is.EqualTo(type), "Visuals never change the Board.");
            visuals.StopAll();
        }

        private static IEnumerator Run(IEnumerator routine, Action onDone)
        {
            yield return routine;
            onDone();
        }

        private static Board BoardWith(GridPosition position, TileType special)
        {
            var board = CreateBoard(Colours);
            board.SetTile(position, special);
            return board;
        }

        // Row 3 holds the Beam; after the swap it fires along row 2, hitting the Nova at (2,2) and the Wisp at (4,2).
        private static Board ChainBoard()
        {
            return CreateBoard("RGBYP", "HPRGB", "GBTPF", "PRGBY", "BYPRG");
        }

        private static SwapAnalysis Swap(Board board)
        {
            var first = new GridPosition(0, 3);
            var second = new GridPosition(0, 2);
            Assert.That(board.TrySwapAdjacent(first, second), Is.True);
            return SwapValidator.Analyze(board, first, second);
        }

        private static Board CreateBoard(params string[] rows)
        {
            var board = new Board(rows[0].Length, rows.Length);
            for (int row = 0; row < rows.Length; row++)
                for (int x = 0; x < board.Width; x++)
                    board.SetTile(new GridPosition(x, board.Height - 1 - row), Symbol(rows[row][x]));
            return board;
        }

        private static TileType Symbol(char symbol)
        {
            switch (symbol)
            {
                case 'R': return TileType.Red;
                case 'G': return TileType.Green;
                case 'B': return TileType.Blue;
                case 'Y': return TileType.Yellow;
                case 'P': return TileType.Purple;
                case 'O': return TileType.Orange;
                case 'H': return TileType.HorizontalRocket;
                case 'V': return TileType.VerticalRocket;
                case 'F': return TileType.Propeller;
                case 'T': return TileType.TNT;
                case 'L': return TileType.LightBall;
                default: return TileType.Empty;
            }
        }

        private static TileType[,] Tiles(Board board)
        {
            var tiles = new TileType[board.Width, board.Height];
            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                    tiles[x, y] = board.GetTile(new GridPosition(x, y));
            return tiles;
        }

        private static List<TileType> Sorted(IReadOnlyList<TileType> tiles)
        {
            var list = new List<TileType>(tiles);
            list.Sort();
            return list;
        }
    }
}
