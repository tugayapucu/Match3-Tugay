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
    // Phase 18.6.3b: the Victory Celebration resolution. Watched and skipped runs must both match a Core-only reference
    // of the approved rules (conversions are not clears, at most two activation passes, one shared round budget checked
    // only between rounds), including the next draw of both random streams. Interrupted runs must leave no unregistered
    // tile, copy or effect behind and must not touch a board that has been replaced.
    public class CelebrationResolutionTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private const int CelebrationSalt = 0x0CE1EB8A;
        private const int Moves = 5;
        private const int MaxTicks = 20000;
        private static readonly TileType[] Palette =
            { TileType.Red, TileType.Green, TileType.Blue, TileType.Yellow, TileType.Purple, TileType.Orange };
        private static readonly GridPosition WispCell = new GridPosition(1, 1);
        private static readonly GridPosition NovaCell = new GridPosition(6, 5);

        private readonly List<Object> created = new List<Object>();
        private readonly List<string> sounds = new List<string>();
        private TileView template;
        private int seed = -1;
        private Reference unlimited;

        [SetUp]
        public void SetUp()
        {
            template = TestTiles.CreateTemplate("CelebrationTestTile");
            // Tile.prefab has a collider; the template gets one so every check below also counts colliders.
            template.gameObject.AddComponent<BoxCollider2D>();
            created.Add(template.gameObject);
            sounds.Clear();
            if (seed < 0)
            {
                FindSeed();
            }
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
        public IEnumerator Watched_MatchesTheCoreReference_AndLeavesEveryViewRegistered()
        {
            var session = CreateSession(withVisuals: true);
            var run = session.Runner.StartCelebration(session.Plan);

            int frames = 0;
            while (run.Tick())
            {
                Assert.That(++frames, Is.LessThan(MaxTicks));
                yield return null;
            }

            Assert.That(run.State, Is.EqualTo(CelebrationRun.RunState.Completed));
            Assert.That(run.ActivationPasses, Is.EqualTo(2), "The fixture is chosen so a sweep pass runs.");
            AssertMatchesReference(session, run, unlimited);
            yield return null;
            AssertViewsMatchBoard(session);
        }

        [UnityTest]
        public IEnumerator Skip_AtAnyStep_ReachesTheReferenceResult_WithNoEffectLeft()
        {
            yield return null;
            int total = CountWatchedSteps();
            int stride = Math.Max(1, (total + 299) / 300);
            var phases = new HashSet<string>();
            for (int skipAt = 0; skipAt <= total; skipAt += stride)
            {
                var session = CreateSession(withVisuals: true);
                var run = session.Runner.StartCelebration(session.Plan);
                for (int i = 0; i < skipAt && run.Tick(); i++)
                {
                }

                string phase = Phase(session, run);
                phases.Add(phase);
                // Frame lengths differ, so a late step can land after the run has already ended: Skip then does nothing.
                bool skippedWhileRunning = run.State == CelebrationRun.RunState.Running;
                run.Skip();
                if (skippedWhileRunning)
                {
                    Assert.That(session.Visuals.ActivePulseCount + session.Visuals.ActiveArcCount
                        + session.Visuals.VisibleFlyerCount + session.Visuals.ParticleCount, Is.Zero,
                        $"Skip at step {skipAt} ({phase}) must stop every effect at once.");
                }

                if (skippedWhileRunning)
                {
                    Assert.That(run.Tick(), Is.False, $"Skip at step {skipAt} ({phase}) completes on the first Tick.");
                }
                else
                {
                    TickToEnd(run);
                }

                Assert.That(run.State, Is.EqualTo(CelebrationRun.RunState.Completed), $"Skip at step {skipAt}");
                AssertMatchesReference(session, run, unlimited, $"Skip at step {skipAt}: ");
                if (skippedWhileRunning)
                {
                    Assert.That(session.Visuals.ActivePulseCount + session.Visuals.ActiveArcCount
                        + session.Visuals.VisibleFlyerCount + session.Visuals.ParticleCount, Is.Zero,
                        $"Skip at step {skipAt} ({phase}): no effect may start after the skip.");
                }
                AssertViewsMatchBoard(session);
                Object.Destroy(session.View.gameObject);
                yield return null;
            }

            Assert.That(phases, Is.SupersetOf(new[] { "conversion", "wisp flight", "clearing", "falling", "refill", "second pass" }),
                "The sweep must skip during every phase; seen: " + string.Join(", ", phases));
        }

        [UnityTest]
        public IEnumerator Budget_IsSharedByBothPasses_AndStopsOnlyBetweenRounds()
        {
            yield return null;
            int firstPass = unlimited.FirstPassRounds;
            var budgets = new SortedSet<int> { 0, 1, firstPass - 1, firstPass, firstPass + 1, unlimited.Rounds };
            foreach (int budget in budgets)
            {
                var expected = RunReference(budget);
                foreach (bool skip in new[] { false, true })
                {
                    var session = CreateSession(withVisuals: false);
                    var run = session.Runner.StartCelebration(session.Plan, budget);
                    string context = $"Budget {budget}, {(skip ? "skipped" : "watched")}: ";
                    if (skip)
                    {
                        run.Skip();
                        Assert.That(run.Tick(), Is.False, context + "a skipped run completes on its first Tick.");
                    }
                    else
                    {
                        TickToEnd(run);
                    }

                    Assert.That(run.State, Is.EqualTo(CelebrationRun.RunState.Completed), context);
                    AssertMatchesReference(session, run, expected, context);
                    Assert.That(CountEmpty(session.Board), Is.Zero, context + "the budget never stops inside a round.");
                    AssertViewsMatchBoard(session);
                    Object.Destroy(session.View.gameObject);
                }

                if (budget < unlimited.Rounds)
                {
                    Assert.That(expected.Exhausted, Is.True, $"Budget {budget} must run out before the celebration ends.");
                }

                yield return null;
            }

            var none = RunReference(0);
            Assert.That(none.Passes, Is.Zero);
            Assert.That(none.Cleared, Is.Empty, "Converting moves into Beams clears nothing by itself.");
            var onlyFirst = RunReference(firstPass);
            Assert.That(onlyFirst.Passes, Is.EqualTo(1), "A first pass that uses the whole budget starts no second pass.");
        }

        [UnityTest]
        public IEnumerator Completion_HappensOnce_AndLaterCallsChangeNothing()
        {
            yield return null;
            var session = CreateSession(withVisuals: false);
            var run = session.Runner.StartCelebration(session.Plan);
            run.Skip();
            TickToEnd(run);
            var result = run.Cleared;
            var board = Snapshot(session.Board);

            Assert.That(run.Tick(), Is.False);
            run.Skip();
            run.Cancel();

            Assert.That(run.State, Is.EqualTo(CelebrationRun.RunState.Completed));
            Assert.That(run.Cleared, Is.SameAs(result));
            Assert.That(Snapshot(session.Board), Is.EqualTo(board));
        }

        [UnityTest]
        public IEnumerator Cancel_DuringRefill_DestroysPendingViews_AndLeavesAUsableBoard()
        {
            yield return null;
            var session = CreateSession(withVisuals: true);
            var run = session.Runner.StartCelebration(session.Plan);
            int ticks = 0;
            while (session.View.PendingObjectCount == 0)
            {
                Assert.That(run.Tick(), Is.True, "The run must reach a refill.");
                Assert.That(++ticks, Is.LessThan(MaxTicks));
            }

            run.Cancel();

            Assert.That(run.State, Is.EqualTo(CelebrationRun.RunState.Cancelled));
            Assert.That(run.Cleared, Is.Null, "A cancelled run reports no result.");
            Assert.That(session.View.PendingObjectCount, Is.Zero);
            Assert.That(session.View.SkipAnimations, Is.False);
            Assert.That(CountEmpty(session.Board), Is.Zero, "Refill had already filled the Board.");
            yield return null;
            AssertViewsMatchBoard(session, settled: true);

            // The same runner and view still work: a new celebration on this board, then a new level.
            var again = session.Runner.StartCelebration(VictoryCelebration.PlanConversions(session.Board, 0, new System.Random(1)));
            again.Skip();
            TickToEnd(again);
            Assert.That(again.State, Is.EqualTo(CelebrationRun.RunState.Completed));
            var next = BoardGenerator.GeneratePlayable(8, 8, Palette, seed + 1);
            session.View.Render(next);
            yield return null;
            AssertViewsMatchBoard(session.View, next, settled: true);
        }

        [UnityTest]
        public IEnumerator AnimateRefill_InterruptedAfterSpawning_RegistersNothing_AndRenderRecoversExactly()
        {
            yield return null;
            var session = CreateSession(withVisuals: false);
            var board = session.Board;
            var holes = new[] { new GridPosition(2, 7), new GridPosition(5, 7), new GridPosition(5, 6) };
            session.View.RemoveViews(holes);
            BoardResolution.ClearCells(board, holes);
            var spawns = BoardResolution.Refill(board, Palette, new System.Random(4));

            // Disposed right after spawning, before registration: its own views are destroyed at once.
            var disposed = session.View.AnimateRefill(spawns, 0.2f);
            Assert.That(disposed.MoveNext(), Is.True);
            Assert.That(session.View.PendingObjectCount, Is.EqualTo(spawns.Count));
            ((IDisposable)disposed).Dispose();
            Assert.That(session.View.PendingObjectCount, Is.Zero);
            foreach (TileSpawn spawn in spawns)
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => session.View.GetTileView(spawn.Position));
            }

            // Abandoned without Dispose (as a stopped coroutine is): the next Render destroys them.
            var abandoned = session.View.AnimateRefill(spawns, 0.2f);
            Assert.That(abandoned.MoveNext(), Is.True);
            Assert.That(session.View.PendingObjectCount, Is.EqualTo(spawns.Count));
            session.View.Render(board);
            Assert.That(session.View.PendingObjectCount, Is.Zero);
            yield return null;
            AssertViewsMatchBoard(session, settled: true);
        }

        [UnityTest]
        public IEnumerator Failure_IsReported_AndTheBoardIsRedrawn()
        {
            yield return null;
            var session = CreateSession(withVisuals: true);
            var run = session.Runner.StartCelebration(session.Plan);
            Assert.That(run.Tick(), Is.True, "The first conversion is shown.");
            // Fault injection: every registered view disappears behind the run's back.
            foreach (var view in new List<TileView>(Registered(session.View).Values))
            {
                Object.DestroyImmediate(view.gameObject);
            }

            // The fault surfaces at the next conversion, after the short gap between conversions; ticking then stops.
            int ticks = 0;
            while (run.Tick())
            {
                Assert.That(++ticks, Is.LessThan(MaxTicks), "The run must stop at the fault.");
            }

            Assert.That(run.State, Is.EqualTo(CelebrationRun.RunState.Failed));
            Assert.That(run.Failure, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(run.Cleared, Is.Null, "A failure is never reported as a result.");
            Assert.That(session.View.SkipAnimations, Is.False);
            Assert.That(session.View.PendingObjectCount, Is.Zero);
            yield return null;
            AssertViewsMatchBoard(session, settled: true);
        }

        [UnityTest]
        public IEnumerator ReplacedBoard_StopsTheRun_WithoutTouchingTheNewViews()
        {
            yield return null;
            var session = CreateSession(withVisuals: false);
            var run = session.Runner.StartCelebration(session.Plan);
            int ticks = 0;
            // Without pooled visuals the Wisp's copy is a pending object of the view.
            while (session.View.transform.Find("WispFlight") == null)
            {
                Assert.That(run.Tick(), Is.True, "The run must reach the Wisp's flight.");
                Assert.That(++ticks, Is.LessThan(MaxTicks));
            }

            var next = BoardGenerator.GeneratePlayable(8, 8, Palette, seed + 2);
            session.View.Render(next);
            Assert.That(run.Tick(), Is.False);

            Assert.That(run.State, Is.EqualTo(CelebrationRun.RunState.Cancelled));
            Assert.That(session.View.PendingObjectCount, Is.Zero);
            yield return null;
            Assert.That(session.View.transform.Find("WispFlight"), Is.Null, "The old copy went with the old board.");
            AssertViewsMatchBoard(session.View, next, settled: true);
        }

        [UnityTest]
        public IEnumerator Skip_StopsLaterSounds_AndNormalMovesAnimateAgainAfterwards()
        {
            var session = CreateSession(withVisuals: true, withSound: true);
            var run = session.Runner.StartCelebration(session.Plan);
            int frames = 0;
            while (session.Visuals.VisibleFlyerCount == 0)
            {
                Assert.That(run.Tick(), Is.True, "The run must reach the Wisp's flight.");
                Assert.That(++frames, Is.LessThan(MaxTicks));
                yield return null;
            }

            Assert.That(sounds, Is.Not.Empty, "The watched part plays sounds.");
            int before = sounds.Count;
            run.Skip();
            while (run.Tick())
            {
                yield return null;
            }

            Assert.That(run.State, Is.EqualTo(CelebrationRun.RunState.Completed));
            Assert.That(sounds.Count, Is.EqualTo(before), "No sound may start after the skip: " + string.Join(", ", sounds));
            Assert.That(session.View.SkipAnimations, Is.False, "The final redraw restores normal animation.");

            // A normal cascade on the same view animates over frames again.
            var board = session.Board;
            for (int x = 0; x < 3; x++)
            {
                board.SetTile(new GridPosition(x, 0), TileType.Red);
            }

            session.View.Render(board);
            ResolutionResult result = null;
            var cascade = session.Runner.ResolveUntilStable(r => result = r);
            int steps = 0;
            while (cascade.MoveNext())
            {
                steps++;
                yield return cascade.Current;
            }

            Assert.That(result, Is.Not.Null);
            Assert.That(steps, Is.GreaterThan(0), "Animations take frames again.");
        }

        [UnityTest]
        public IEnumerator SkippedRun_FinalRedrawFailure_PublishesNoResult_AndClearsTheSkipFlag()
        {
            yield return null;
            var session = CreateSession(withVisuals: false);
            var run = session.Runner.StartCelebration(session.Plan);
            run.Skip();
            // After a skip only the final redraw needs the tile prefab, so removing it fails exactly that step.
            var prefab = typeof(BoardView).GetField("tilePrefab", Fields);
            prefab.SetValue(session.View, null);

            Assert.That(run.Tick(), Is.False);

            Assert.That(run.State, Is.EqualTo(CelebrationRun.RunState.Failed));
            Assert.That(run.Failure, Is.InstanceOf<InvalidOperationException>());
            Assert.That(run.Cleared, Is.Null, "A failed redraw publishes no scoring result.");
            Assert.That(session.View.SkipAnimations, Is.False, "The skip flag is cleared even though Render failed early.");
            prefab.SetValue(session.View, template);
            session.View.Render(session.Board);
            yield return null;
            AssertViewsMatchBoard(session, settled: true);
        }

        [UnityTest]
        public IEnumerator ViewInitializationFailure_LeavesNoOrphan_AndRecoveryRestoresOneViewPerCell()
        {
            yield return null;
            foreach (bool duringRefill in new[] { false, true })
            {
                string context = duringRefill ? "Refill: " : "Conversion: ";
                // Without these sprites, TileView.Initialize throws for those types: Beams for a conversion, colours for a refill.
                string[] fields = duringRefill
                    ? new[] { "redSprite", "greenSprite", "blueSprite", "yellowSprite", "purpleSprite", "orangeSprite" }
                    : new[] { "horizontalRocketSprite", "verticalRocketSprite" };

                // Directly: the failing call destroys the view it had just created, so nothing is pending or orphaned.
                var direct = CreateSession(withVisuals: false);
                var cell = new GridPosition(2, 7);
                Assert.That(TileRules.IsNormalMatchItem(direct.Board.GetTile(cell)), Is.True);
                direct.View.RemoveViews(new[] { cell });
                BoardResolution.ClearCells(direct.Board, new[] { cell });
                var saved = RemoveSprites(fields);
                if (duringRefill)
                {
                    var refill = direct.View.AnimateRefill(BoardResolution.Refill(direct.Board, Palette, new System.Random(6)), 0.2f);
                    Assert.Throws<InvalidOperationException>(() => refill.MoveNext(), context + "initialization fails");
                }
                else
                {
                    var beam = new[] { new TileSpawn(cell, TileType.HorizontalRocket) };
                    BoardResolution.PlaceSpecials(direct.Board, beam);
                    Assert.Throws<InvalidOperationException>(() => direct.View.PlaceSpecialViews(beam), context + "initialization fails");
                }

                RestoreSprites(saved);
                Assert.That(direct.View.PendingObjectCount, Is.Zero, context + "pending");
                yield return null;
                Assert.That(direct.View.GetComponentsInChildren<TileView>(true).Length, Is.EqualTo(Registered(direct.View).Count),
                    context + "every tile view in the hierarchy is registered");
                Object.Destroy(direct.View.gameObject);

                // In a run: it fails, reports no result, and one Render afterwards restores exactly one view per cell.
                var session = CreateSession(withVisuals: false);
                var run = session.Runner.StartCelebration(session.Plan);
                saved = RemoveSprites(fields);
                TickToEnd(run);
                RestoreSprites(saved);

                Assert.That(run.State, Is.EqualTo(CelebrationRun.RunState.Failed), context + "state");
                Assert.That(run.Failure, Is.InstanceOf<InvalidOperationException>(), context + "failure");
                Assert.That(run.Cleared, Is.Null, context + "no result");
                Assert.That(session.View.SkipAnimations, Is.False, context + "skip flag");
                session.View.Render(session.Board);
                yield return null;
                AssertViewsMatchBoard(session, settled: true);
                Object.Destroy(session.View.gameObject);
                yield return null;
            }
        }

        // ---- Fixture ----

        private Dictionary<string, object> RemoveSprites(string[] fields)
        {
            var saved = new Dictionary<string, object>();
            foreach (string field in fields)
            {
                var info = typeof(TileView).GetField(field, Fields);
                saved[field] = info.GetValue(template);
                info.SetValue(template, null);
            }

            return saved;
        }

        private void RestoreSprites(Dictionary<string, object> saved)
        {
            foreach (var pair in saved)
            {
                typeof(TileView).GetField(pair.Key, Fields).SetValue(template, pair.Value);
            }
        }

        private sealed class Session
        {
            public Board Board;
            public BoardView View;
            public SpecialEffectVisuals Visuals;
            public System.Random Refill;
            public System.Random Targeting;
            public BoardResolutionRunner Runner;
            public CelebrationConversionPlan Plan;
        }

        private sealed class Reference
        {
            public TileType[,] Board;
            public List<TileType> Cleared;
            public int Passes;
            public int Rounds;
            public int FirstPassRounds;
            public bool Exhausted;
            public int NextRefill;
            public int NextTargeting;
        }

        private static Board OpeningBoard(int boardSeed)
        {
            var board = BoardGenerator.GeneratePlayable(8, 8, Palette, boardSeed);
            board.SetTile(WispCell, TileType.Propeller);
            board.SetTile(NovaCell, TileType.TNT);
            return board;
        }

        private static CelebrationConversionPlan PlanFor(Board board, int boardSeed)
        {
            return VictoryCelebration.PlanConversions(board, Moves, new System.Random(unchecked(boardSeed ^ CelebrationSalt)));
        }

        // The first seed whose celebration runs both passes, needs several first-pass rounds and some second-pass rounds,
        // so every budget case and every skip phase exists. Deterministic: same seed on every run.
        private void FindSeed()
        {
            for (int candidate = 1; candidate < 500; candidate++)
            {
                seed = candidate;
                var reference = RunReference(int.MaxValue);
                if (reference.Passes == 2 && reference.FirstPassRounds >= 2 && reference.Rounds > reference.FirstPassRounds
                    && reference.Rounds < VictoryCelebration.MaxResolutionRounds)
                {
                    unlimited = reference;
                    return;
                }
            }

            Assert.Fail("No fixture seed found.");
        }

        private Session CreateSession(bool withVisuals, bool withSound = false)
        {
            var go = new GameObject("CelebrationTestBoard");
            created.Add(go);
            var view = go.AddComponent<BoardView>();
            typeof(BoardView).GetField("tilePrefab", Fields).SetValue(view, template);
            SpecialEffectVisuals visuals = null;
            if (withVisuals)
            {
                visuals = go.AddComponent<SpecialEffectVisuals>();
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
            }

            var board = OpeningBoard(seed);
            var session = new Session
            {
                Board = board,
                View = view,
                Visuals = visuals,
                Refill = new System.Random(seed),
                Targeting = new System.Random(unchecked(seed ^ 0x5EED1234)),
                Plan = PlanFor(board, seed)
            };
            session.Runner = new BoardResolutionRunner(board, view, Palette, session.Refill, 0.15f, 0.15f, session.Targeting,
                withSound ? CreateSound() : null);
            view.Render(board);
            return session;
        }

        // A real GameSoundEffects whose playback is recorded instead of played.
        private GameSoundEffects CreateSound()
        {
            var root = new GameObject("CelebrationTestSound");
            root.SetActive(false);
            created.Add(root);
            var effects = root.AddComponent<GameSoundEffects>();
            void Assign(string field, object value) => typeof(GameSoundEffects).GetField(field, Fields).SetValue(effects, value);
            Assign("specialSource", root.AddComponent<AudioSource>());
            Assign("sharedSource", root.AddComponent<AudioSource>());
            Assign("preference", new SoundPreference("Match3.Tests.Celebration." + Guid.NewGuid().ToString("N")));
            Assign("playbackOverride", (Action<AudioSource, AudioClip>)((source, clip) =>
            {
                if (clip != null) sounds.Add(clip.name);
            }));
            foreach (string field in new[]
            {
                "beam", "wisp", "nova", "spectrumCore", "select", "swap", "rollback", "clear",
                "cascade1", "cascade2", "cascade3", "cascade4", "create", "button", "victory", "defeat"
            })
            {
                var clip = AudioClip.Create(field, 480, 1, 48000, false);
                created.Add(clip);
                Assign(field, clip);
            }

            root.SetActive(true);
            return effects;
        }

        // ---- Core-only reference of the approved celebration rules ----

        private Reference RunReference(int budget)
        {
            var board = OpeningBoard(seed);
            var plan = PlanFor(board, seed);
            var refill = new System.Random(seed);
            var targeting = new System.Random(unchecked(seed ^ 0x5EED1234));
            var converted = new List<GridPosition>();
            foreach (TileSpawn conversion in plan.Conversions) converted.Add(conversion.Position);
            BoardResolution.ClearCells(board, converted);
            BoardResolution.PlaceSpecials(board, plan.Conversions);

            var reference = new Reference { Cleared = new List<TileType>() };
            while (reference.Passes < VictoryCelebration.MaxActivationPasses)
            {
                var activations = VictoryCelebration.SpecialActivations(board);
                if (activations.Count == 0) break;
                if (reference.Rounds == budget)
                {
                    reference.Exhausted = true;
                    break;
                }

                reference.Passes++;
                bool firstScan = true;
                while (true)
                {
                    bool removedByEffects = false;
                    if (firstScan)
                    {
                        var effects = SpecialEffects.Plan(board, activations, targeting);
                        AddNormal(reference.Cleared, BoardResolution.ClearCells(board, effects.RemovedPositions));
                        removedByEffects = effects.RemovedPositions.Count > 0;
                    }

                    var analysis = MatchFinder.Analyze(board);
                    var creations = SpecialCreationRules.FindCreations(analysis, null, null);
                    firstScan = false;
                    if (analysis.MatchedPositions.Count == 0 && !removedByEffects) break;
                    if (!removedByEffects && reference.Rounds == budget)
                    {
                        reference.Exhausted = true;
                        break;
                    }

                    AddNormal(reference.Cleared, BoardResolution.ClearCells(board, analysis.MatchedPositions));
                    BoardResolution.PlaceSpecials(board, creations);
                    BoardResolution.ApplyGravity(board);
                    BoardResolution.Refill(board, Palette, refill);
                    reference.Rounds++;
                }

                if (reference.Passes == 1) reference.FirstPassRounds = reference.Rounds;
                if (reference.Exhausted) break;
            }

            reference.Board = Snapshot(board);
            reference.Cleared.Sort();
            reference.NextRefill = refill.Next();
            reference.NextTargeting = targeting.Next();
            return reference;
        }

        private static void AddNormal(List<TileType> cleared, IReadOnlyList<TileType> removed)
        {
            foreach (TileType type in removed)
            {
                if (TileRules.IsNormalMatchItem(type)) cleared.Add(type);
            }
        }

        // ---- Driving and checks ----

        private static void TickToEnd(CelebrationRun run)
        {
            int ticks = 0;
            while (run.Tick())
            {
                Assert.That(++ticks, Is.LessThan(MaxTicks), "The run must end.");
            }
        }

        // Steps of an unskipped run within this frame (each Tick is one animation step of this frame's deltaTime).
        private int CountWatchedSteps()
        {
            Assert.That(Time.deltaTime, Is.GreaterThan(0f));
            var session = CreateSession(withVisuals: true);
            var run = session.Runner.StartCelebration(session.Plan);
            int steps = 0;
            while (run.Tick())
            {
                Assert.That(++steps, Is.LessThan(MaxTicks));
            }

            Object.Destroy(session.View.gameObject);
            return steps;
        }

        private static string Phase(Session session, CelebrationRun run)
        {
            if (run.State != CelebrationRun.RunState.Running) return "done";
            if (run.ActivationPasses == 0) return "conversion";
            if (run.ActivationPasses == 2) return "second pass";
            if (session.Visuals.VisibleFlyerCount > 0) return "wisp flight";
            if (session.View.PendingObjectCount > 0) return "refill";
            foreach (var pair in Registered(session.View))
            {
                if (pair.Value == null) continue;
                if (pair.Value.GetComponent<SpriteRenderer>().color.a < 1f) return "clearing";
            }

            foreach (var pair in Registered(session.View))
            {
                if (pair.Value == null) continue;
                if ((pair.Value.transform.position - session.View.GetCellWorldPosition(pair.Key)).sqrMagnitude > 1e-6f)
                    return "falling";
            }

            return "other";
        }

        private static void AssertMatchesReference(Session session, CelebrationRun run, Reference expected, string context = "")
        {
            Assert.That(Snapshot(session.Board), Is.EqualTo(expected.Board), context + "final board");
            var cleared = new List<TileType>(run.Cleared.ClearedTiles);
            cleared.Sort();
            Assert.That(cleared, Is.EqualTo(expected.Cleared), context + "cleared tiles");
            Assert.That(run.ActivationPasses, Is.EqualTo(expected.Passes), context + "passes");
            Assert.That(run.RoundsCompleted, Is.EqualTo(expected.Rounds), context + "rounds");
            Assert.That(run.BudgetExhausted, Is.EqualTo(expected.Exhausted), context + "exhausted");
            Assert.That(session.Refill.Next(), Is.EqualTo(expected.NextRefill), context + "refill stream");
            Assert.That(session.Targeting.Next(), Is.EqualTo(expected.NextTargeting), context + "targeting stream");
        }

        private static void AssertViewsMatchBoard(Session session, bool settled = false)
        {
            AssertViewsMatchBoard(session.View, session.Board, settled);
        }

        // Exactly one active, registered, collider-carrying view per occupied cell, at rest on its cell; nothing pending.
        // `settled`: a frame has passed, so destroyed objects are gone and every TileView in the hierarchy is counted.
        private static void AssertViewsMatchBoard(BoardView view, Board board, bool settled)
        {
            Assert.That(view.PendingObjectCount, Is.Zero, "pending objects");
            Assert.That(view.SkipAnimations, Is.False, "skip flag");
            int cells = board.Width * board.Height;
            Assert.That(view.GetComponentsInChildren<TileView>(false).Length, Is.EqualTo(cells), "active tile views");
            Assert.That(view.GetComponentsInChildren<BoxCollider2D>(false).Length, Is.EqualTo(cells), "active colliders");
            if (settled)
            {
                Assert.That(view.GetComponentsInChildren<TileView>(true).Length, Is.EqualTo(cells), "all tile views");
            }

            var registered = Registered(view);
            Assert.That(registered.Count, Is.EqualTo(cells), "registered views");
            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                {
                    var cell = new GridPosition(x, y);
                    var tile = view.GetTileView(cell);
                    Assert.That(tile.Type, Is.EqualTo(board.GetTile(cell)), $"view type at {cell}");
                    Assert.That((tile.transform.position - view.GetCellWorldPosition(cell)).sqrMagnitude, Is.LessThan(1e-6f),
                        $"view position at {cell}");
                    Assert.That(tile.gameObject.activeInHierarchy, Is.True, $"view active at {cell}");
                }
        }

        private static Dictionary<GridPosition, TileView> Registered(BoardView view)
        {
            return (Dictionary<GridPosition, TileView>)typeof(BoardView).GetField("tileViews", Fields).GetValue(view);
        }

        private static int CountEmpty(Board board)
        {
            int empty = 0;
            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                    if (board.GetTile(new GridPosition(x, y)) == TileType.Empty) empty++;
            return empty;
        }

        private static TileType[,] Snapshot(Board board)
        {
            var tiles = new TileType[board.Width, board.Height];
            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                    tiles[x, y] = board.GetTile(new GridPosition(x, y));
            return tiles;
        }
    }
}
