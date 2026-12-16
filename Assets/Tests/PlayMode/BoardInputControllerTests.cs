using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Match3.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Match3.Presentation.Tests
{
    public partial class BoardInputControllerTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        // Short but non-zero, so every resolution stage lasts at least one observable frame.
        private const float ResolutionDuration = 0.05f;
        // Palette indices for ScriptedRandom: R=0 G=1 B=2 Y=3 P=4 O=5.
        private static readonly TileType[] Palette =
        {
            TileType.Red, TileType.Green, TileType.Blue,
            TileType.Yellow, TileType.Purple, TileType.Orange
        };

        private GameObject boardObject;
        private GameObject tileTemplate;
        private GameObject cameraObject;
        private GameObject foreignObject;
        private Board board;
        private BoardView boardView;
        private BoardInputController controller;
        private Camera inputCamera;
        // Every result the controller reported, in order: one per finished valid move.
        private List<ResolutionResult> reportedResults;
        // What the controller calls after a valid move; level tests switch it to ApplyToLevel via UseLevel.
        private Action<ResolutionResult> onValidMoveResolved;
        private LevelProgress level;
        // Every busy notification in order: "busy", "free", or "free-early" if the controller was not yet settled.
        private List<string> busyChanges;
        private InputTestFixture touchInput;
        private AudioCueProbe audio;

        [SetUp]
        public void SetUp()
        {
            var template = TestTiles.CreateTemplate("InputTestTileTemplate");
            tileTemplate = template.gameObject;
            // Sprite-free test tiles need an explicit size; Unity otherwise autosizes this collider to zero.
            tileTemplate.AddComponent<BoxCollider2D>().size = Vector2.one;

            // Keep test colliders away from any objects in the project's scene.
            boardObject = new GameObject("InputTestBoard");
            boardObject.transform.position = new Vector3(100f, 100f, 0f);
            boardView = boardObject.AddComponent<BoardView>();
            typeof(BoardView).GetField("tilePrefab", Fields).SetValue(boardView, template);
            typeof(BoardView).GetField("tileSpacing", Fields).SetValue(boardView, 1.5f);

            cameraObject = new GameObject("InputTestCamera");
            cameraObject.transform.position = new Vector3(101f, 101f, -10f);
            inputCamera = cameraObject.AddComponent<Camera>();
            inputCamera.orthographic = true;
            inputCamera.orthographicSize = 4f;

            board = new Board(3, 3);
            var types = new[]
            {
                TileType.Red, TileType.Green, TileType.Blue,
                TileType.Yellow, TileType.Purple, TileType.Orange
            };
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    board.SetTile(new GridPosition(x, y), types[(x + y * board.Width) % types.Length]);
                }
            }

            boardView.Render(board);
            reportedResults = new List<ResolutionResult>();
            busyChanges = new List<string>();
            onValidMoveResolved = reportedResults.Add;
            level = null;
            controller = boardObject.AddComponent<BoardInputController>();
            controller.Initialize(board, boardView, inputCamera, CreateRunner(new System.Random(1)), onValidMoveResolved, RecordBusy);
            Physics2D.SyncTransforms();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            audio?.Dispose();
            audio = null;
            Object.Destroy(boardObject);
            Object.Destroy(tileTemplate);
            Object.Destroy(cameraObject);
            if (foreignObject != null)
            {
                Object.Destroy(foreignObject);
            }

            yield return null;
            touchInput?.TearDown();
            touchInput = null;
        }

        [Test]
        public void HandlePointerDown_FirstClick_PicksTransformedTileWithoutChangingBoard()
        {
            boardObject.transform.rotation = Quaternion.Euler(0f, 0f, 15f);
            boardObject.transform.localScale = new Vector3(1.2f, 0.8f, 1f);
            var position = new GridPosition(1, 1);
            var before = ReadTiles();

            Click(position);

            Assert.That(controller.SelectedPosition, Is.EqualTo(position));
            Assert.That(controller.IsInputLocked, Is.False);
            Assert.That(ReadTiles(), Is.EqualTo(before));
        }

        [TestCase(1, 1)]
        [TestCase(2, 0)]
        [TestCase(0, 2)]
        public void HandlePointerDown_NonAdjacentSecondSelection_KeepsFirstSelectionAndBoard(int x, int y)
        {
            ObservePlayback();
            var first = new GridPosition(0, 0);
            var before = ReadTiles();
            Click(first);

            Click(new GridPosition(x, y));

            Assert.That(controller.SelectedPosition, Is.EqualTo(first));
            Assert.That(controller.IsInputLocked, Is.False);
            Assert.That(ReadTiles(), Is.EqualTo(before));
            AssertViewsMatchBoard();
            Assert.That(busyChanges, Is.Empty, "A rejected click is not a move.");
            Assert.That(audio.Commands, Is.EqualTo(new[] { "select" }));
        }

        [Test]
        public void HandlePointerDown_OutsideBoard_LeavesSelectionIntact()
        {
            var first = new GridPosition(0, 0);
            Click(first);

            Vector2 outside = inputCamera.WorldToScreenPoint(new Vector3(110f, 110f, 0f));
            controller.HandlePointerDown(outside);
            controller.HandlePointerUp(outside);

            Assert.That(controller.SelectedPosition, Is.EqualTo(first));
            Assert.That(controller.IsInputLocked, Is.False);
        }

        [Test]
        public void HandlePointerDown_EmptyCell_IsIgnored()
        {
            var empty = new GridPosition(1, 0);
            board.SetTile(empty, TileType.Empty);
            boardView.GetTileView(empty).SetTileType(TileType.Empty);

            Click(empty);
            Assert.That(controller.SelectedPosition, Is.Null);

            var first = new GridPosition(0, 0);
            Click(first);
            Click(empty);

            Assert.That(controller.SelectedPosition, Is.EqualTo(first));
            Assert.That(controller.IsInputLocked, Is.False);
            Assert.That(board.GetTile(empty), Is.EqualTo(TileType.Empty));
        }

        [Test]
        public void HandlePointerDown_ForeignTileWithValidAddress_IsIgnored()
        {
            // A fully wired tile that belongs to no BoardView: its address alone must not make it selectable.
            var foreignView = TestTiles.CreateTemplate("ForeignTile");
            foreignObject = foreignView.gameObject;
            foreignObject.transform.position = new Vector3(98f, 100f, 0f);
            foreignView.Initialize(new GridPosition(0, 0), TileType.Red);
            foreignObject.SetActive(true);
            foreignObject.AddComponent<BoxCollider2D>().size = Vector2.one;
            Physics2D.SyncTransforms();

            Vector2 foreign = inputCamera.WorldToScreenPoint(foreignObject.transform.position);
            controller.HandlePointerDown(foreign);
            controller.HandlePointerUp(foreign);

            Assert.That(controller.SelectedPosition, Is.Null);
            Assert.That(controller.IsInputLocked, Is.False);
        }

        [Test]
        public void HandlePointerDown_DisabledOrUninitializedController_IgnoresInput()
        {
            var first = new GridPosition(0, 0);
            var before = ReadTiles();
            Click(first);
            controller.enabled = false;

            Click(new GridPosition(1, 0));
            var uninitialized = boardObject.AddComponent<BoardInputController>();
            uninitialized.HandlePointerDown(ScreenPosition(first));

            Assert.That(controller.SelectedPosition, Is.EqualTo(first));
            Assert.That(uninitialized.SelectedPosition, Is.Null);
            Assert.That(ReadTiles(), Is.EqualTo(before));
        }

        [Test]
        public void Initialize_NullDependency_ThrowsWithoutLosingExistingSelection()
        {
            var first = new GridPosition(0, 0);
            Click(first);

            var runner = CreateRunner(new System.Random(1));
            Action<ResolutionResult> report = reportedResults.Add;
            Action<bool> busy = RecordBusy;
            Assert.Throws<ArgumentNullException>(() => controller.Initialize(null, boardView, inputCamera, runner, report, busy));
            Assert.Throws<ArgumentNullException>(() => controller.Initialize(board, null, inputCamera, runner, report, busy));
            Assert.Throws<ArgumentNullException>(() => controller.Initialize(board, boardView, null, runner, report, busy));
            Assert.Throws<ArgumentNullException>(() => controller.Initialize(board, boardView, inputCamera, null, report, busy));
            Assert.Throws<ArgumentNullException>(() => controller.Initialize(board, boardView, inputCamera, runner, null, busy));
            Assert.Throws<ArgumentNullException>(() => controller.Initialize(board, boardView, inputCamera, runner, report, null));

            Assert.That(controller.SelectedPosition, Is.EqualTo(first));
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void HandlePointerDown_InvalidDuration_ThrowsBeforeChangingBoard(float duration)
        {
            var first = new GridPosition(0, 0);
            var before = ReadTiles();
            Click(first);
            typeof(BoardInputController).GetField("swapDuration", Fields).SetValue(controller, duration);

            Assert.Throws<InvalidOperationException>(() => Click(new GridPosition(1, 0)));

            Assert.That(controller.SelectedPosition, Is.EqualTo(first));
            Assert.That(controller.IsInputLocked, Is.False);
            Assert.That(ReadTiles(), Is.EqualTo(before));
        }

        [UnityTest]
        public IEnumerator HandlePointerDown_HorizontalValidSwap_ResolvesOneRoundThenUnlocks()
        {
            // The swap completes the left column G G G; it is cleared and refilled with B, Y, O (no new match).
            SetBoard(new ScriptedRandom(2, 3, 5),
                "GBY",
                "GPO",
                "RGG");

            // The whole left column clears from the top, so no surviving tile falls.
            yield return VerifyValidMove(new GridPosition(0, 0), new GridPosition(1, 0), 1, false,
                "OBY",
                "YPO",
                "BRG");

            // A new click after completion starts a fresh selection, rather than another swap.
            Click(new GridPosition(0, 0));
            Assert.That(controller.SelectedPosition, Is.EqualTo(new GridPosition(0, 0)));
            Assert.That(controller.IsInputLocked, Is.False);
        }

        [UnityTest]
        public IEnumerator HandlePointerDown_VerticalValidSwap_ResolvesOneRoundThenUnlocks()
        {
            // The swap completes the bottom row G G G; the rows above fall and the top row refills with B, Y, R.
            SetBoard(new ScriptedRandom(2, 3, 0),
                "GBY",
                "GPO",
                "RGG");

            yield return VerifyValidMove(new GridPosition(0, 0), new GridPosition(0, 1), 1, true,
                "BYR",
                "GBY",
                "RPO");
        }

        [UnityTest]
        public IEnumerator Resolve_RefillCreatesAMatch_RunsASecondRoundBeforeUnlocking()
        {
            // Round 1 refills the left column with B B B, which is itself a match; round 2 refills B, Y, O.
            SetBoard(new ScriptedRandom(2, 2, 2, 2, 3, 5),
                "GBY",
                "GPO",
                "RGG");

            yield return VerifyValidMove(new GridPosition(0, 0), new GridPosition(1, 0), 2, false,
                "OBY",
                "YPO",
                "BRG");
        }

        [UnityTest]
        public IEnumerator Resolve_SeveralCascades_AllFinishBeforeUnlocking()
        {
            // Refills B B B, then Y Y Y (both matches), then B, Y, O: three rounds, clicks ignored throughout.
            SetBoard(new ScriptedRandom(2, 2, 2, 3, 3, 3, 2, 3, 5),
                "GBY",
                "GPO",
                "RGG");

            yield return VerifyValidMove(new GridPosition(0, 0), new GridPosition(1, 0), 3, false,
                "OBY",
                "YPO",
                "BRG");
        }

        [UnityTest]
        public IEnumerator HandlePointerDown_SwapWithoutMatch_AnimatesForwardThenRollsBack()
        {
            // The default board has no match after swapping (0,0) and (1,0), so this move is invalid.
            var first = new GridPosition(0, 0);
            var second = new GridPosition(1, 0);
            var original = ReadTiles();
            var swapped = ReadTiles();
            swapped[first.X, first.Y] = original[second.X, second.Y];
            swapped[second.X, second.Y] = original[first.X, first.Y];
            var firstView = boardView.GetTileView(first);
            var secondView = boardView.GetTileView(second);
            Vector3 firstStart = firstView.transform.position;
            Vector3 secondStart = secondView.transform.position;
            Vector2 rapidClick = ScreenPosition(new GridPosition(2, 2));
            Click(first);

            Click(second);

            // The Board changes first, before any movement.
            Assert.That(controller.IsInputLocked, Is.True);
            Assert.That(ReadTiles(), Is.EqualTo(swapped));

            bool sawRollbackPhase = false;
            float deadline = Time.realtimeSinceStartup + 5f;
            while (controller.IsInputLocked)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Rollback did not finish.");

                // Clicks during either animation must not select, swap, or unlock anything.
                controller.HandlePointerDown(rapidClick);
                Assert.That(controller.SelectedPosition, Is.EqualTo(first));

                var tiles = ReadTiles();
                bool isSwapped = AreEqual(tiles, swapped);
                Assert.That(isSwapped || AreEqual(tiles, original), Is.True, "Board must be either swapped or restored.");

                if (!isSwapped)
                {
                    // Restored Board while still locked: the forward animation has finished
                    // (its lookup update happened), and the backward animation is still running.
                    sawRollbackPhase = true;
                    Assert.That(boardView.GetTileView(first), Is.SameAs(secondView));
                }

                yield return null;
            }

            Assert.That(sawRollbackPhase, Is.True, "Input unlocked before the rollback animation ran.");
            Assert.That(controller.SelectedPosition, Is.Null);
            Assert.That(ReadTiles(), Is.EqualTo(original));
            Assert.That(boardView.GetTileView(first), Is.SameAs(firstView));
            Assert.That(boardView.GetTileView(second), Is.SameAs(secondView));
            Assert.That(firstView.Position, Is.EqualTo(first));
            Assert.That(secondView.Position, Is.EqualTo(second));
            Assert.That(firstView.transform.position, Is.EqualTo(firstStart));
            Assert.That(secondView.transform.position, Is.EqualTo(secondStart));
            AssertViewsMatchBoard();
            Assert.That(reportedResults, Is.Empty, "An invalid move is never reported.");
            Assert.That(busyChanges, Is.EqualTo(new[] { "busy", "free" }), "An invalid move is still busy until rolled back.");
        }

        [UnityTest]
        public IEnumerator Update_MouseTap_SelectsOnReleaseAndDoesNotRepeatWhileHeld()
        {
            // Isolated Input System for this test only: no real devices, and input is delivered regardless of
            // Editor/Game view focus. Without it, an unfocused Editor drops the simulated mouse events.
            // TearDown restores the real Input System state, so project settings are never changed.
            var input = new InputTestFixture();
            input.Setup();
            try
            {
                var mouse = InputSystem.AddDevice<Mouse>();
                var first = new GridPosition(0, 0);
                var second = new GridPosition(1, 0);
                var before = ReadTiles();

                SendMouseState(mouse, ScreenPosition(first), 1);
                Assert.That(controller.SelectedPosition, Is.Null);

                SendMouseState(mouse, ScreenPosition(first), 1);
                Assert.That(controller.SelectedPosition, Is.Null);
                Assert.That(controller.IsInputLocked, Is.False);
                Assert.That(ReadTiles(), Is.EqualTo(before));

                SendMouseState(mouse, ScreenPosition(first), 0);
                Assert.That(controller.SelectedPosition, Is.EqualTo(first));
                SendMouseState(mouse, ScreenPosition(second), 1);
                Assert.That(controller.IsInputLocked, Is.False);
                SendMouseState(mouse, ScreenPosition(second), 0);
                Assert.That(controller.IsInputLocked, Is.True);
                Assert.That(board.GetTile(first), Is.EqualTo(before[second.X, second.Y]));
                Assert.That(board.GetTile(second), Is.EqualTo(before[first.X, first.Y]));

                yield return WaitForSwap();

                // One idle poll after unlock: the earlier release must not start a second attempt.
                SendMouseState(mouse, ScreenPosition(second), 0);
                Assert.That(controller.SelectedPosition, Is.Null);
                Assert.That(controller.IsInputLocked, Is.False);
                Assert.That(busyChanges, Is.EqualTo(new[] { "busy", "free" }), "Exactly one attempt for one two-click.");
                Assert.That(reportedResults, Is.Empty, "This swap makes no match, so nothing is reported.");
                Assert.That(ReadTiles(), Is.EqualTo(before), "The invalid swap rolled back.");
                AssertViewsMatchBoard();
            }
            finally
            {
                input.TearDown();
            }
        }

        [Test]
        public void Update_TouchTap_SelectsOnReleaseWithoutChangingBoard()
        {
            ObservePlayback();
            var touchscreen = CreateTouchscreen();
            var first = new GridPosition(0, 0);
            var before = ReadTiles();

            SendTouchState(touchscreen, 1, TouchPhase.Began, first);
            Assert.That(controller.SelectedPosition, Is.Null);

            SendTouchState(touchscreen, 1, TouchPhase.Moved, first);
            SendTouchState(touchscreen, 1, TouchPhase.Stationary, first);
            Assert.That(controller.SelectedPosition, Is.Null);
            Assert.That(audio.Commands, Is.Empty);
            SendTouchState(touchscreen, 1, TouchPhase.Ended, first);

            Assert.That(controller.SelectedPosition, Is.EqualTo(first));
            Assert.That(controller.IsInputLocked, Is.False);
            Assert.That(ReadTiles(), Is.EqualTo(before));
            Assert.That(busyChanges, Is.Empty);
            Assert.That(audio.Commands, Is.EqualTo(new[] { "select" }));
        }

        [UnityTest]
        public IEnumerator Update_TwoTouchTaps_ResolveExactlyOneValidMove()
        {
            var touchscreen = CreateTouchscreen();
            SetBoard(new ScriptedRandom(2, 3, 5), "GBY", "GPO", "RGG");
            var first = new GridPosition(0, 0);
            var second = new GridPosition(1, 0);

            SendTouchState(touchscreen, 1, TouchPhase.Began, first);
            SendTouchState(touchscreen, 1, TouchPhase.Ended, first);
            SendTouchState(touchscreen, 2, TouchPhase.Began, second);
            Assert.That(controller.IsInputLocked, Is.False);
            SendTouchState(touchscreen, 2, TouchPhase.Ended, second);
            Assert.That(controller.IsInputLocked, Is.True);
            yield return WaitForSwap();

            AssertStable();
            Assert.That(ReadTiles(), Is.EqualTo(Tiles("OBY", "YPO", "BRG")));
            Assert.That(reportedResults.Count, Is.EqualTo(1));
            Assert.That(reportedResults[0].ClearedCount, Is.EqualTo(3));
            Assert.That(busyChanges, Is.EqualTo(new[] { "busy", "free" }));

            SendTouchState(touchscreen, 3, TouchPhase.Began, first);
            Assert.That(controller.SelectedPosition, Is.Null);
            SendTouchState(touchscreen, 3, TouchPhase.Ended, first);
            Assert.That(controller.SelectedPosition, Is.EqualTo(first));
            Assert.That(controller.IsInputLocked, Is.False);
        }

        [UnityTest]
        public IEnumerator Update_TouchImmediatelyAfterRefill_PicksLandedTileWithoutTestSync()
        {
            var touchscreen = CreateTouchscreen();
            var cell = new GridPosition(0, 0);
            BoardResolution.ClearCells(board, new[] { cell });
            boardView.RemoveViews(new[] { cell });
            var spawns = BoardResolution.Refill(board, Palette, new ScriptedRandom(2));

            // Complete the real refill routine and tap before any intervening physics step.
            Assert.That(boardView.AnimateRefill(spawns, 0f).MoveNext(), Is.False);
            SendTouchState(touchscreen, 1, TouchPhase.Began, cell);
            SendTouchState(touchscreen, 1, TouchPhase.Ended, cell);

            Assert.That(controller.SelectedPosition, Is.EqualTo(cell));
            Assert.That(controller.IsInputLocked, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Update_TwoTouchTaps_WithoutAMatch_RollBack()
        {
            ObservePlayback();
            var touchscreen = CreateTouchscreen();
            var first = new GridPosition(0, 0);
            var second = new GridPosition(1, 0);
            var before = ReadTiles();
            var beforeViews = SnapshotViews();

            SendTouchState(touchscreen, 1, TouchPhase.Began, first);
            SendTouchState(touchscreen, 1, TouchPhase.Ended, first);
            SendTouchState(touchscreen, 2, TouchPhase.Began, second);
            Assert.That(controller.IsInputLocked, Is.False);
            SendTouchState(touchscreen, 2, TouchPhase.Ended, second);
            Assert.That(controller.IsInputLocked, Is.True);
            yield return WaitForSwap();

            AssertSettled();
            Assert.That(ReadTiles(), Is.EqualTo(before));
            Assert.That(SnapshotViews(), Is.EqualTo(beforeViews));
            Assert.That(reportedResults, Is.Empty);
            Assert.That(busyChanges, Is.EqualTo(new[] { "busy", "free" }));
            Assert.That(audio.Commands, Is.EqualTo(new[] { "select", "swap", "rollback" }));
            Assert.That(audio.Frames[2], Is.GreaterThan(audio.Frames[1]));
        }

        [UnityTest]
        public IEnumerator Update_AdditionalFingers_AreIgnoredUntilAllFingersLift()
        {
            var touchscreen = CreateTouchscreen();
            var first = new GridPosition(0, 0);
            var second = new GridPosition(1, 0);
            var before = ReadTiles();

            SendTouchState(touchscreen, 1, TouchPhase.Began, first);
            SendTouchState(touchscreen, 2, TouchPhase.Began, second);
            SendTouchState(touchscreen, 1, TouchPhase.Ended, first);
            SendTouchState(touchscreen, 3, TouchPhase.Began, new GridPosition(0, 1));

            Assert.That(controller.SelectedPosition, Is.Null, "Primary release waits for all fingers to lift.");
            Assert.That(controller.IsInputLocked, Is.False);
            Assert.That(ReadTiles(), Is.EqualTo(before));
            Assert.That(busyChanges, Is.Empty);

            SendTouchState(touchscreen, 2, TouchPhase.Ended, second);
            SendTouchState(touchscreen, 3, TouchPhase.Ended, new GridPosition(0, 1));
            Assert.That(controller.SelectedPosition, Is.EqualTo(first));
            SendTouchState(touchscreen, 4, TouchPhase.Began, second);
            Assert.That(controller.IsInputLocked, Is.False);
            SendTouchState(touchscreen, 4, TouchPhase.Ended, second);
            Assert.That(controller.IsInputLocked, Is.True, "A fresh completed tap works once all earlier fingers lifted.");
            yield return WaitForSwap();
            AssertSettled();
        }

        [UnityTest]
        public IEnumerator Update_TouchWhileBusy_IsDiscardedEvenIfHeldAfterUnlock()
        {
            var touchscreen = CreateTouchscreen();
            SetBoard(new ScriptedRandom(2, 3, 5), "GBY", "GPO", "RGG");
            var first = new GridPosition(0, 0);
            var second = new GridPosition(1, 0);
            var ignored = new GridPosition(2, 2);

            SendTouchState(touchscreen, 1, TouchPhase.Began, first);
            SendTouchState(touchscreen, 1, TouchPhase.Ended, first);
            SendTouchState(touchscreen, 2, TouchPhase.Began, second);
            SendTouchState(touchscreen, 2, TouchPhase.Ended, second);
            Assert.That(controller.IsInputLocked, Is.True);
            SendTouchState(touchscreen, 3, TouchPhase.Began, ignored);
            yield return WaitForSwap();

            SendTouchState(touchscreen, 3, TouchPhase.Stationary, ignored);
            Assert.That(controller.SelectedPosition, Is.Null, "A held touch is not a new press after unlocking.");
            Assert.That(reportedResults.Count, Is.EqualTo(1));
            Assert.That(busyChanges, Is.EqualTo(new[] { "busy", "free" }));
            AssertStable();

            SendTouchState(touchscreen, 3, TouchPhase.Ended, ignored);
            SendTouchState(touchscreen, 4, TouchPhase.Began, ignored);
            Assert.That(controller.SelectedPosition, Is.Null);
            SendTouchState(touchscreen, 4, TouchPhase.Ended, ignored);
            Assert.That(controller.SelectedPosition, Is.EqualTo(ignored));
        }

        [UnityTest]
        public IEnumerator Update_TouchAfterWon_IsIgnored()
        {
            yield return VerifyTouchAfterTerminal(TileType.Green, LevelStatus.Won);
        }

        [UnityTest]
        public IEnumerator Update_TouchAfterLost_IsIgnored()
        {
            yield return VerifyTouchAfterTerminal(TileType.Red, LevelStatus.Lost);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Update_SimultaneousMouseAndTouchTaps_UsesOnlyTheCurrentPointer(bool mouseLast)
        {
            var touchscreen = CreateTouchscreen();
            var mouse = InputSystem.AddDevice<Mouse>();
            var touchPosition = new GridPosition(0, 0);
            var mousePosition = new GridPosition(1, 0);
            var touchState = new TouchState
            {
                touchId = 1, phase = TouchPhase.Began, position = ScreenPosition(touchPosition)
            };
            var mouseState = new MouseState { position = ScreenPosition(mousePosition), buttons = 1 };

            // Both devices press in one input update. Processing both would wrongly attempt an adjacent swap.
            if (mouseLast)
            {
                InputSystem.QueueStateEvent(touchscreen, touchState);
                InputSystem.QueueStateEvent(mouse, mouseState);
            }
            else
            {
                InputSystem.QueueStateEvent(mouse, mouseState);
                InputSystem.QueueStateEvent(touchscreen, touchState);
            }
            InputSystem.Update();
            Assert.That(mouse.leftButton.wasPressedThisFrame, Is.True);
            Assert.That(touchscreen.press.wasPressedThisFrame, Is.True);
            typeof(BoardInputController).GetMethod("Update", Fields).Invoke(controller, null);

            Assert.That(controller.SelectedPosition, Is.Null);
            touchState.phase = TouchPhase.Ended;
            mouseState.buttons = 0;
            if (mouseLast)
            {
                InputSystem.QueueStateEvent(touchscreen, touchState);
                InputSystem.QueueStateEvent(mouse, mouseState);
            }
            else
            {
                InputSystem.QueueStateEvent(mouse, mouseState);
                InputSystem.QueueStateEvent(touchscreen, touchState);
            }
            InputSystem.Update();
            typeof(BoardInputController).GetMethod("Update", Fields).Invoke(controller, null);
            Assert.That(controller.SelectedPosition, Is.EqualTo(mouseLast ? mousePosition : touchPosition));
            Assert.That(controller.IsInputLocked, Is.False);
            Assert.That(busyChanges, Is.Empty);
        }

        private IEnumerator VerifyTouchAfterTerminal(TileType goal, LevelStatus expectedStatus)
        {
            var touchscreen = CreateTouchscreen();
            UseLevel(1, goal, 3);
            SetBoard(new ScriptedRandom(2, 3, 5), "GBY", "GPO", "RGG");
            var first = new GridPosition(0, 0);
            var second = new GridPosition(1, 0);
            SendTouchState(touchscreen, 1, TouchPhase.Began, first);
            SendTouchState(touchscreen, 1, TouchPhase.Ended, first);
            SendTouchState(touchscreen, 2, TouchPhase.Began, second);
            SendTouchState(touchscreen, 2, TouchPhase.Ended, second);
            yield return WaitForSwap();

            Assert.That(level.Status, Is.EqualTo(expectedStatus));
            Assert.That(controller.enabled, Is.False);
            var before = ReadTiles();
            SendTouchState(touchscreen, 3, TouchPhase.Began, first);
            SendTouchState(touchscreen, 3, TouchPhase.Ended, first);
            SendTouchState(touchscreen, 4, TouchPhase.Began, second);
            Assert.That(controller.SelectedPosition, Is.Null);
            Assert.That(controller.IsInputLocked, Is.False);
            Assert.That(ReadTiles(), Is.EqualTo(before));
            Assert.That(reportedResults.Count, Is.EqualTo(1));
            AssertViewsMatchBoard();
        }

        [UnityTest]
        public IEnumerator Swap_RepeatedInvalidAttempt_BehavesExactlyLikeTheFirst()
        {
            // Default board: swapping (0,0) and (1,0) creates no match.
            var first = new GridPosition(0, 0);
            var second = new GridPosition(1, 0);
            var originalTiles = ReadTiles();
            var originalViews = SnapshotViews();

            yield return Swap(first, second);
            AssertSettled();
            Assert.That(ReadTiles(), Is.EqualTo(originalTiles));
            Assert.That(SnapshotViews(), Is.EqualTo(originalViews));

            yield return Swap(first, second);
            AssertSettled();
            Assert.That(ReadTiles(), Is.EqualTo(originalTiles));
            Assert.That(SnapshotViews(), Is.EqualTo(originalViews));
        }

        [UnityTest]
        public IEnumerator Swap_InvalidThenValid_RollsBackThenResolves()
        {
            SetBoard(new ScriptedRandom(2, 3, 5),
                "GBY",
                "GPO",
                "RGG");
            var expected = ReadTiles();
            var views = SnapshotViews();

            // Y and O exchange without forming a match: rolled back, and nothing is resolved.
            yield return Swap(new GridPosition(2, 2), new GridPosition(2, 1));
            AssertSettled();
            Assert.That(ReadTiles(), Is.EqualTo(expected));
            Assert.That(SnapshotViews(), Is.EqualTo(views));

            // R and G exchange and complete the left column: resolved, using the restored lookup.
            var red = boardView.GetTileView(new GridPosition(0, 0));
            yield return Swap(new GridPosition(0, 0), new GridPosition(1, 0));
            AssertStable();
            Assert.That(ReadTiles(), Is.EqualTo(Tiles(
                "OBY",
                "YPO",
                "BRG")));
            // The swapped red survived (only the left column was cleared), still the same object.
            Assert.That(boardView.GetTileView(new GridPosition(1, 0)), Is.SameAs(red));
            Assert.That(boardView.GetTileView(new GridPosition(2, 2)), Is.SameAs(views[2, 2]));
        }

        [UnityTest]
        public IEnumerator Swap_ValidThenInvalid_RollsBackToTheResolvedBoard()
        {
            SetBoard(new ScriptedRandom(2, 3, 5),
                "GBY",
                "GPO",
                "RGG");

            yield return Swap(new GridPosition(0, 0), new GridPosition(1, 0));
            AssertStable();
            // The resolved board is the new baseline, not the original layout.
            var afterValid = ReadTiles();
            var viewsAfterValid = SnapshotViews();

            yield return Swap(new GridPosition(2, 2), new GridPosition(2, 1));
            AssertStable();
            Assert.That(ReadTiles(), Is.EqualTo(afterValid));
            Assert.That(SnapshotViews(), Is.EqualTo(viewsAfterValid));
        }

        [UnityTest]
        public IEnumerator Swap_OnlyAnUnrelatedMatchOnTheBoard_RollsBack()
        {
            SetBoard(new System.Random(1),
                "RRR",
                "GBY",
                "PGO");
            var original = ReadTiles();
            var views = SnapshotViews();

            // The top row already matches, but swapping G and O matches nothing involving them.
            // An invalid move must only roll back: the unrelated R R R is not resolved either.
            yield return Swap(new GridPosition(1, 0), new GridPosition(2, 0));

            AssertSettled();
            Assert.That(ReadTiles(), Is.EqualTo(original));
            Assert.That(SnapshotViews(), Is.EqualTo(views));
            Assert.That(reportedResults, Is.Empty, "An invalid move is never reported.");
        }

        [UnityTest]
        public IEnumerator Swap_CreatingAnIntersectionAtASwappedCell_IsResolved()
        {
            // Five Reds count; TNT appears at the selected (1,2), then falls to (1,0).
            SetBoard(new ScriptedRandom(0, 0, 4, 5),
                "GRB",
                "RYR",
                "BRG",
                "PRO");

            yield return VerifyValidMove(new GridPosition(1, 3), new GridPosition(1, 2), 1, true,
                "RPO",
                "GRB",
                "BYG",
                "PTO");
            Assert.That(reportedResults[0].CountOf(TileType.Red), Is.EqualTo(5));
        }

        [UnityTest]
        public IEnumerator Swap_FourLine_UsesSecondSelectionAndReportsOneScoredMove()
        {
            UseLevel(1, TileType.Red, 4);
            SetBoard(new ScriptedRandom(1, 2, 3), "RRRBR");
            var survivingBlue = boardView.GetTileView(new GridPosition(3, 0));

            yield return Swap(new GridPosition(4, 0), new GridPosition(3, 0));

            AssertStable();
            Assert.That(board.GetTile(new GridPosition(3, 0)), Is.EqualTo(TileType.HorizontalRocket));
            Assert.That(boardView.GetTileView(new GridPosition(4, 0)), Is.SameAs(survivingBlue));
            Assert.That(reportedResults.Count, Is.EqualTo(1));
            Assert.That(reportedResults[0].CountOf(TileType.Red), Is.EqualTo(4));
            Assert.That(level.Score, Is.EqualTo(400));
            Assert.That(level.MovesRemaining, Is.Zero);
            Assert.That(level.Status, Is.EqualTo(LevelStatus.Won));
            Assert.That(busyChanges, Is.EqualTo(new[] { "busy", "free" }));
        }

        [UnityTest]
        public IEnumerator Sequence_ValidMoveThenAnotherValidMove_BothResolveFromTheCurrentBoard()
        {
            // Move 1 completes G G G in column 0 (refilled Y, R, O).
            // Move 2, on the resolved board, completes B B B in column 3 (refilled G, Y, P).
            SetBoard(new ScriptedRandom(3, 0, 5, 1, 3, 4),
                "GBYB",
                "GPOB",
                "RGBR");
            var untouched = new[]
            {
                new GridPosition(1, 1), new GridPosition(1, 2), new GridPosition(2, 1), new GridPosition(2, 2)
            };
            var untouchedViews = ViewsAt(untouched);
            var firstRed = boardView.GetTileView(new GridPosition(0, 0));
            var secondRed = boardView.GetTileView(new GridPosition(3, 0));

            yield return VerifyValidMove(new GridPosition(0, 0), new GridPosition(1, 0), 1, false,
                "OBYB",
                "RPOB",
                "YRBR");
            yield return VerifyValidMove(new GridPosition(2, 0), new GridPosition(3, 0), 1, false,
                "OBYP",
                "RPOY",
                "YRRG");

            // Tiles no move cleared are still the same objects; each swapped red survived where it landed.
            Assert.That(ViewsAt(untouched), Is.EqualTo(untouchedViews));
            Assert.That(boardView.GetTileView(new GridPosition(1, 0)), Is.SameAs(firstRed));
            Assert.That(boardView.GetTileView(new GridPosition(2, 0)), Is.SameAs(secondRed));
        }

        [UnityTest]
        public IEnumerator Resolve_SameColourSurvivorsFallTogether_KeepTheirIdentity()
        {
            // Completing Y Y Y on the bottom row makes every column fall one cell, including two reds in column 0.
            SetBoard(new ScriptedRandom(1, 3, 2),
                "RBG",
                "RGP",
                "BYO",
                "YPY");
            var lowerRed = boardView.GetTileView(new GridPosition(0, 2));
            var upperRed = boardView.GetTileView(new GridPosition(0, 3));
            var blue = boardView.GetTileView(new GridPosition(0, 1));
            var orange = boardView.GetTileView(new GridPosition(2, 1));

            yield return VerifyValidMove(new GridPosition(1, 1), new GridPosition(1, 0), 1, true,
                "GYB",
                "RBG",
                "RGP",
                "BPO");

            // Colour cannot tell the reds apart; the move records can. Three columns collapsed at once.
            Assert.That(boardView.GetTileView(new GridPosition(0, 1)), Is.SameAs(lowerRed));
            Assert.That(boardView.GetTileView(new GridPosition(0, 2)), Is.SameAs(upperRed));
            Assert.That(boardView.GetTileView(new GridPosition(0, 0)), Is.SameAs(blue));
            Assert.That(boardView.GetTileView(new GridPosition(2, 0)), Is.SameAs(orange));
        }

        [UnityTest]
        public IEnumerator Resolve_CascadeRoundIsAnIntersection_ResolvesBothRunsThenStabilises()
        {
            // Round 1 clears column 0 and refills it with P P P. That column, plus the P P already in row 1,
            // forms an intersection at (0,1): five Purples count and TNT falls to (0,0).
            SetBoard(new ScriptedRandom(4, 4, 4, 2, 1, 0, 5),
                "GBY",
                "GPP",
                "RGO");

            yield return VerifyValidMove(new GridPosition(0, 0), new GridPosition(1, 0), 2, true,
                "GRO",
                "BBY",
                "TRO");
            Assert.That(reportedResults[0].CountOf(TileType.Purple), Is.EqualTo(5));
        }

        [UnityTest]
        public IEnumerator Resolve_SeveralRealMoves_LeaveNoStaleLookupState()
        {
            // A generated board and a real seeded refill: play every valid move found, several times in a row.
            board = BoardGenerator.Generate(5, 4, new[] { TileType.Red, TileType.Green, TileType.Blue, TileType.Yellow }, 7);
            boardView.Render(board);
            controller.Initialize(board, boardView, inputCamera, CreateRunner(new System.Random(7)), onValidMoveResolved, RecordBusy);
            Physics2D.SyncTransforms();

            int movesPlayed = 0;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                if (!TryFindValidMove(out var first, out var second))
                {
                    break;
                }

                yield return Swap(first, second);
                AssertStable();
                // One view per cell: nothing leaked from earlier rounds, nothing missing.
                Assert.That(boardObject.GetComponentsInChildren<TileView>(true).Length, Is.EqualTo(board.Width * board.Height));
                movesPlayed++;
            }

            Assert.That(movesPlayed, Is.GreaterThanOrEqualTo(3), "Expected several moves on this seeded board.");
        }

        [UnityTest]
        public IEnumerator Level_InvalidSwap_CostsNothing()
        {
            UseLevel(5, TileType.Green, 10);
            SetBoard(new ScriptedRandom(2, 3, 5),
                "GBY",
                "GPO",
                "RGG");

            // Y and O exchange without forming a match: rolled back, so the move is free.
            yield return Swap(new GridPosition(2, 2), new GridPosition(2, 1));

            AssertSettled();
            AssertLevel(5, 0, 0, LevelStatus.Playing);
            Assert.That(reportedResults, Is.Empty);
            Assert.That(controller.enabled, Is.True);
        }

        [UnityTest]
        public IEnumerator Level_ValidOneRoundMove_CostsOneMoveAndScoresTheClearedTiles()
        {
            UseLevel(5, TileType.Green, 10);
            SetBoard(new ScriptedRandom(2, 3, 5),
                "GBY",
                "GPO",
                "RGG");

            // Clears G G G; the refilled B, Y, O count for nothing.
            yield return VerifyValidMove(new GridPosition(0, 0), new GridPosition(1, 0), 1, false,
                "OBY",
                "YPO",
                "BRG");

            AssertLevel(4, 300, 3, LevelStatus.Playing);
            Assert.That(controller.enabled, Is.True);
            // Still Playing: the next click starts a fresh selection.
            Click(new GridPosition(0, 0));
            Assert.That(controller.SelectedPosition, Is.EqualTo(new GridPosition(0, 0)));
        }

        [UnityTest]
        public IEnumerator Level_ValidCascadeMove_CostsOneMoveAndScoresEveryRound()
        {
            UseLevel(5, TileType.Blue, 10);
            // Three rounds clear G G G, then B B B, then Y Y Y: 9 tiles, 3 of them Blue.
            SetBoard(new ScriptedRandom(2, 2, 2, 3, 3, 3, 2, 3, 5),
                "GBY",
                "GPO",
                "RGG");

            yield return VerifyValidMove(new GridPosition(0, 0), new GridPosition(1, 0), 3, false,
                "OBY",
                "YPO",
                "BRG");

            Assert.That(reportedResults.Count, Is.EqualTo(1));
            Assert.That(reportedResults[0].ClearedCount, Is.EqualTo(9));
            AssertLevel(4, 900, 3, LevelStatus.Playing);
        }

        [UnityTest]
        public IEnumerator Level_GoalReached_WinsAndStopsNewMoves()
        {
            UseLevel(5, TileType.Green, 3);
            SetBoard(new ScriptedRandom(2, 3, 5),
                "GBY",
                "GPO",
                "RGG");

            yield return VerifyValidMove(new GridPosition(0, 0), new GridPosition(1, 0), 1, false,
                "OBY",
                "YPO",
                "BRG");

            AssertLevel(4, 300, 3, LevelStatus.Won);
            AssertLevelOver();
        }

        [UnityTest]
        public IEnumerator Level_LastMoveWithoutGoal_LosesAndStopsNewMoves()
        {
            UseLevel(1, TileType.Blue, 10);
            SetBoard(new ScriptedRandom(2, 3, 5),
                "GBY",
                "GPO",
                "RGG");

            // Clears only Green; the Blue that refill creates does not count.
            yield return VerifyValidMove(new GridPosition(0, 0), new GridPosition(1, 0), 1, false,
                "OBY",
                "YPO",
                "BRG");

            AssertLevel(0, 300, 0, LevelStatus.Lost);
            AssertLevelOver();
        }

        [UnityTest]
        public IEnumerator Level_LastMoveReachesTheGoal_WinsInsteadOfLosing()
        {
            UseLevel(1, TileType.Green, 3);
            SetBoard(new ScriptedRandom(2, 3, 5),
                "GBY",
                "GPO",
                "RGG");

            yield return Swap(new GridPosition(0, 0), new GridPosition(1, 0));

            // Moves reached 0 in the same move that completed the goal: Won has priority.
            AssertLevel(0, 300, 3, LevelStatus.Won);
            AssertLevelOver();
        }

        [UnityTest]
        public IEnumerator Level_LastMoveReachesTheGoalOnlyInACascade_StaysPlayingUntilStableThenWins()
        {
            // Yellow is cleared only in the third round, by a cascade.
            UseLevel(1, TileType.Yellow, 3);
            SetBoard(new ScriptedRandom(2, 2, 2, 3, 3, 3, 2, 3, 5),
                "GBY",
                "GPO",
                "RGG");
            Click(new GridPosition(0, 0));
            Click(new GridPosition(1, 0));

            float deadline = Time.realtimeSinceStartup + 10f;
            while (controller.IsInputLocked)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Resolution did not finish.");
                // Progress is applied once, after the last cascade: never a premature Lost in between.
                AssertLevel(1, 0, 0, LevelStatus.Playing);
                yield return null;
            }

            AssertLevel(0, 900, 3, LevelStatus.Won);
            AssertLevelOver();
        }

        [UnityTest]
        public IEnumerator SpecialSwap_ActivationPulse_HoldsInputAndKeepsModelUntilClearThenReportsOnce()
        {
            UseLevel(4, TileType.Red, 9);
            SetBoard(new ScriptedRandom(0, 1, 2, 3), "HRGB");
            var first = new GridPosition(0, 0);
            var second = new GridPosition(1, 0);
            var special = boardView.GetTileView(first);
            Vector3 scale = special.transform.localScale;
            Vector2 extraClick = ScreenPosition(new GridPosition(3, 0));
            Click(first);
            Click(second);

            bool sawPulse = false;
            bool sawClear = false;
            float deadline = Time.realtimeSinceStartup + 10f;
            while (controller.IsInputLocked)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline));
                bool shown = special != null && special.gameObject.activeSelf;
                if (shown && special.transform.localScale.x < scale.x - 0.001f)
                {
                    // Clear fade: the Board is already cleared, but nothing is reported or unlocked yet.
                    sawClear = true;
                    Assert.That(board.GetTile(second), Is.EqualTo(TileType.Empty));
                    Assert.That(reportedResults, Is.Empty);
                    AssertLevel(4, 0, 0, LevelStatus.Playing);
                }
                else if (shown && special.transform.localScale.x > scale.x + 0.001f)
                {
                    sawPulse = true;
                    Assert.That(board.GetTile(second), Is.EqualTo(TileType.HorizontalRocket));
                    Assert.That(boardView.GetTileView(second), Is.SameAs(special));
                    Assert.That(special.GetComponent<SpriteRenderer>().sprite,
                        Is.SameAs(TestTiles.SpriteFor(TileType.HorizontalRocket)));
                    Assert.That(reportedResults, Is.Empty);
                    AssertLevel(4, 0, 0, LevelStatus.Playing);
                    controller.HandlePointerDown(extraClick);
                    Assert.That(controller.SelectedPosition, Is.EqualTo(first));
                    Assert.That(busyChanges, Is.EqualTo(new[] { "busy" }));
                }
                yield return null;
            }

            yield return null;
            Assert.That(sawPulse, Is.True);
            Assert.That(sawClear, Is.True, "The activated view fades after the pulse.");
            Assert.That(special == null, Is.True, "The activated view is removed.");
            AssertLevel(3, 300, 1, LevelStatus.Playing);
            Assert.That(reportedResults.Count, Is.EqualTo(1));
            Assert.That(busyChanges, Is.EqualTo(new[] { "busy", "free" }));
            Assert.That(ReadTiles(), Is.EqualTo(Tiles("RGBY")));
            AssertStable();
        }

        [UnityTest]
        public IEnumerator SpecialSwap_RocketUsesNewRow_WinsOnLastMoveAndCleansUp()
        {
            UseLevel(1, TileType.Yellow, 1);
            SetBoard(new ScriptedRandom(2, 3, 1), "HGB", "RYO");

            yield return VerifyValidMove(new GridPosition(0, 1), new GridPosition(0, 0), 1, true,
                "BYG", "RGB");

            AssertLevel(0, 200, 1, LevelStatus.Won);
            Assert.That(reportedResults[0].ClearedTiles, Is.EquivalentTo(new[] { TileType.Yellow, TileType.Orange }));
            AssertLevelOver();
        }

        [UnityTest]
        public IEnumerator SpecialSwap_VerticalRocketUsesNewColumn_LosesOnlyAfterFinishing()
        {
            UseLevel(1, TileType.Green, 2);
            SetBoard(new ScriptedRandom(2, 3), "RGB", "VYO");

            yield return VerifyValidMove(new GridPosition(0, 0), new GridPosition(1, 0), 1, false,
                "RYB", "YBO");

            AssertLevel(0, 100, 1, LevelStatus.Lost);
            AssertLevelOver();
        }

        [UnityTest]
        public IEnumerator SpecialSwap_PropellerAcceptsMouseMoveAndUsesProductionResolutionPath()
        {
            UseLevel(4, TileType.Red, 9);
            SetBoard(new ScriptedRandom(0, 1, 2, 3), "FRGB");

            yield return VerifyValidMove(new GridPosition(0, 0), new GridPosition(1, 0), 1, false, "RGBY");

            AssertLevel(3, 300, 1, LevelStatus.Playing);
            Assert.That(reportedResults[0].ClearedCount, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator SpecialSwap_TwoSpecialsAndLongMixedChain_CostOneMoveWithoutBonus()
        {
            ObservePlayback();
            UseLevel(3, TileType.Green, 10);
            SetBoard(new ScriptedRandom(2, 1, 0, 3, 2, 1, 5, 3, 2), "RGB", "GFL", "HVT");

            yield return VerifyValidMove(new GridPosition(0, 0), new GridPosition(1, 0), 1, false,
                "RGB", "GBY", "BYO");

            AssertLevel(2, 400, 2, LevelStatus.Playing);
            Assert.That(reportedResults[0].ClearedCount, Is.EqualTo(4), "Five activated specials give no color bonus.");
            Assert.That(audio.Commands, Is.EqualTo(new[] { "select", "swap", "beam", "beam", "nova", "wisp", "spectrumCore" }));
        }

        [UnityTest]
        public IEnumerator SpecialSwap_LightBallUsesNormalPartnerColor()
        {
            UseLevel(4, TileType.Red, 9);
            SetBoard(new ScriptedRandom(2, 3, 4), "RLRGB");

            yield return VerifyValidMove(new GridPosition(1, 0), new GridPosition(0, 0), 1, false, "BYPGB");

            AssertLevel(3, 200, 2, LevelStatus.Playing);
        }

        [UnityTest]
        public IEnumerator SpecialSwap_LightBallWithSpecialPartner_UsesMostCommonFrozenColor()
        {
            UseLevel(4, TileType.Red, 9);
            SetBoard(new ScriptedRandom(1, 2, 3, 0, 1, 3), "RRG", "BYR", "LVO");

            yield return VerifyValidMove(new GridPosition(0, 0), new GridPosition(1, 0), 1, true,
                "YGY", "BRG", "GYO");

            AssertLevel(3, 400, 3, LevelStatus.Playing);
            Assert.That(reportedResults[0].CountOf(TileType.Blue), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator SpecialSwap_LightBallWithPropeller_WispTakesTheOnlyTargetLeft()
        {
            // The Core clears both Reds first; the Wisp's takeoff and those Reds leave only the Blue at (4,0),
            // so the fixed targeting stream has a single choice. The whole row clears and refills left to right.
            UseLevel(4, TileType.Red, 9);
            SetBoard(new ScriptedRandom(0, 0, 1, 0, 2), "FLRRB");

            yield return VerifyValidMove(new GridPosition(0, 0), new GridPosition(1, 0), 1, false, "RRGRB");

            AssertLevel(3, 300, 2, LevelStatus.Playing);
            Assert.That(reportedResults[0].ClearedCount, Is.EqualTo(3), "Two Reds and the Blue; specials earn nothing.");
            Assert.That(reportedResults[0].CountOf(TileType.Blue), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator SpecialSwap_SurvivingPartnerPattern_UsesFirstScanAnchorAndCostsOneMove()
        {
            UseLevel(3, TileType.Red, 10);
            SetBoard(new ScriptedRandom(1, 2, 2, 3, 1, 3, 5), "RRHR", "GBRY");

            yield return VerifyValidMove(new GridPosition(2, 1), new GridPosition(2, 0), 1, true,
                "BYGO", "GBHY");

            AssertLevel(2, 700, 4, LevelStatus.Playing);
            Assert.That(board.GetTile(new GridPosition(2, 0)), Is.EqualTo(TileType.HorizontalRocket),
                "The first selected cell wins the surviving pattern, then its new Rocket falls into the old blast row.");
        }

        [UnityTest]
        public IEnumerator SpecialSwap_CascadeExpiresPlayerAnchor_AndWinsOnlyAfterWholeMove()
        {
            UseLevel(1, TileType.Red, 4);
            SetBoard(new ScriptedRandom(0, 0, 1, 2, 3), "RH", "GR");

            yield return VerifyValidMove(new GridPosition(1, 1), new GridPosition(1, 0), 2, true, "GY", "FB");

            AssertLevel(0, 500, 4, LevelStatus.Won);
            Assert.That(board.GetTile(new GridPosition(0, 0)), Is.EqualTo(TileType.Propeller),
                "A cascade must use the default square anchor, not the old second selection at (1,0).");
            AssertLevelOver();
        }

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(2, 0)]
        public void SpecialSelection_SameDiagonalOrDistantClick_DoesNotActivate(int x, int y)
        {
            SetBoard(new System.Random(1), "RGB", "BYR", "FGO");
            var first = new GridPosition(0, 0);
            var before = ReadTiles();
            Click(first);
            Click(new GridPosition(x, y));

            GridPosition? expectedSelection = new GridPosition(x, y) == first ? (GridPosition?)null : first;
            Assert.That(controller.SelectedPosition, Is.EqualTo(expectedSelection));
            Assert.That(Cue(boardView.GetTileView(first)).activeInHierarchy, Is.EqualTo(expectedSelection.HasValue));
            Assert.That(controller.IsInputLocked, Is.False);
            Assert.That(ReadTiles(), Is.EqualTo(before));
            Assert.That(reportedResults, Is.Empty);
            Assert.That(busyChanges, Is.Empty);
        }

        // Plays one valid move and follows it to the end. Checks that the Board changes first, that input stays
        // locked and clicks are ignored through every stage, that exactly `expectedRounds` resolution rounds
        // happen (each round empties cells, then refills them), and the exact final stable board.
        // Intermediate stages are recognised by state, never by frame counts:
        //   More registered views than Board tiles → clear animation: cleared cells still show their old views,
        //     and the Board is already cleared but not collapsed yet.
        //   Empty cells otherwise → the Board is already collapsed; while tiles fall their visuals lag behind.
        //   after a round started, no Empty but still locked → refill: Board full, new visuals not yet registered.
        // `expectFalls` is false when every cleared column was emptied from the top, so no surviving tile falls.
        private IEnumerator VerifyValidMove(
            GridPosition first, GridPosition second, int expectedRounds, bool expectFalls, params string[] finalRows)
        {
            var swapped = ReadTiles();
            Exchange(swapped, first, second);
            Vector2 rapidClick = ScreenPosition(new GridPosition(0, board.Height - 1));
            Click(first);

            Click(second);

            Assert.That(controller.IsInputLocked, Is.True);
            Assert.That(controller.SelectedPosition, Is.EqualTo(first));
            Assert.That(ReadTiles(), Is.EqualTo(swapped), "The Board swaps before anything animates.");
            Assert.Throws<InvalidOperationException>(
                () => controller.Initialize(board, boardView, inputCamera, CreateRunner(new System.Random(1)), onValidMoveResolved, RecordBusy));
            int reportsBefore = reportedResults.Count;
            int busyBefore = busyChanges.Count;
            Assert.That(busyChanges[busyBefore - 1], Is.EqualTo("busy"), "Busy as soon as the move is accepted.");

            int rounds = 0;
            bool hadEmpty = false;
            bool sawFallCatchingUp = false;
            bool sawRefillCatchingUp = false;
            float deadline = Time.realtimeSinceStartup + 10f;
            while (controller.IsInputLocked)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Resolution did not finish.");

                // Clicks during the swap, clear, fall, refill and between cascade rounds must all be ignored.
                controller.HandlePointerDown(rapidClick);
                Assert.That(controller.SelectedPosition, Is.EqualTo(first));
                Assert.That(controller.IsInputLocked, Is.True);
                Assert.That(reportedResults.Count, Is.EqualTo(reportsBefore), "Nothing is reported before the board is stable.");
                Assert.That(busyChanges.Count, Is.EqualTo(busyBefore), "Still busy through every stage.");

                // A round starts when cleared (Empty) cells appear and ends when refill fills them again.
                bool hasEmpty = BoardHasEmpty();
                if (hasEmpty && !hadEmpty)
                {
                    rounds++;
                }

                if (RegisteredViewCount() > OccupiedCellCount())
                {
                    // Clear animation: Core already cleared these cells; collapse is checked once the views are removed.
                    AssertClearingViewsAreAheadOfTheBoard();
                }
                else if (hasEmpty)
                {
                    // The cleared views are gone, and Core collapsed in that same step: no hole sits below a tile.
                    AssertBoardCollapsed();
                    sawFallCatchingUp |= SomeTileVisualLagsBehind();
                }
                else if (rounds > 0)
                {
                    // Board already holds the refilled types; the new visuals are registered only on landing.
                    sawRefillCatchingUp |= SomeTileVisualLagsBehind();
                }

                hadEmpty = hasEmpty;
                yield return null;
            }

            Assert.That(rounds, Is.EqualTo(expectedRounds), "Resolution rounds before unlock.");
            Assert.That(sawRefillCatchingUp, Is.True, "Refilled tiles should be seen catching up with the Board.");
            if (expectFalls)
            {
                Assert.That(sawFallCatchingUp, Is.True, "Falling tiles should be seen catching up with the Board.");
            }

            AssertStable();
            Assert.That(ReadTiles(), Is.EqualTo(Tiles(finalRows)));
            Assert.That(reportedResults.Count, Is.EqualTo(reportsBefore + 1), "One report per valid move, after every round.");
            Assert.That(busyChanges.Count, Is.EqualTo(busyBefore + 1));
            Assert.That(busyChanges[busyBefore], Is.EqualTo("free"), "Free only after the complete cleanup.");
        }

        private TileView[] ViewsAt(GridPosition[] positions)
        {
            var views = new TileView[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                views[i] = boardView.GetTileView(positions[i]);
            }

            return views;
        }

        // Finds the first adjacent swap that SwapValidator accepts, trying it on a copy so the real Board is untouched.
        private bool TryFindValidMove(out GridPosition first, out GridPosition second)
        {
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    var candidates = new[] { new GridPosition(x + 1, y), new GridPosition(x, y + 1) };
                    foreach (var neighbour in candidates)
                    {
                        if (!board.IsInBounds(neighbour))
                        {
                            continue;
                        }

                        var copy = new Board(board.Width, board.Height);
                        for (int cy = 0; cy < board.Height; cy++)
                        {
                            for (int cx = 0; cx < board.Width; cx++)
                            {
                                var cell = new GridPosition(cx, cy);
                                copy.SetTile(cell, board.GetTile(cell));
                            }
                        }

                        var origin = new GridPosition(x, y);
                        copy.TrySwapAdjacent(origin, neighbour);
                        if (SwapValidator.IsValidResult(copy, origin, neighbour))
                        {
                            first = origin;
                            second = neighbour;
                            return true;
                        }
                    }
                }
            }

            first = default;
            second = default;
            return false;
        }

        // Clear animation: nothing has fallen yet, so every view still sits at its own cell. Any view whose type no
        // longer matches the Board is a consumed tile, and Board-first means its cell is already Empty or the new special.
        private void AssertClearingViewsAreAheadOfTheBoard()
        {
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    var position = new GridPosition(x, y);
                    if (!TryGetRegisteredView(position, out var view) || view.Type == board.GetTile(position))
                    {
                        continue;
                    }

                    TileType logical = board.GetTile(position);
                    Assert.That(logical == TileType.Empty || TileRules.IsSpecial(logical), Is.True,
                        $"A clearing view at {position} must already be cleared in the Board.");
                }
            }
        }

        private int RegisteredViewCount()
        {
            int count = 0;
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    if (TryGetRegisteredView(new GridPosition(x, y), out _))
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private int OccupiedCellCount()
        {
            int count = 0;
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    if (board.GetTile(new GridPosition(x, y)) != TileType.Empty)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private bool TryGetRegisteredView(GridPosition position, out TileView view)
        {
            try
            {
                view = boardView.GetTileView(position);
                return true;
            }
            catch (ArgumentOutOfRangeException)
            {
                view = null;
                return false;
            }
        }

        // In every column, no Empty cell sits below a tile: gravity has been applied.
        private void AssertBoardCollapsed()
        {
            for (int x = 0; x < board.Width; x++)
            {
                bool seenEmpty = false;
                for (int y = 0; y < board.Height; y++)
                {
                    bool isEmpty = board.GetTile(new GridPosition(x, y)) == TileType.Empty;
                    Assert.That(!isEmpty && seenEmpty, Is.False, $"Tile above a hole in column {x}: gravity not applied yet.");
                    seenEmpty |= isEmpty;
                }
            }
        }

        // True when some non-empty Board cell has no registered view yet, or its view is not at that cell yet.
        private bool SomeTileVisualLagsBehind()
        {
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    var position = new GridPosition(x, y);
                    if (board.GetTile(position) == TileType.Empty)
                    {
                        continue;
                    }

                    TileView view;
                    try
                    {
                        view = boardView.GetTileView(position);
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                        return true;
                    }

                    Vector3 expected = boardObject.transform.TransformPoint(new Vector3(x * 1.5f, y * 1.5f, 0f));
                    if (view.Type != board.GetTile(position) || Vector3.Distance(view.transform.position, expected) > 1e-4f)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private IEnumerator WaitForSwap()
        {
            float deadline = Time.realtimeSinceStartup + 5f;
            while (controller.IsInputLocked)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Swap did not finish.");
                yield return null;
            }
        }

        private void Click(GridPosition position)
        {
            Vector2 point = ScreenPosition(position);
            controller.HandlePointerDown(point);
            controller.HandlePointerUp(point);
        }

        private Vector2 ScreenPosition(GridPosition position)
        {
            return inputCamera.WorldToScreenPoint(boardView.GetTileView(position).transform.position);
        }

        private void SendMouseState(Mouse mouse, Vector2 position, ushort buttons)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position, buttons = buttons });
            InputSystem.Update();
            // Exercise the actual mouse poll deterministically after processing the simulated event.
            typeof(BoardInputController).GetMethod("Update", Fields).Invoke(controller, null);
        }

        private Touchscreen CreateTouchscreen()
        {
            touchInput = new InputTestFixture();
            touchInput.Setup();
            var touchscreen = InputSystem.AddDevice<Touchscreen>();
            // Same-frame tests cover an initialized device, as after normal gameplay polling.
            _ = touchscreen.press.wasPressedThisFrame;
            return touchscreen;
        }

        private void SendTouchState(Touchscreen touchscreen, int id, TouchPhase phase, GridPosition position)
        {
            InputSystem.QueueStateEvent(touchscreen, new TouchState
            {
                touchId = id, phase = phase, position = ScreenPosition(position)
            });
            InputSystem.Update();
            // Exercise the real device poll, not the lower-level HandlePointerDown entry point.
            typeof(BoardInputController).GetMethod("Update", Fields).Invoke(controller, null);
        }

        // Replaces the board with one built from text (rows[0] is the top row) and re-wires the controller.
        // `refillRandom` decides which tiles refill creates, so resolution tests are fully deterministic.
        private void SetBoard(System.Random refillRandom, params string[] rows)
        {
            board = new Board(rows[0].Length, rows.Length);
            for (int row = 0; row < rows.Length; row++)
            {
                int y = board.Height - 1 - row;
                for (int x = 0; x < board.Width; x++)
                {
                    board.SetTile(new GridPosition(x, y), ToTileType(rows[row][x]));
                }
            }

            boardView.Render(board);
            controller.Initialize(board, boardView, inputCamera, CreateRunner(refillRandom), onValidMoveResolved, RecordBusy, audio?.Owner);
            Physics2D.SyncTransforms();
        }

        private void RecordBusy(bool isBusy)
        {
            bool isSettled = !controller.IsInputLocked && !controller.SelectedPosition.HasValue;
            busyChanges.Add(isBusy ? "busy" : isSettled ? "free" : "free-early");
        }

        // Makes the next SetBoard wire the controller to a fresh level (100 points per cleared tile).
        private void UseLevel(int startingMoveCount, TileType goalTileType, int goalTarget)
        {
            level = new LevelProgress(startingMoveCount, goalTileType, goalTarget, 100);
            onValidMoveResolved = ApplyToLevel;
        }

        // The same rule BoardBootstrap applies; here it lets level tests use exact, scripted boards.
        private void ApplyToLevel(ResolutionResult result)
        {
            reportedResults.Add(result);
            level.ApplyValidMove(result);
            if (level.Status != LevelStatus.Playing)
            {
                controller.enabled = false;
            }
        }

        private void AssertLevel(int movesRemaining, int score, int goalProgress, LevelStatus status)
        {
            Assert.That(level.MovesRemaining, Is.EqualTo(movesRemaining), "Moves remaining");
            Assert.That(level.Score, Is.EqualTo(score), "Score");
            Assert.That(level.GoalProgress, Is.EqualTo(goalProgress), "Goal progress");
            Assert.That(level.Status, Is.EqualTo(status), "Status");
        }

        // Won or Lost: the last move still finished cleanly, but no new move can start.
        private void AssertLevelOver()
        {
            AssertStable();
            Assert.That(controller.enabled, Is.False);
            var tiles = ReadTiles();

            Click(new GridPosition(0, 0));
            Click(new GridPosition(1, 0));

            Assert.That(controller.SelectedPosition, Is.Null);
            Assert.That(controller.IsInputLocked, Is.False);
            Assert.That(ReadTiles(), Is.EqualTo(tiles));
            Assert.That(reportedResults.Count, Is.EqualTo(1));
            Assert.That(busyChanges, Is.EqualTo(new[] { "busy", "free" }), "A finished level still reports its last move as done.");
        }

        private BoardResolutionRunner CreateRunner(System.Random refillRandom)
        {
            return new BoardResolutionRunner(board, boardView, Palette, refillRandom, ResolutionDuration, ResolutionDuration,
                new System.Random(2), audio?.Owner);
        }

        private void ObservePlayback()
        {
            audio = new AudioCueProbe();
            controller.Initialize(board, boardView, inputCamera, CreateRunner(new System.Random(1)),
                onValidMoveResolved, RecordBusy, audio.Owner);
        }

        // The tile layout described by text rows (rows[0] is the top row), for comparing with ReadTiles().
        private static TileType[,] Tiles(params string[] rows)
        {
            var tiles = new TileType[rows[0].Length, rows.Length];
            for (int row = 0; row < rows.Length; row++)
            {
                for (int x = 0; x < rows[row].Length; x++)
                {
                    tiles[x, rows.Length - 1 - row] = ToTileType(rows[row][x]);
                }
            }

            return tiles;
        }

        private bool BoardHasEmpty()
        {
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    if (board.GetTile(new GridPosition(x, y)) == TileType.Empty)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // The Phase 7 stable contract: settled (unlocked, no selection, views agree), no matches, no Empty cells.
        private void AssertStable()
        {
            AssertSettled();
            Assert.That(MatchFinder.FindMatches(board), Is.Empty, "A stable board has no matches.");
            Assert.That(BoardHasEmpty(), Is.False, "A stable board has no Empty cells.");
        }


        private static TileType ToTileType(char symbol)
        {
            switch (symbol)
            {
                case '.': return TileType.Empty;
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
                default: throw new ArgumentException($"Unknown tile symbol '{symbol}'.", nameof(symbol));
            }
        }

        // One complete player move: select, select, then wait until input unlocks.
        private IEnumerator Swap(GridPosition first, GridPosition second)
        {
            Click(first);
            Click(second);
            Assert.That(controller.IsInputLocked, Is.True, "An adjacent second click should start a move.");
            yield return WaitForSwap();
        }

        // After a move: unlocked, nothing selected, and every view agrees with the Board,
        // including its lookup entry, represented cell, and on-screen position.
        private void AssertSettled()
        {
            Assert.That(controller.IsInputLocked, Is.False);
            Assert.That(controller.SelectedPosition, Is.Null);
            AssertViewsMatchBoard();
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    var view = boardView.GetTileView(new GridPosition(x, y));
                    Vector3 expected = boardObject.transform.TransformPoint(new Vector3(x * 1.5f, y * 1.5f, 0f));
                    Assert.That(Vector3.Distance(view.transform.position, expected), Is.LessThan(1e-4f));
                }
            }
        }

        // Which view object sits at each cell, so tests can check that the same objects end up in the same places.
        private TileView[,] SnapshotViews()
        {
            var views = new TileView[board.Width, board.Height];
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    views[x, y] = boardView.GetTileView(new GridPosition(x, y));
                }
            }

            return views;
        }

        private static void Exchange<T>(T[,] cells, GridPosition first, GridPosition second)
        {
            T temporary = cells[first.X, first.Y];
            cells[first.X, first.Y] = cells[second.X, second.Y];
            cells[second.X, second.Y] = temporary;
        }

        private static bool AreEqual(TileType[,] first, TileType[,] second)
        {
            for (int y = 0; y < first.GetLength(1); y++)
            {
                for (int x = 0; x < first.GetLength(0); x++)
                {
                    if (first[x, y] != second[x, y])
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private TileType[,] ReadTiles()
        {
            var tiles = new TileType[board.Width, board.Height];
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    tiles[x, y] = board.GetTile(new GridPosition(x, y));
                }
            }

            return tiles;
        }

        private void AssertViewsMatchBoard()
        {
            foreach (var view in boardObject.GetComponentsInChildren<TileView>(true))
            {
                Assert.That(boardView.GetTileView(view.Position), Is.SameAs(view));
                Assert.That(view.Type, Is.EqualTo(board.GetTile(view.Position)));
            }
        }
    }
}
