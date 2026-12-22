using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Match3.Presentation.Tests
{
    // Step 18.6.3d: the GALACTIC BONUS bar on its own, with fixture texts, button and layout sources.
    public class VictoryCelebrationViewTests
    {
        private TestCelebrationView celebration;

        [SetUp]
        public void SetUp()
        {
            celebration = TestCelebrationView.Create();
            celebration.TopBar.sizeDelta = new Vector2(1008f, 440f);
            celebration.ButtonRow.anchoredPosition = new Vector2(0f, 72f);
            celebration.ButtonRow.sizeDelta = new Vector2(720f, 136f);
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.Destroy(celebration.Root);
        }

        [TestCase(5, 0, "+5 Beams")]
        [TestCase(1, 0, "+1 Beam")]
        [TestCase(12, 18, "+12 Beams · +1800 points")]
        [TestCase(3, 1, "+3 Beams · +100 points")]
        [TestCase(0, 2, "+200 points")]
        [TestCase(0, 0, "Remaining specials fire")]
        public void DetailText_NamesOnlyTheRewardsThatApply(int beams, int unconverted, string expected)
        {
            Assert.That(VictoryCelebrationView.DetailText(beams, unconverted), Is.EqualTo(expected));
        }

        [Test]
        public void DetailText_RejectsNegativeCounts_AndNeverOverflows()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => VictoryCelebrationView.DetailText(-1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => VictoryCelebrationView.DetailText(0, -1));
            Assert.That(VictoryCelebrationView.DetailText(0, int.MaxValue), Is.EqualTo("+214748364700 points"));
        }

        [UnityTest]
        public IEnumerator Show_ReplacesTheButtonRow_FollowsItsLayout_AndHideRestoresIt()
        {
            int skips = 0;
            celebration.View.Show(4, 0, () => skips++);

            Assert.That(celebration.View.IsShowing, Is.True);
            Assert.That(celebration.Content.gameObject.activeSelf, Is.True);
            Assert.That(celebration.Title.text, Is.EqualTo(VictoryCelebrationView.Title));
            Assert.That(celebration.Detail.text, Is.EqualTo("+4 Beams"));
            Assert.That(celebration.Content.anchoredPosition, Is.EqualTo(new Vector2(0f, 72f)));
            Assert.That(celebration.Content.sizeDelta, Is.EqualTo(new Vector2(1008f, 136f)));
            Assert.That(celebration.GameplayControls.alpha, Is.Zero);
            Assert.That(celebration.GameplayControls.interactable || celebration.GameplayControls.blocksRaycasts, Is.False);
            Assert.That(celebration.Skip.interactable, Is.True);

            // A tier change while showing: the bar follows in the same frame's LateUpdate.
            celebration.TopBar.sizeDelta = new Vector2(832f, 700f);
            celebration.ButtonRow.anchoredPosition = new Vector2(0f, 120f);
            celebration.ButtonRow.sizeDelta = new Vector2(760f, 144f);
            yield return null;
            Assert.That(celebration.Content.anchoredPosition, Is.EqualTo(new Vector2(0f, 120f)));
            Assert.That(celebration.Content.sizeDelta, Is.EqualTo(new Vector2(832f, 144f)));

            celebration.View.Hide();
            Assert.That(celebration.View.IsShowing, Is.False);
            Assert.That(celebration.Content.gameObject.activeSelf, Is.False);
            Assert.That(celebration.GameplayControls.alpha, Is.EqualTo(1f));
            Assert.That(celebration.GameplayControls.interactable && celebration.GameplayControls.blocksRaycasts, Is.True);
            celebration.View.Hide();
            Assert.That(celebration.Content.gameObject.activeSelf, Is.False, "Hide is safe to repeat.");
            Assert.That(skips, Is.Zero);
        }

        // 628 u is the bar at the 700 u SafeArea (regular geometry); 472 u is the bar at the 544 u SafeArea (narrow).
        [UnityTest]
        public IEnumerator NarrowBar_NarrowsSkipToTheButtonMinimum_AndTightensSpacing_ThenRestoresTheRegularGeometry()
        {
            var skip = (RectTransform)celebration.Skip.transform;
            skip.sizeDelta = new Vector2(268f, 112f);
            celebration.TopBar.sizeDelta = new Vector2(628f, 112f);
            celebration.View.Show(12, 18, () => { });
            AssertBarGeometry(VictoryCelebrationView.SkipWidth, VictoryCelebrationView.Gap, VictoryCelebrationView.TextInset);

            celebration.TopBar.sizeDelta = new Vector2(472f, 112f);
            yield return null;
            Assert.That(celebration.Content.sizeDelta.x, Is.EqualTo(472f));
            AssertBarGeometry(HudTierLayout.MinButtonWidth, VictoryCelebrationView.NarrowGap, VictoryCelebrationView.NarrowTextInset);
            Assert.That(skip.sizeDelta.y, Is.EqualTo(112f), "Skip keeps its height, and so its 144 u touch target.");

            celebration.TopBar.sizeDelta = new Vector2(1008f, 440f);
            yield return null;
            AssertBarGeometry(VictoryCelebrationView.SkipWidth, VictoryCelebrationView.Gap, VictoryCelebrationView.TextInset);
        }

        private void AssertBarGeometry(float skipWidth, float gap, float inset)
        {
            Assert.That(((RectTransform)celebration.Skip.transform).sizeDelta.x, Is.EqualTo(skipWidth));
            Assert.That(celebration.Banner.offsetMax.x, Is.EqualTo(-(skipWidth + gap)));
            foreach (var text in new[] { celebration.Title.rectTransform, celebration.Detail.rectTransform })
            {
                Assert.That(text.offsetMin.x, Is.EqualTo(inset), text.name);
                Assert.That(text.offsetMax.x, Is.EqualTo(-inset), text.name);
            }
        }

        [Test]
        public void SkipButton_RequestsOncePerShowing_AndNothingWhileHidden()
        {
            int skips = 0;
            celebration.Skip.onClick.Invoke();
            Assert.That(skips, Is.Zero, "A click while hidden reaches nothing.");

            celebration.View.Show(2, 0, () => skips++);
            celebration.Skip.onClick.Invoke();
            Assert.That(skips, Is.EqualTo(1));
            Assert.That(celebration.Skip.interactable, Is.False, "The button stops accepting presses at once.");
            celebration.Skip.onClick.Invoke();
            celebration.View.RequestSkip();
            Assert.That(skips, Is.EqualTo(1), "Repeated requests are harmless.");

            celebration.View.Hide();
            celebration.View.RequestSkip();
            Assert.That(skips, Is.EqualTo(1));

            celebration.View.Show(0, 0, () => skips++);
            Assert.That(celebration.Skip.interactable, Is.True, "Each celebration gets one fresh Skip.");
            celebration.View.RequestSkip();
            Assert.That(skips, Is.EqualTo(2));
        }

        [Test]
        public void Show_RejectsInvalidInput_WithoutShowingAnything()
        {
            Assert.Throws<ArgumentNullException>(() => celebration.View.Show(1, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => celebration.View.Show(-1, 0, () => { }));
            Assert.That(celebration.View.IsShowing, Is.False);
            Assert.That(celebration.Content.gameObject.activeSelf, Is.False);
            Assert.That(celebration.GameplayControls.alpha, Is.EqualTo(1f));

            typeof(VictoryCelebrationView).GetField("skipButton",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(celebration.View, null);
            Assert.Throws<InvalidOperationException>(() => celebration.View.ValidateConfiguration());
            Assert.Throws<InvalidOperationException>(() => celebration.View.Show(1, 0, () => { }));
            Assert.That(celebration.View.IsShowing, Is.False);
            Assert.That(celebration.Content.gameObject.activeSelf, Is.False);
        }
    }
}
