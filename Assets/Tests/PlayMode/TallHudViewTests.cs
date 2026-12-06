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

namespace Match3.Presentation.Tests
{
    public class TallHudViewTests
    {
        private const string FontPath = "Assets/Fonts/Fredoka/";
        private const string Mission = "Content/MissionWell/MissionText/";
        private const string Readout = "Content/LevelRow/Readout/";
        private GameObject canvasObject;
        private RectTransform root;
        private HudStatsView stats;

        [SetUp]
        public void SetUp()
        {
            canvasObject = new GameObject("TallTestCanvas", typeof(RectTransform), typeof(Canvas));
            canvasObject.GetComponent<Canvas>().referencePixelsPerUnit = 100;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/TallHud.prefab");
            Assert.That(prefab, Is.Not.Null);
            root = Object.Instantiate(prefab, canvasObject.transform).GetComponent<RectTransform>();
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

        [TestCase(832)]
        [TestCase(1008)]
        public void TextFitsAndReadoutsReflowAcrossDigitChanges(int width)
        {
            root.sizeDelta = new Vector2(width, 700);
            var collect = Text(Mission + "CollectColour");
            var count = Text(Mission + "CountRow/Count");
            var target = Text(Mission + "CountRow/Total");
            var number = Text(Readout + "Number");
            var levelTotal = Text(Readout + "Total");
            var levelLabel = Text(Readout + "Label");
            var readout = Rect("Content/LevelRow/Readout");
            var countRow = Rect(Mission + "CountRow");
            float originalLevelWidth = 0, originalCountWidth = 0, levelAtNine = 0, countAtNine = 0;

            // Update the two-digit value while hidden, as when another layout is selected.
            foreach (int value in new[] { 0, 1, 9, 10, 22, 0 })
            {
                if (value == 10) root.gameObject.SetActive(false);
                stats.ShowLevel(Mathf.Max(value, 1), value <= 1 ? 6 : 22);
                stats.Show(Progress(TileType.Yellow, value, value <= 1 ? 25 : 22), TestTiles.SpriteFor(TileType.Yellow));
                if (value == 10) root.gameObject.SetActive(true);
                Text("Content/StatRow/ScoreWell/Value").text = "222222";
                if (value == 22) Text("Content/StatRow/MovesWell/Value").text = "22";
                Rebuild();

                foreach (var text in root.GetComponentsInChildren<TMP_Text>())
                {
                    float lineHeight = text.font.faceInfo.lineHeight * text.fontSize
                        / text.font.faceInfo.pointSize * text.font.faceInfo.scale;
                    Assert.That(text.rectTransform.rect.height, Is.GreaterThanOrEqualTo(lineHeight), text.name);
                    Assert.That(text.isTextOverflowing, Is.False, text.name);
                    Assert.That(text.textInfo.lineCount, Is.EqualTo(1), text.name);
                    CompactHudViewTests.AssertVisibleInkInside(text, text.rectTransform);
                    CompactHudViewTests.AssertVisibleInkInside(text, root);
                }
                CompactHudViewTests.AssertSameBaseline(number, levelTotal);
                CompactHudViewTests.AssertSameBaseline(levelLabel, number);
                CompactHudViewTests.AssertSameBaseline(count, target);
                CompactHudViewTests.AssertVisibleInkInside(count, countRow);
                CompactHudViewTests.AssertVisibleInkInside(target, countRow);
                AssertCountClearance(collect, count, target);
                Assert.That(readout.TransformPoint(readout.rect.center).x,
                    Is.EqualTo(readout.parent.TransformPoint(Vector3.zero).x).Within(.01f));
                Assert.That(Edge(number.rectTransform, false) - Edge(levelLabel.rectTransform, true), Is.EqualTo(18f).Within(.01f));
                Assert.That(Edge(levelTotal.rectTransform, false) - Edge(number.rectTransform, true), Is.EqualTo(18f).Within(.01f));
                Assert.That(Edge(count.rectTransform, false), Is.EqualTo(Edge(collect.rectTransform, false)).Within(.01f));
                Assert.That(Edge(target.rectTransform, false) - Edge(count.rectTransform, true), Is.EqualTo(16f).Within(.01f));

                if (value == 0 && originalLevelWidth == 0)
                {
                    originalLevelWidth = readout.rect.width;
                    originalCountWidth = count.rectTransform.rect.width;
                }
                else if (value == 0)
                {
                    Assert.That(readout.rect.width, Is.EqualTo(originalLevelWidth).Within(.01f));
                    Assert.That(count.rectTransform.rect.width, Is.EqualTo(originalCountWidth).Within(.01f));
                }
                if (value == 9)
                {
                    levelAtNine = readout.rect.width;
                    countAtNine = count.rectTransform.rect.width;
                }
                if (value == 10)
                {
                    Assert.That(readout.rect.width, Is.GreaterThan(levelAtNine));
                    Assert.That(count.rectTransform.rect.width, Is.GreaterThan(countAtNine));
                }
            }
            stats.Show(Progress(TileType.Orange, 22, 22), TestTiles.SpriteFor(TileType.Orange));
            Rebuild();
            CompactHudViewTests.AssertVisibleInkInside(collect, collect.rectTransform);
            Assert.That(collect.isTextOverflowing, Is.False);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(12)]
        [TestCase(30)]
        public void FillUsesTheRealFraction(int collected)
        {
            root.sizeDelta = new Vector2(832, 700);
            var progress = Progress(TileType.Blue, collected, 30);
            stats.Show(progress, TestTiles.SpriteFor(TileType.Blue));
            Rebuild();
            var fill = Rect(Mission + "ProgressBar/Fill").GetComponent<Image>();
            float fraction = collected / 30f;
            Assert.That(fill.enabled, Is.EqualTo(collected > 0));
            Assert.That(fill.rectTransform.anchorMax.x, Is.EqualTo(fraction));
            Assert.That(fill.rectTransform.rect.width, Is.EqualTo(416f * fraction).Within(.01f));
            Assert.That(Text(Mission + "Remaining").text, Is.EqualTo(HudFormat.GoalRemaining(collected, 30)));
        }

        [Test]
        public void PrefabWiresTallSpritesGeometryAndLocalCountMaterial()
        {
            root.sizeDelta = new Vector2(832, 700);
            Rebuild();
            AssertRow("Content/LevelRow", 30, 100);
            AssertRow("Content/MissionWell", 150, 324);
            AssertRow("Content/StatRow", 494, 176);
            Assert.That(Rect("Content/StatRow/ScoreWell").rect.width, Is.EqualTo(374));
            Assert.That(Rect(Mission + "ProgressBar").rect.size, Is.EqualTo(new Vector2(416, 32)));
            Assert.That(Rect("Content/MissionWell/GoalIcon").rect.size, Is.EqualTo(new Vector2(184, 184)));
            Assert.That(Rect("Content/MissionWell/GoalHalo").rect.size, Is.EqualTo(new Vector2(216, 216)));
            Assert.That(Rect("ShellShadow").offsetMin, Is.EqualTo(new Vector2(-84, -112)));
            Assert.That(Rect("ShellShadow").offsetMax, Is.EqualTo(new Vector2(84, 56)));
            Assert.That(root.GetComponentsInChildren<Canvas>(true), Is.Empty);
            Assert.That(root.GetComponentsInChildren<ContentSizeFitter>(true), Is.Empty);
            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
                Assert.That(graphic.raycastTarget, Is.False, graphic.name);
            var bindings = new SerializedObject(stats);
            Assert.That(bindings.FindProperty("goalColorText").objectReferenceValue, Is.SameAs(Text(Mission + "CollectColour")));
            Assert.That(bindings.FindProperty("goalRemainingText").objectReferenceValue, Is.SameAs(Text(Mission + "Remaining")));
            AssertSprite("Shell", "Tall/HudShell", Image.Type.Sliced);
            AssertSprite("ShellShadow", "Tall/HudShellShadow", Image.Type.Sliced);
            AssertSprite("Content/MissionWell", "Tall/MissionWell", Image.Type.Sliced);
            AssertSprite("Content/MissionWell/GoalHalo", "Tall/GoalHalo", Image.Type.Simple);
            AssertSprite("Content/MissionWell/GemShadow", "Tall/GemShadow", Image.Type.Simple);
            AssertSprite("Content/StatRow/MovesWell", "Tall/StatWell", Image.Type.Sliced);
            AssertSprite("Content/StatRow/ScoreWell", "Tall/StatWell", Image.Type.Sliced);
            AssertSprite(Mission + "ProgressBar/Track", "Tall/GoalTrack", Image.Type.Sliced);
            AssertSprite(Mission + "ProgressBar/Fill", "Tall/GoalFill", Image.Type.Sliced);
            AssertSprite("Content/LevelRow/LeftRule", "Regular/LevelRule", Image.Type.Simple);
            AssertSprite("Content/LevelRow/RightRule", "Regular/LevelRule", Image.Type.Simple);
            Assert.That(Rect("Content/LevelRow/LeftRule").localScale, Is.EqualTo(Vector3.one));
            Assert.That(Rect("Content/LevelRow/RightRule").localScale, Is.EqualTo(new Vector3(-1, 1, 1)));

            var count = Text(Mission + "CountRow/Count");
            var semibold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath + "Fredoka-SemiBold SDF.asset");
            var tall = AssetDatabase.LoadAssetAtPath<Material>(FontPath + "Fredoka-SemiBold Tall Goal Count Shadow.mat");
            var regular = AssetDatabase.LoadAssetAtPath<Material>(FontPath + "Fredoka-SemiBold Goal Count Shadow.mat");
            Assert.That(count.font, Is.SameAs(semibold));
            Assert.That(count.fontSharedMaterial, Is.SameAs(tall));
            Assert.That(tall, Is.Not.SameAs(semibold.material));
            Assert.That(tall, Is.Not.SameAs(regular));
            Assert.That(tall.mainTexture, Is.SameAs(semibold.atlasTexture));
            Assert.That(tall.IsKeywordEnabled("UNDERLAY_ON"), Is.True);
            Assert.That(semibold.material.IsKeywordEnabled("UNDERLAY_ON"), Is.False);
            Assert.That(tall.GetColor("_UnderlayColor"), Is.EqualTo(new Color(0, 0, 0, .25f)));
            float offset = tall.GetFloat("_UnderlayOffsetY") * tall.GetFloat("_ScaleRatioC")
                * tall.GetFloat("_GradientScale") * count.fontSize / semibold.faceInfo.pointSize * semibold.faceInfo.scale;
            Assert.That(offset, Is.EqualTo(-4f).Within(.01f));
        }

