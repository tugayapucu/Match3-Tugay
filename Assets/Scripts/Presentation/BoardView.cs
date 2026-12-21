using System;
using System.Collections;
using System.Collections.Generic;
using Match3.Core;
using UnityEngine;

namespace Match3.Presentation
{
    public sealed class BoardView : MonoBehaviour
    {
        // The tile template to copy for each cell; assign it in the Inspector.
        [SerializeField] private TileView tilePrefab;
        // Optional parent and coordinate origin for the visual grid.
        [SerializeField] private Transform tileRoot;
        // Distance between cell centers in the root's local space.
        [SerializeField] private float tileSpacing = 1f;
        [SerializeField] private float specialActivationDuration = 0.12f;
        // Seconds the Wisp's copy takes to fly to its remote target; long enough to be seen travelling.
        [SerializeField] private float wispFlightDuration = 0.25f;
        // Seconds matched views take to shrink and fade before they are removed; 0 removes them instantly.
        [SerializeField] private float clearDuration = 0.1f;
        // Optional presentation-only glows, arcs and sparks for special activations; none keeps the pop-only feedback.
        [SerializeField] private SpecialEffectVisuals effectVisuals;

        // Find a visual by cell address and track only our own clones for cleanup.
        private readonly Dictionary<GridPosition, TileView> tileViews = new Dictionary<GridPosition, TileView>();
        // The size of the last rendered Board (0 x 0 before the first render), for effect bounds only.
        private Vector2Int renderedSize;
        // Objects this view created but has not registered yet: refill views until they land, and a Wisp's temporary
        // copy (when there are no pooled visuals) until it is destroyed. ClearViews destroys whatever is still here,
        // so an interrupted animation never leaves an untracked tile or collider behind.
        private readonly List<GameObject> pendingObjects = new List<GameObject>();
        private Func<bool> skipQuery;

        // Set only by a skipped Victory Celebration: running animations snap to their end, and the celebration starts no
        // new view work. Render clears it, so it can never outlive the board it was set for.
        public bool SkipAnimations { get; private set; }
        // Counts Render calls, so a celebration can tell that its board has been replaced and must not touch the views.
        public int RenderCount { get; private set; }
        public int PendingObjectCount => pendingObjects.Count;

        private Func<bool> SkipQuery => skipQuery ??= () => SkipAnimations;

        // Skip: stop every visual effect now; running animations end at their next step.
        internal void BeginSkip()
        {
            SkipAnimations = true;
            if (effectVisuals != null)
            {
                effectVisuals.StopAll();
            }
        }

        // Render normally clears the flag; this covers a run whose final redraw failed before reaching that point.
        internal void EndSkip()
        {
            SkipAnimations = false;
        }

        // Called when a level starts: checks the Inspector values a move reads only later, so a broken setup fails
        // here instead of after a move has locked input. Required sprites are the palette's colours (refill spawns
        // only those) and every special (any match may create one). The per-call guards below stay in place.
        public void ValidateConfiguration(IReadOnlyList<TileType> palette)
        {
            if (palette == null)
            {
                throw new ArgumentNullException(nameof(palette));
            }

            if (tilePrefab == null)
            {
                throw new InvalidOperationException("Assign a TileView prefab before starting.");
            }

            ValidateConfiguredDuration(clearDuration, nameof(clearDuration));
            ValidateConfiguredDuration(specialActivationDuration, nameof(specialActivationDuration));
            ValidateConfiguredDuration(wispFlightDuration, nameof(wispFlightDuration));
            tilePrefab.ValidateSelectionHighlight();
            if (effectVisuals != null)
            {
                effectVisuals.ValidateConfiguration();
            }

            foreach (TileType tileType in palette)
            {
                tilePrefab.ValidateSprite(tileType);
            }

            foreach (TileType tileType in Enum.GetValues(typeof(TileType)))
            {
                if (TileRules.IsSpecial(tileType))
                {
                    tilePrefab.ValidateSprite(tileType);
                }
            }
        }

