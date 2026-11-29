#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Match3.Core;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Match3.Presentation.Tests
{
    public class RegularHudViewTests
    {
        private GameObject canvasObject;
        private RectTransform root;
        private HudStatsView stats;

        [SetUp]
        public void SetUp()
        {
            canvasObject = new GameObject("RegularTestCanvas", typeof(RectTransform), typeof(Canvas));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.referencePixelsPerUnit = 100;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/RegularHud.prefab");
            Assert.That(prefab, Is.Not.Null);
            root = Object.Instantiate(prefab, canvas.transform).GetComponent<RectTransform>();
            root.anchorMin = root.anchorMax = new Vector2(.5f, .5f);
            stats = root.GetComponent<HudStatsView>();
            stats.ValidateConfiguration(requireGoalDetails: true);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(canvasObject);
            yield return null;
        }

        [TestCase(792)]
        [TestCase(808)]
        [TestCase(868)]
        [TestCase(1008)]
        public void ApprovedTextAndGeometry_FitAfterLayoutRebuild(int width)
        {
            root.sizeDelta = new Vector2(width, 440);
            stats.ShowLevel(22, 22);
            var progress = new LevelProgress(23, TileType.Yellow, 22, 1);
            progress.ApplyValidMove(new ResolutionResult(Enumerable.Repeat(TileType.Yellow, 22)));
            stats.Show(progress, TestTiles.SpriteFor(TileType.Yellow));
            Text("StatRow/ScoreWell/Value").text = "222222";
            Rebuild();

            RectTransform level = Rect("LevelRow");
            RectTransform mission = Rect("MissionWell");
            RectTransform countRow = Rect("MissionWell/MissionText/CountRow");
            RectTransform statRow = Rect("StatRow");
            Assert.That(level.rect.size, Is.EqualTo(new Vector2(width - 44, 64)));
            Assert.That(level.anchoredPosition.y, Is.EqualTo(-20));
            Assert.That(mission.rect.height, Is.EqualTo(216));
            Assert.That(mission.anchoredPosition.y, Is.EqualTo(-96));
            Assert.That(statRow.rect.height, Is.EqualTo(96));
            Assert.That(statRow.anchoredPosition.y, Is.EqualTo(-324));
            Assert.That(countRow.rect.size, Is.EqualTo(new Vector2(width - 288, 88)));
            Assert.That(Rect("MissionWell/MissionText/ProgressBar").rect.size, Is.EqualTo(new Vector2(width - 288, 24)));
            Assert.That(Rect("StatRow/MovesWell").rect.width, Is.EqualTo((width - 60) / 2f));
            Assert.That(Rect("StatRow/ScoreWell").rect.width, Is.EqualTo((width - 60) / 2f));
            Assert.That(Rect("LevelRow/LeftRule").rect.size, Is.EqualTo(new Vector2(170, 2)));
            Assert.That(Rect("LevelRow/RightRule").rect.size, Is.EqualTo(new Vector2(170, 2)));

            foreach (var text in root.GetComponentsInChildren<TMP_Text>())
            {
                Assert.That(text.textInfo.lineCount, Is.EqualTo(1), text.name);
                Assert.That(text.isTextOverflowing, Is.False, text.name);
                CompactHudViewTests.AssertVisibleInkInside(text, text.rectTransform);
                CompactHudViewTests.AssertVisibleInkInside(text, root);
            }
            var number = Text("LevelRow/Readout/Number");
            var levelTotal = Text("LevelRow/Readout/Total");
            var count = Text("MissionWell/MissionText/CountRow/Count");
            var total = Text("MissionWell/MissionText/CountRow/Total");
            var remaining = Text("MissionWell/MissionText/CountRow/Remaining");
            CompactHudViewTests.AssertSameBaseline(number, levelTotal);
            CompactHudViewTests.AssertSameBaseline(count, total);
            CompactHudViewTests.AssertSameBaseline(count, remaining);
            CompactHudViewTests.AssertVisibleInkInside(number, level);
            CompactHudViewTests.AssertVisibleInkInside(count, countRow);
            Assert.That(remaining.text, Is.EqualTo("Goal complete!"));
            var color = Text("MissionWell/MissionText/CollectColour");
            Assert.That(color.rectTransform.rect.height / 2f - color.rectTransform.anchoredPosition.y, Is.EqualTo(18f),
                "The taller TMP rect keeps the centre of the approved 36 u slot.");
            Assert.That(color.text, Is.EqualTo(HudFormat.CollectGoalLabel(TileType.Yellow)));
            Assert.That(color.textInfo.characterCount, Is.EqualTo("COLLECT · YELLOW".Length));
            Assert.That(color.textInfo.characterInfo[0].color, Is.EqualTo(new Color32(180, 189, 238, 255)));
            Assert.That(color.textInfo.characterInfo[10].color, Is.EqualTo(new Color32(244, 246, 255, 255)));

            TMP_Text scoreLabel = Text("StatRow/ScoreWell/Label");
            var scoreValue = Text("StatRow/ScoreWell/Value");
            var finalLetter = scoreLabel.textInfo.characterInfo[4];
            var glyph = finalLetter.textElement.glyph.metrics;
            float labelRight = scoreLabel.transform.TransformPoint(new Vector3(
                finalLetter.origin + (glyph.horizontalBearingX + glyph.width) * finalLetter.scale, 0)).x;
            float valueBoxLeft = scoreValue.rectTransform.TransformPoint(new Vector3(scoreValue.rectTransform.rect.xMin, 0)).x;
            Assert.That(valueBoxLeft - labelRight, Is.GreaterThanOrEqualTo(12f),
                $"Rendered SCORE ink needs clearance at {width} u.");
            TestContext.WriteLine($"SCORE ink to reserved value box at {width} u: {valueBoxLeft - labelRight:F2} u");
        }

        [TestCase(792)]
        [TestCase(1008)]
        public void Readouts_FitOneAndTwoDigitsAndReflowAcrossNineToTen(int width)
        {
            root.sizeDelta = new Vector2(width, 440);
            var readout = Rect("LevelRow/Readout");
            var label = Text("LevelRow/Readout/Label");
            var number = Text("LevelRow/Readout/Number");
            var levelTotal = Text("LevelRow/Readout/Total");
            var color = Text("MissionWell/MissionText/CollectColour");
            var goalRow = Rect("MissionWell/MissionText/CountRow");
            var count = Text("MissionWell/MissionText/CountRow/Count");
            var total = Text("MissionWell/MissionText/CountRow/Total");
            var remaining = Text("MissionWell/MissionText/CountRow/Remaining");
            float widthAtNine = 0;
            float goalTotalAtNine = 0;
            float widthAtOne = 0;
            float goalTotalAtZero = 0;

            foreach (int collected in new[] { 0, 1, 9, 10, 22, 0 })
            {
                if (collected == 10) root.gameObject.SetActive(false);
                stats.ShowLevel(Mathf.Max(collected, 1), collected <= 1 ? 6 : 22);
                var progress = new LevelProgress(23, TileType.Yellow, collected <= 1 ? 25 : 22, 1);
                if (collected > 0)
                    progress.ApplyValidMove(new ResolutionResult(Enumerable.Repeat(TileType.Yellow, collected)));
                stats.Show(progress, TestTiles.SpriteFor(TileType.Yellow));
                if (collected == 10) root.gameObject.SetActive(true);
                Rebuild();
                TestContext.WriteLine($"Collected {collected}, level {number.text}/{levelTotal.text}: readout {readout.rect.width:F2} u");

                Assert.That(Edge(label.rectTransform, false), Is.EqualTo(Edge(readout, false)).Within(.01f));
                Assert.That(Edge(levelTotal.rectTransform, true), Is.EqualTo(Edge(readout, true)).Within(.01f));
                Assert.That(readout.TransformPoint(readout.rect.center).x,
                    Is.EqualTo(readout.parent.TransformPoint(((RectTransform)readout.parent).rect.center).x).Within(.01f));
                Assert.That(Edge(number.rectTransform, false) - Edge(label.rectTransform, true), Is.EqualTo(14).Within(.01f));
                Assert.That(Edge(levelTotal.rectTransform, false) - Edge(number.rectTransform, true), Is.EqualTo(10).Within(.01f));
                Assert.That(Edge(count.rectTransform, false), Is.EqualTo(Edge(color.rectTransform, false)).Within(.01f));
                Assert.That(Edge(total.rectTransform, false) - Edge(count.rectTransform, true), Is.EqualTo(10).Within(.01f));
                Assert.That(Edge(remaining.rectTransform, true), Is.EqualTo(Edge(goalRow, true)).Within(.01f));
                Assert.That(Edge(remaining.rectTransform, false) - Edge(total.rectTransform, true), Is.GreaterThanOrEqualTo(12f));
                CompactHudViewTests.AssertSameBaseline(number, levelTotal);
                CompactHudViewTests.AssertSameBaseline(count, total);
                CompactHudViewTests.AssertSameBaseline(count, remaining);
                foreach (var text in new[] { number, levelTotal, count, total, remaining })
                {
                    Assert.That(text.isTextOverflowing, Is.False, text.name);
                    CompactHudViewTests.AssertVisibleInkInside(text, text.rectTransform);
                }

                if (collected == 0)
                {
                    if (widthAtOne == 0)
                    {
                        widthAtOne = readout.rect.width;
                        goalTotalAtZero = Edge(total.rectTransform, false);
                    }
                    else
                    {
                        Assert.That(readout.rect.width, Is.EqualTo(widthAtOne).Within(.01f));
                        Assert.That(Edge(total.rectTransform, false), Is.EqualTo(goalTotalAtZero).Within(.01f));
                    }
                }
                if (collected == 9)
                {
                    widthAtNine = readout.rect.width;
                    goalTotalAtNine = Edge(total.rectTransform, false);
                }
                if (collected == 10)
                {
                    Assert.That(readout.rect.width, Is.GreaterThan(widthAtNine));
                    Assert.That(Edge(total.rectTransform, false), Is.GreaterThan(goalTotalAtNine));
                }
            }
        }

        [TestCase(0, "30 to go")]
        [TestCase(1, "29 to go")]
        [TestCase(15, "15 to go")]
        [TestCase(30, "Goal complete!")]
        public void Fill_FollowsRealProgressAtMinimumWidth(int collected, string remaining)
        {
            root.sizeDelta = new Vector2(792, 440);
            var progress = new LevelProgress(20, TileType.Orange, 30, 100);
            if (collected > 0)
                progress.ApplyValidMove(new ResolutionResult(Enumerable.Repeat(TileType.Orange, collected)));
            stats.Show(progress, TestTiles.SpriteFor(TileType.Orange));
            Rebuild();
            var fill = Rect("MissionWell/MissionText/ProgressBar/Fill").GetComponent<Image>();
            float fraction = collected / 30f;
            Assert.That(fill.enabled, Is.EqualTo(collected > 0));
            Assert.That(fill.rectTransform.anchorMax, Is.EqualTo(new Vector2(fraction, 1)));
            Assert.That(fill.rectTransform.rect.width, Is.EqualTo(504 * fraction).Within(.001f));
            Assert.That(fill.rectTransform.rect.height, Is.EqualTo(24));
            Assert.That(Text("MissionWell/MissionText/CountRow/Remaining").text, Is.EqualTo(remaining));
            if (collected > 0)
                Assert.That(fill.canvasRenderer.GetMesh().vertexCount, Is.GreaterThan(0));
            stats.Show(new LevelProgress(20, TileType.Red, 30, 100), TestTiles.SpriteFor(TileType.Red));
            Assert.That(fill.enabled, Is.False);
            Assert.That(fill.rectTransform.anchorMax.x, Is.Zero);
        }

        [Test]
        public void Prefabs_UseTheIntendedBindingsArtAndMaterial()
        {
            var compact = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/CompactHud.prefab");
            compact.GetComponent<HudStatsView>().ValidateConfiguration();
            var bindings = new SerializedObject(stats);
            Assert.That(bindings.FindProperty("goalColorText").objectReferenceValue,
                Is.SameAs(Text("MissionWell/MissionText/CollectColour")));
            Assert.That(bindings.FindProperty("goalRemainingText").objectReferenceValue,
                Is.SameAs(Text("MissionWell/MissionText/CountRow/Remaining")));
            Assert.That(root.GetComponentsInChildren<Canvas>(true), Is.Empty);
            Assert.That(root.GetComponentsInChildren<HorizontalLayoutGroup>(true).Length, Is.EqualTo(3));
            Assert.That(Rect("LevelRow/Readout").GetComponent<HorizontalLayoutGroup>(), Is.Not.Null);
            Assert.That(Rect("MissionWell/MissionText/CountRow").GetComponent<HorizontalLayoutGroup>(), Is.Not.Null);
            Assert.That(root.GetComponentsInChildren<ContentSizeFitter>(true), Is.Empty);
            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
                Assert.That(graphic.raycastTarget, Is.False, graphic.name);
            AssertRegularSprite("Shell", "HudShell");
            AssertRegularSprite("ShellShadow", "HudShellShadow");
            AssertRegularSprite("Content/MissionWell", "MissionWell");
            AssertRegularSprite("Content/StatRow/MovesWell", "StatWell");
            AssertRegularSprite("Content/StatRow/ScoreWell", "StatWell");
            AssertRegularSprite("Content/MissionWell/MissionText/ProgressBar/Track", "GoalTrack");
            AssertRegularSprite("Content/MissionWell/MissionText/ProgressBar/Fill", "GoalFill");
            Assert.That(root.Find("ShellShadow").GetComponent<RectTransform>().offsetMin, Is.EqualTo(new Vector2(-84, -112)));
            Assert.That(root.Find("ShellShadow").GetComponent<RectTransform>().offsetMax, Is.EqualTo(new Vector2(84, 56)));

            var count = Text("MissionWell/MissionText/CountRow/Count");
            var semibold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Fredoka/Fredoka-SemiBold SDF.asset");
            var preset = AssetDatabase.LoadAssetAtPath<Material>("Assets/Fonts/Fredoka/Fredoka-SemiBold Goal Count Shadow.mat");
            Assert.That(count.font, Is.SameAs(semibold));
            Assert.That(count.fontSharedMaterial, Is.SameAs(preset));
            Assert.That(preset, Is.Not.SameAs(semibold.material));
            Assert.That(preset.mainTexture, Is.SameAs(semibold.atlasTexture));
            Assert.That(preset.IsKeywordEnabled("UNDERLAY_ON"), Is.True);
            Assert.That(semibold.material.IsKeywordEnabled("UNDERLAY_ON"), Is.False);
            Assert.That(preset.GetColor("_UnderlayColor"), Is.EqualTo(new Color(0, 0, 0, .25f)));
            float y = preset.GetFloat("_UnderlayOffsetY") * preset.GetFloat("_ScaleRatioC")
                * preset.GetFloat("_GradientScale") * count.fontSize / semibold.faceInfo.pointSize * semibold.faceInfo.scale;
            Assert.That(y, Is.EqualTo(-3f).Within(.01f));
        }

        private void AssertRegularSprite(string path, string filename)
        {
            var image = root.Find(path).GetComponent<Image>();
            Assert.That(image.sprite, Is.SameAs(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Hud/Regular/" + filename + ".png")));
            Assert.That(image.type, Is.EqualTo(Image.Type.Sliced));
            Assert.That(image.pixelsPerUnitMultiplier, Is.EqualTo(1));
            Assert.That(image.pixelsPerUnit, Is.EqualTo(2));
        }

        private RectTransform Rect(string path) => (RectTransform)root.Find("Content/" + path);
        private TMP_Text Text(string path) => Rect(path).GetComponent<TMP_Text>();
        private static float Edge(RectTransform rect, bool right) =>
            rect.TransformPoint(new Vector3(right ? rect.rect.xMax : rect.rect.xMin, 0)).x;

        private void Rebuild()
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
            foreach (var text in root.GetComponentsInChildren<TMP_Text>()) text.ForceMeshUpdate();
            Canvas.ForceUpdateCanvases();
        }
    }
}
#endif
