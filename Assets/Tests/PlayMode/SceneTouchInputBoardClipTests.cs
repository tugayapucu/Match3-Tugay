using System.Collections;
using System.Linq;
using Match3.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Match3.Presentation.Tests
{
    // Step 18.6.3f: refill tiles start above the board and must not show through the translucent HUD. One SpriteMask
    // covers the visible board panel, and only the tiles' own renderers are clipped by it.
    public partial class SceneTouchInputTests
    {
        // The visible panel is 8.4 cells square around the 8x8 grid (the panel sprite's 11.4 cells include its shadow).
        private const float VisiblePanelCells = 8.4f;

        [UnityTest]
        public IEnumerator BoardClip_OneMaskCoversTheVisiblePanel_AndClipsOnlyTheTiles()
        {
            var masks = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SpriteMask>(true)).ToArray();
            Assert.That(masks.Length, Is.EqualTo(1), "Exactly one SpriteMask in SampleScene.");
            SpriteMask mask = masks[0];
            Assert.That(mask.enabled && mask.gameObject.activeInHierarchy, Is.True);
            Assert.That(mask.sprite, Is.Not.Null);
            Assert.That(mask.isCustomRangeActive, Is.False, "The mask applies to every masked tile, whatever its order.");

            // World-space geometry from the board's own cells, so it holds for every tier: only the camera moves.
            Vector3 first = boardView.GetCellWorldPosition(new GridPosition(0, 0));
            Vector3 last = boardView.GetCellWorldPosition(new GridPosition(7, 7));
            float cell = Vector3.Distance(first, boardView.GetCellWorldPosition(new GridPosition(1, 0)));
            Vector3 center = (first + last) / 2f;
            Bounds bounds = mask.bounds;
            Assert.That(bounds.center.x, Is.EqualTo(center.x).Within(1e-4f));
            Assert.That(bounds.center.y, Is.EqualTo(center.y).Within(1e-4f));
            Assert.That(bounds.size.x, Is.EqualTo(VisiblePanelCells * cell).Within(1e-4f));
            Assert.That(bounds.size.y, Is.EqualTo(VisiblePanelCells * cell).Within(1e-4f));

            // Every tile view: its own renderer is clipped; its selection bracket and underlay are not.
            var tileRoots = new System.Collections.Generic.HashSet<SpriteRenderer>();
            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    TileView view = boardView.GetTileView(new GridPosition(x, y));
                    Assert.That(view, Is.Not.Null);
                    var own = view.GetComponent<SpriteRenderer>();
                    Assert.That(own.maskInteraction, Is.EqualTo(SpriteMaskInteraction.VisibleInsideMask), view.name);
                    tileRoots.Add(own);
                    var children = view.GetComponentsInChildren<SpriteRenderer>(true).Where(r => r != own).ToArray();
                    Assert.That(children.Select(r => r.name), Is.EquivalentTo(new[] { "SelectionHighlight", "SelectionUnderlay" }));
                    Assert.That(children.All(r => r.maskInteraction == SpriteMaskInteraction.None), Is.True, view.name);
                }
            }

            // Build the effect pool now (it is otherwise created on first use), so the inactive pooled renderers exist.
            var visuals = Read<SpecialEffectVisuals>(boardView, "effectVisuals");
            Assert.That(visuals, Is.Not.Null);
            typeof(SpecialEffectVisuals).GetMethod("EnsurePool", Fields).Invoke(visuals, null);
            Assert.That(visuals.GetComponentsInChildren<SpriteRenderer>(true).Length, Is.GreaterThan(0));
            Assert.That(visuals.GetComponentsInChildren<LineRenderer>(true).Length, Is.GreaterThan(0));
            Assert.That(visuals.GetComponentsInChildren<TrailRenderer>(true).Length, Is.GreaterThan(0));
            Assert.That(visuals.GetComponentsInChildren<ParticleSystemRenderer>(true).Length, Is.GreaterThan(0));

            // Nothing else in the scene, active or not, is clipped: effects, flights, trails, sparks, the panel itself.
            var all = scene.GetRootGameObjects();
            var unmasked = all.SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
                .Where(r => !tileRoots.Contains(r)).Select(r => (r.name, r.maskInteraction))
                .Concat(all.SelectMany(root => root.GetComponentsInChildren<LineRenderer>(true)).Select(r => (r.name, r.maskInteraction)))
                .Concat(all.SelectMany(root => root.GetComponentsInChildren<TrailRenderer>(true)).Select(r => (r.name, r.maskInteraction)))
                .Concat(all.SelectMany(root => root.GetComponentsInChildren<ParticleSystemRenderer>(true)).Select(r => (r.name, r.maskInteraction)))
                .ToArray();
            Assert.That(unmasked.Where(r => r.maskInteraction != SpriteMaskInteraction.None).Select(r => r.name), Is.Empty);
            yield return null;
        }
    }
}