        private void AssertCountClearance(TMP_Text collect, TMP_Text count, TMP_Text target)
        {
            var mission = Rect("Content/MissionWell/MissionText");
            BoundsY(collect, mission, out float labelBottom, out _);
            BoundsY(count, mission, out float countBottom, out float countTop);
            BoundsY(target, mission, out float totalBottom, out float totalTop);
            var track = Rect(Mission + "ProgressBar/Track");
            float trackTop = mission.InverseTransformPoint(track.TransformPoint(0, track.rect.yMax, 0)).y;
            Assert.That(Mathf.Max(countTop, totalTop), Is.LessThan(labelBottom));
            Assert.That(Mathf.Min(countBottom - 4f, totalBottom), Is.GreaterThan(trackTop));
        }

        private static void BoundsY(TMP_Text text, RectTransform space, out float bottom, out float top)
        {
            bottom = float.PositiveInfinity;
            top = float.NegativeInfinity;
            for (int i = 0; i < text.textInfo.characterCount; i++)
            {
                var character = text.textInfo.characterInfo[i];
                if (!character.isVisible) continue;
                var glyph = character.textElement.glyph.metrics;
                float y = character.baseLine + glyph.horizontalBearingY * character.scale;
                top = Mathf.Max(top, space.InverseTransformPoint(text.transform.TransformPoint(0, y, 0)).y);
                bottom = Mathf.Min(bottom, space.InverseTransformPoint(
                    text.transform.TransformPoint(0, y - glyph.height * character.scale, 0)).y);
            }
        }

        private static LevelProgress Progress(TileType color, int collected, int target)
        {
            var progress = new LevelProgress(23, color, target, 100);
            if (collected > 0)
                progress.ApplyValidMove(new ResolutionResult(Enumerable.Repeat(color, collected)));
            return progress;
        }

        private void AssertRow(string path, float top, float height)
        {
            Assert.That(Rect(path).anchoredPosition.y, Is.EqualTo(-top));
            Assert.That(Rect(path).rect.height, Is.EqualTo(height));
            Assert.That(Rect(path).rect.width, Is.EqualTo(772));
        }

        private void AssertSprite(string path, string filename, Image.Type type)
        {
            var image = Rect(path).GetComponent<Image>();
            Assert.That(image.sprite, Is.SameAs(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Hud/" + filename + ".png")));
            Assert.That(image.type, Is.EqualTo(type));
            Assert.That(image.pixelsPerUnitMultiplier, Is.EqualTo(1));
        }

        private RectTransform Rect(string path) => (RectTransform)root.Find(path);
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
