using System;
using System.Globalization;
using Match3.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.Presentation
{
    // The optional Victory Celebration presentation: the GALACTIC BONUS bar. BoardBootstrap celebrates a win only when
    // one is assigned; without it a win shows the outcome at once. Bootstrap shows it when a celebration starts and hides
    // it when the celebration ends, however it ends.
    //
    // While shown, the bar takes the place of the gameplay button row, whose Settings and Restart are refused during a
    // celebration anyway: a banner on the left and one Skip button on the right. The board and the top HUD stay fully
    // visible. The bar copies the row's position and height, and the top HUD's width, every frame it is shown, so it
    // follows SafeAreaLayout's tier and safe area without any layout code of its own.
    //
    // Only the content object is toggled. This component, BoardBootstrap and the flow stay enabled throughout.
    public sealed class VictoryCelebrationView : MonoBehaviour
    {
        public const string Title = "GALACTIC BONUS";

        // The bar's horizontal geometry, in Canvas units. Skip keeps the outcome card's button size, with this gap before
        // it and these side insets inside the banner.
        public const float SkipWidth = 268f;
        public const float Gap = 24f;
        public const float TextInset = 28f;
        // Below this bar width the regular geometry leaves the banner too little room: GALACTIC BONUS needs 234 u at its
        // 28 u regular minimum (measured from the Fredoka asset), plus 56 u of insets and 292 u for Skip and the gap,
        // which is 582 u. Narrower bars (the 544 u SafeArea gives 472 u) narrow Skip to the gameplay buttons' 220 u
        // minimum and tighten the spacing; the text then auto-sizes down to the scene's narrow minimums.
        public const float NarrowBelowWidth = 600f;
        public const float NarrowGap = 16f;
        public const float NarrowTextInset = 16f;

        // Inactive while hidden, so nothing in it can draw or take a raycast.
        [SerializeField] private RectTransform content;
        // The banner holds both texts, to the left of Skip.
        [SerializeField] private RectTransform banner;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private Button skipButton;
        // Layout sources: the top HUD supplies the width, the button row the position and height.
        [SerializeField] private RectTransform topBar;
        // On the gameplay button row. Hidden and non-blocking while the bar is shown, so no two controls overlap.
        [SerializeField] private CanvasGroup gameplayControls;

        private Action onSkipRequested;
        // The layout sources last applied (bar width, row position, row height); NaN forces the next pass.
        private Vector3 appliedLayout = new Vector3(float.NaN, float.NaN, float.NaN);

        public bool IsShowing { get; private set; }

        // Unity calls Awake once, so the listener is added exactly once however many celebrations are shown.
        private void Awake()
        {
            if (skipButton != null)
            {
                skipButton.onClick.AddListener(RequestSkip);
            }
        }

        private void OnDestroy()
        {
            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(RequestSkip);
            }
        }

        private void LateUpdate()
        {
            // After SafeAreaLayout's Update in the same frame, so a tier change never leaves the bar behind.
            if (IsShowing)
            {
                FollowLayout();
            }
        }

        public void ValidateConfiguration()
        {
            if (content == null || banner == null || titleText == null || detailText == null || skipButton == null
                || topBar == null || gameplayControls == null)
            {
                throw new InvalidOperationException(
                    "Assign the celebration content, banner, both texts, the Skip button, the top bar and the gameplay controls group.");
            }

            if (content.parent != transform || banner.parent != content
                || titleText.transform.parent != banner || detailText.transform.parent != banner
                || skipButton.transform.parent != content)
            {
                throw new InvalidOperationException(
                    "The celebration content must be a child of its view, with the banner (holding both texts) and Skip directly inside it.");
            }

            if (!(gameplayControls.transform is RectTransform) || gameplayControls.transform.IsChildOf(content))
            {
                throw new InvalidOperationException("The gameplay controls group must be the button row, outside the celebration.");
            }
        }

        // bonusBeams: the moves converted into Beams. unconvertedMoves: the moves that earn flat points instead.
        public void Show(int bonusBeams, int unconvertedMoves, Action onSkipRequested)
        {
            if (onSkipRequested == null)
            {
                throw new ArgumentNullException(nameof(onSkipRequested));
            }

            ValidateConfiguration();
            // Formatted first, so an invalid value changes nothing on screen.
            string detail = DetailText(bonusBeams, unconvertedMoves);
            titleText.text = Title;
            detailText.text = detail;
            this.onSkipRequested = onSkipRequested;
            IsShowing = true;
            skipButton.interactable = true;
            SetGameplayControlsVisible(false);
            content.gameObject.SetActive(true);
            appliedLayout = new Vector3(float.NaN, float.NaN, float.NaN);
            FollowLayout();
        }

        // Safe to call at any time, including after a failed Show or with references already destroyed.
        public void Hide()
        {
            onSkipRequested = null;
            IsShowing = false;
            if (content != null)
            {
                content.gameObject.SetActive(false);
            }

            if (gameplayControls != null)
            {
                SetGameplayControlsVisible(true);
            }
        }

        // The Skip button's click. One request per showing: the button stops accepting presses at once, and a click
        // while hidden reaches nothing. Android Back skips through the flow instead and needs no button.
        public void RequestSkip()
        {
            Action callback = onSkipRequested;
            if (callback == null)
            {
                return;
            }

            onSkipRequested = null;
            if (skipButton != null)
            {
                skipButton.interactable = false;
            }

            callback();
        }

        // The secondary line. It never offers a zero reward: a celebration that only fires the specials already on the
        // board says so instead.
        public static string DetailText(int bonusBeams, int unconvertedMoves)
        {
            if (bonusBeams < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bonusBeams), bonusBeams, "Bonus Beams cannot be negative.");
            }
            if (unconvertedMoves < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(unconvertedMoves), unconvertedMoves,
                    "Unconverted moves cannot be negative.");
            }

            // long: the text must never overflow, even where LevelProgress would reject the bonus.
            long points = (long)unconvertedMoves * LevelProgress.PointsPerUnconvertedMove;
            string beams = bonusBeams == 1 ? "+1 Beam" : "+" + bonusBeams.ToString(CultureInfo.InvariantCulture) + " Beams";
            string flat = "+" + points.ToString(CultureInfo.InvariantCulture) + " points";
            if (bonusBeams > 0 && points > 0) return beams + " · " + flat;
            if (bonusBeams > 0) return beams;
            if (points > 0) return flat;
            return "Remaining specials fire";
        }

        // Applied only when a source changed, so a steady frame writes nothing and rebuilds nothing.
        private void FollowLayout()
        {
            var row = (RectTransform)gameplayControls.transform;
            float width = topBar.sizeDelta.x;
            var sources = new Vector3(width, row.anchoredPosition.y, row.sizeDelta.y);
            if (sources == appliedLayout)
            {
                return;
            }

            appliedLayout = sources;
            content.anchoredPosition = new Vector2(0f, sources.y);
            content.sizeDelta = new Vector2(width, sources.z);

            bool narrow = width < NarrowBelowWidth;
            float skipWidth = narrow ? HudTierLayout.MinButtonWidth : SkipWidth;
            float gap = narrow ? NarrowGap : Gap;
            float inset = narrow ? NarrowTextInset : TextInset;
            var skip = (RectTransform)skipButton.transform;
            skip.sizeDelta = new Vector2(skipWidth, skip.sizeDelta.y);
            banner.offsetMax = new Vector2(-(skipWidth + gap), banner.offsetMax.y);
            SetSideInsets(titleText.rectTransform, inset);
            SetSideInsets(detailText.rectTransform, inset);
        }

        private static void SetSideInsets(RectTransform text, float inset)
        {
            text.offsetMin = new Vector2(inset, text.offsetMin.y);
            text.offsetMax = new Vector2(-inset, text.offsetMax.y);
        }

        private void SetGameplayControlsVisible(bool visible)
        {
            gameplayControls.alpha = visible ? 1f : 0f;
            gameplayControls.interactable = visible;
            gameplayControls.blocksRaycasts = visible;
        }
    }
}