        // Display the supplied board by reading its cells, without changing its data.
        public void Render(Board board)
        {
            // Validate inputs before removing the current display.
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (tilePrefab == null)
            {
                throw new InvalidOperationException("Assign a TileView prefab before rendering.");
            }

            if (tileSpacing <= 0f || float.IsNaN(tileSpacing) || float.IsInfinity(tileSpacing))
            {
                throw new InvalidOperationException("Tile spacing must be a positive finite value.");
            }

            // Remove the previous grid before creating its replacement; no effect of the old board may linger.
            ClearViews();
            SkipAnimations = false;
            RenderCount++;
            renderedSize = new Vector2Int(board.Width, board.Height);
            if (effectVisuals != null)
            {
                effectVisuals.StopAll();
            }
            // If no root is assigned, parent tiles to this GameObject instead.
            Transform root = tileRoot != null ? tileRoot : transform;

            // Visit every cell one row at a time.
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    // This is a logical cell address, not a Unity world position.
                    var position = new GridPosition(x, y);
                    var tileType = board.GetTile(position);
                    // Clone under the root; false selects local-space parenting.
                    var view = Instantiate(tilePrefab, root, false);
                    // Register which visual currently represents this cell.
                    tileViews.Add(position, view);

                    // Give the view the cell address and type it should display.
                    view.Initialize(position, tileType);
                    view.SetWorldPosition(GetWorldPosition(position));
                    // Activate inactive-template clones; TileView hides Empty through its renderer.
                    view.gameObject.SetActive(true);
                }
            }
        }

        public TileView GetTileView(GridPosition position)
        {
            if (!tileViews.TryGetValue(position, out var view) || view == null)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(position), position, "No tile view is rendered at this position.");
            }

            return view;
        }

        // The caller swaps the Board first, then waits for this coroutine before another swap or render.
        public IEnumerator AnimateSwap(GridPosition first, GridPosition second, float duration)
        {
            ValidateDuration(duration);

            var firstView = GetTileView(first);
            var secondView = GetTileView(second);
            if (first == second)
            {
                throw new ArgumentException("Swap animation requires two different positions.", nameof(second));
            }

            var firstStart = firstView.transform.position;
            var secondStart = secondView.transform.position;
            var firstDestination = GetWorldPosition(second);
            var secondDestination = GetWorldPosition(first);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                // Both visuals use the same eased progress so they travel together, starting and settling gently.
                float progress = TileEasing.EaseInOut(elapsed / duration);
                firstView.SetWorldPosition(Vector3.Lerp(firstStart, firstDestination, progress));
                secondView.SetWorldPosition(Vector3.Lerp(secondStart, secondDestination, progress));
                yield return null;
                elapsed += Time.deltaTime;
            }

            // Snap exactly to the destinations, including when a zero duration skips movement.
            firstView.SetWorldPosition(firstDestination);
            secondView.SetWorldPosition(secondDestination);

            // The visuals keep their tile types; only the cells they represent change.
            tileViews[first] = secondView;
            tileViews[second] = firstView;
            firstView.SetGridPosition(second);
            secondView.SetGridPosition(first);
        }

        // Core supplies the whole chain; effects are shown one at a time in the plan's order. Each special pops the
        // visible views its Core Footprint addresses (holes are skipped; the footprint, Spectrum Core's color and
        // Wisp's target are never recomputed). A Wisp's RemoteTarget is left out of its local pop: a temporary copy
        // flies there, then the target pops. No RemoteTarget means no flight. Everything is checked before anything
        // changes.
        public IEnumerator AnimateSpecialEffects(SpecialEffectPlan plan, Action<TileType> onActivationStarted = null)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            ValidateDuration(specialActivationDuration);
            ValidateDuration(wispFlightDuration);

            var steps = new SpecialEffectFeedback.Step[plan.Effects.Count];
            for (int i = 0; i < steps.Length; i++)
            {
                var effect = plan.Effects[i];
                var origin = GetTileView(effect.Origin);
                if (origin.Type != effect.Type)
                {
                    throw new InvalidOperationException("The activation view must match the planned special.");
                }

                var highlighted = new List<TileView>();
                foreach (var position in effect.Footprint)
                {
                    // The origin has its own pop, and Wisp's remote target is not part of the local burst.
                    if (position == effect.Origin || position == effect.RemoteTarget)
                    {
                        continue;
                    }

                    var view = FindVisibleView(position);
                    if (view != null)
                    {
                        highlighted.Add(view);
                    }
                }

                // Core's own choice, used as is: Presentation never picks, rerolls or substitutes a target.
                Vector3? flightEnd = null;
                TileView target = null;
                if (effect.RemoteTarget.HasValue)
                {
                    flightEnd = GetWorldPosition(effect.RemoteTarget.Value);
                    target = FindVisibleView(effect.RemoteTarget.Value);
                }

                steps[i] = new SpecialEffectFeedback.Step(effect, origin, highlighted.ToArray(), flightEnd, target);
            }

            return SpecialEffectFeedback.Animate(steps, specialActivationDuration, wispFlightDuration, onActivationStarted,
                effectVisuals, SkipQuery, pendingObjects);
        }

        // The world-space box of the rendered board's cell centres, so effects can stay over the board.
        internal bool TryGetCellCentreBounds(out Vector3 min, out Vector3 max)
        {
            Vector3 first = GetWorldPosition(new GridPosition(0, 0));
            Vector3 last = GetWorldPosition(new GridPosition(renderedSize.x - 1, renderedSize.y - 1));
            min = Vector3.Min(first, last);
            max = Vector3.Max(first, last);
            return renderedSize.x > 0 && renderedSize.y > 0;
        }

        // The type a visible view shows at this cell, or null for a hole; used only for effect colours.
        internal TileType? VisibleTypeAt(GridPosition position)
        {
            var view = FindVisibleView(position);
            return view != null ? view.Type : (TileType?)null;
        }

        // A hole has no view (cleared) or a hidden Empty view (initial render); neither is shown as affected.
        private TileView FindVisibleView(GridPosition position)
        {
            return tileViews.TryGetValue(position, out var view) && view != null && view.Type != TileType.Empty
                ? view
                : null;
        }

        // Core has already cleared these cells; their old views shrink and fade, then RemoveViews destroys them.
        // Every position is checked before anything changes; the lookup itself is not touched here.
        public IEnumerator AnimateClearViews(IReadOnlyCollection<GridPosition> positions)
        {
            if (positions == null)
            {
                throw new ArgumentNullException(nameof(positions));
            }

            ValidateDuration(clearDuration);

            // A repeated position names the same view once, matching RemoveViews.
            var unique = new HashSet<GridPosition>(positions);
            var views = new TileView[unique.Count];
            int index = 0;
            foreach (var position in unique)
            {
                views[index++] = GetTileView(position);
            }

            return ClearAnimation.Animate(views, clearDuration, SkipQuery);
        }

        // Clear visuals: Core has already set these cells to Empty, so their views disappear immediately.
        // Empty cells then have no view in the lookup until refill gives them one.
        public void RemoveViews(IReadOnlyCollection<GridPosition> positions)
        {
            if (positions == null)
            {
                throw new ArgumentNullException(nameof(positions));
            }

            // Check every position first, so a bad call removes nothing.
            foreach (var position in positions)
            {
                GetTileView(position);
            }

            foreach (var position in positions)
            {
                // TryGetValue makes a repeated position harmless: its view is already gone.
                if (tileViews.TryGetValue(position, out var view))
                {
                    tileViews.Remove(position);
                    DestroyView(view);
                }
            }
        }

        // Consumed normal views have already gone. Created specials appear at their anchors, without falling in.
        public void PlaceSpecialViews(IReadOnlyList<TileSpawn> creations)
        {
            if (creations == null)
            {
                throw new ArgumentNullException(nameof(creations));
            }

            if (tilePrefab == null)
            {
                throw new InvalidOperationException("Assign a TileView prefab before placing specials.");
            }

            var targets = new HashSet<GridPosition>();
            foreach (TileSpawn creation in creations)
            {
                if (!TileRules.IsSpecial(creation.Type) || !targets.Add(creation.Position))
                {
                    throw new ArgumentException("Each placement must be a special at a distinct cell.", nameof(creations));
                }

                if (tileViews.ContainsKey(creation.Position))
                {
                    throw new InvalidOperationException("Remove the consumed view before placing a special.");
                }
            }

            Transform root = tileRoot != null ? tileRoot : transform;
            foreach (TileSpawn creation in creations)
            {
                var view = Instantiate(tilePrefab, root, false);
                try
                {
                    view.Initialize(creation.Position, creation.Type);
                    view.SetWorldPosition(GetWorldPosition(creation.Position));
                }
                catch
                {
                    // Not registered yet, so nothing else owns it: destroy it before the failure propagates.
                    DestroyView(view);
                    throw;
                }

                tileViews.Add(creation.Position, view);
                view.gameObject.SetActive(true);
            }
        }

        // Gravity visuals: slides the existing views named by Core's moves. The same objects survive, so
        // identity is never guessed from colour. Inputs are checked now; the animation runs when iterated.
        public IEnumerator AnimateFalls(IReadOnlyList<TileMove> moves, float duration)
        {
            if (moves == null)
            {
                throw new ArgumentNullException(nameof(moves));
            }

            ValidateDuration(duration);

            var views = new TileView[moves.Count];
            var origins = new HashSet<GridPosition>();
            for (int i = 0; i < moves.Count; i++)
            {
                TileMove move = moves[i];
                var view = GetTileView(move.From);
                if (view.Type != move.Type)
                {
                    throw new InvalidOperationException(
                        $"The view at ({move.From.X},{move.From.Y}) shows {view.Type}, but the move is for {move.Type}.");
                }

                if (!origins.Add(move.From))
                {
                    throw new ArgumentException("A tile can only move once per fall.", nameof(moves));
                }

                views[i] = view;
            }

            // A destination may only be free, or be the old cell of another falling tile.
            foreach (TileMove move in moves)
            {
                if (tileViews.ContainsKey(move.To) && !origins.Contains(move.To))
                {
                    throw new InvalidOperationException(
                        $"({move.To.X},{move.To.Y}) already shows a tile that is not moving.");
                }
            }

            return AnimateFallsRoutine(moves, views, duration);
        }

        // Refill visuals: creates a new view for each spawn, just above its column, and slides it into its cell.
        // Inputs are checked now; the views are created and animated when iterated.
        public IEnumerator AnimateRefill(IReadOnlyList<TileSpawn> spawns, float duration)
        {
            if (spawns == null)
            {
                throw new ArgumentNullException(nameof(spawns));
            }

            ValidateDuration(duration);
            if (tilePrefab == null)
            {
                throw new InvalidOperationException("Assign a TileView prefab before refilling.");
            }

            var targets = new HashSet<GridPosition>();
            foreach (TileSpawn spawn in spawns)
            {
                if (tileViews.ContainsKey(spawn.Position))
                {
                    throw new InvalidOperationException(
                        $"({spawn.Position.X},{spawn.Position.Y}) already shows a tile.");
                }

                if (!targets.Add(spawn.Position))
                {
                    throw new ArgumentException("Each cell can only be refilled once.", nameof(spawns));
                }
            }

            return AnimateRefillRoutine(spawns, duration);
        }

        private IEnumerator AnimateFallsRoutine(IReadOnlyList<TileMove> moves, TileView[] views, float duration)
        {
            var starts = new Vector3[views.Length];
            var destinations = new Vector3[views.Length];
            for (int i = 0; i < views.Length; i++)
            {
                starts[i] = views[i].transform.position;
                destinations[i] = GetWorldPosition(moves[i].To);
            }

            // Forward each frame of the shared movement (rather than nesting a coroutine), so a zero
            // duration finishes in the same step and this reads as one flat sequence.
            var movement = MoveTogether(views, starts, destinations, duration, SkipQuery);
            while (movement.MoveNext())
            {
                yield return movement.Current;
            }

            // The lookup changes only once everything has landed. Remove every old cell first: a cell can be
            // one tile's From and another tile's To, and must end up holding the tile that arrived.
            foreach (TileMove move in moves)
            {
                tileViews.Remove(move.From);
            }

            for (int i = 0; i < views.Length; i++)
            {
                tileViews[moves[i].To] = views[i];
                views[i].SetGridPosition(moves[i].To);
            }
        }

        private IEnumerator AnimateRefillRoutine(IReadOnlyList<TileSpawn> spawns, float duration)
        {
            Transform root = tileRoot != null ? tileRoot : transform;

            // How many new tiles each column receives, so they start stacked just above their cells, in order.
            var spawnsPerColumn = new Dictionary<int, int>();
            foreach (TileSpawn spawn in spawns)
            {
                spawnsPerColumn.TryGetValue(spawn.Position.X, out int count);
                spawnsPerColumn[spawn.Position.X] = count + 1;
            }

            var views = new TileView[spawns.Count];
            var starts = new Vector3[spawns.Count];
            var destinations = new Vector3[spawns.Count];
            bool registered = false;
            try
            {
                for (int i = 0; i < spawns.Count; i++)
                {
                    TileSpawn spawn = spawns[i];
                    var view = Instantiate(tilePrefab, root, false);
                    // Owned from the moment it exists: pending until it lands and is registered below, and already in
                    // `views`, so the finally block destroys it even if its initialization throws.
                    pendingObjects.Add(view.gameObject);
                    views[i] = view;
                    view.Initialize(spawn.Position, spawn.Type);
                    // Presentation picks the start: the same distance above the target as the column's spawn count.
                    var start = new GridPosition(spawn.Position.X, spawn.Position.Y + spawnsPerColumn[spawn.Position.X]);
                    starts[i] = GetWorldPosition(start);
                    destinations[i] = GetWorldPosition(spawn.Position);
                    view.SetWorldPosition(starts[i]);
                    view.gameObject.SetActive(true);
                }

                var movement = MoveTogether(views, starts, destinations, duration, SkipQuery);
                while (movement.MoveNext())
                {
                    yield return movement.Current;
                }

                // Register the new views only once they have landed, matching how falls update the lookup.
                for (int i = 0; i < spawns.Count; i++)
                {
                    tileViews.Add(spawns[i].Position, views[i]);
                }

                registered = true;
            }
            finally
            {
                // Landed: ownership moves to the lookup. Interrupted before that (Dispose or an exception): these views
                // will never be registered, so destroy them now. A view ClearViews already destroyed is skipped.
                foreach (var view in views)
                {
                    if (view == null)
                    {
                        continue;
                    }

                    pendingObjects.Remove(view.gameObject);
                    if (!registered)
                    {
                        DestroyView(view);
                    }
                }
            }
        }

        // Moves all views with the same eased progress (the swap curve), then snaps them exactly onto their destinations.
        // Every view finishes together, so a tile with farther to go simply moves faster.
        // A skip ends the movement at its next step; the snap below still places every view exactly.
        private static IEnumerator MoveTogether(TileView[] views, Vector3[] starts, Vector3[] destinations, float duration,
            Func<bool> skipRequested)
        {
            float elapsed = 0f;
            while (elapsed < duration && !skipRequested())
            {
                float progress = TileEasing.EaseInOut(elapsed / duration);
                for (int i = 0; i < views.Length; i++)
                {
                    views[i].SetWorldPosition(Vector3.Lerp(starts[i], destinations[i], progress));
                }

                yield return null;
                elapsed += Time.deltaTime;
            }

            // Snap exactly, including when a zero duration skips movement entirely.
            for (int i = 0; i < views.Length; i++)
            {
                views[i].SetWorldPosition(destinations[i]);
            }
        }

        private static void ValidateDuration(float duration)
        {
            if (duration < 0f || float.IsNaN(duration) || float.IsInfinity(duration))
            {
                throw new ArgumentOutOfRangeException(nameof(duration), duration, "Duration must be finite and nonnegative.");
            }
        }

        // An Inspector value, not a method argument, so the message names the field to fix.
        private static void ValidateConfiguredDuration(float duration, string fieldName)
        {
            if (duration < 0f || float.IsNaN(duration) || float.IsInfinity(duration))
            {
                throw new InvalidOperationException($"BoardView {fieldName} must be finite and nonnegative, not {duration}.");
            }
        }

        // Coordinate conversion only: virtual grid cells outside the Board are allowed (e.g. to measure spacing).
        public Vector3 GetCellWorldPosition(GridPosition position)
        {
            return GetWorldPosition(position);
        }

        private Vector3 GetWorldPosition(GridPosition position)
        {
            Transform root = tileRoot != null ? tileRoot : transform;
            // Convert a cell address into an offset, then apply the root's position, rotation, and scale.
            var localPosition = new Vector3(position.X * tileSpacing, position.Y * tileSpacing, 0f);
            return root.TransformPoint(localPosition);
        }

        private void OnDestroy()
        {
            // Clean up owned tiles when Unity invokes this component's destruction callback.
            ClearViews();
        }

        private void ClearViews()
        {
            foreach (var view in tileViews.Values)
            {
                // Unity treats an already-destroyed tile object as null.
                if (view == null)
                {
                    continue;
                }

                DestroyView(view);
            }

            // Forget removed views; clearing the dictionary alone does not destroy GameObjects.
            tileViews.Clear();

            // Objects an interrupted animation never registered (an abandoned iterator is never disposed).
            foreach (var pending in pendingObjects)
            {
                if (pending == null)
                {
                    continue;
                }

                pending.SetActive(false);
                if (Application.isPlaying)
                {
                    Destroy(pending);
                }
                else
                {
                    DestroyImmediate(pending);
                }
            }

            pendingObjects.Clear();
        }

        private static void DestroyView(TileView view)
        {
            // Runtime destruction is deferred to the end of the frame, so hide the tile immediately.
            view.gameObject.SetActive(false);
            if (Application.isPlaying)
            {
                Destroy(view.gameObject);
            }
            else
            {
                // Outside Play Mode, remove the object immediately for Editor validation.
                DestroyImmediate(view.gameObject);
            }
        }
    }
}
