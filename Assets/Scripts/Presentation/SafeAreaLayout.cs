using System;
using UnityEngine;

namespace Match3.Presentation
{
    // Fits the HUD and shared bottom buttons to the device's usable screen area.
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaLayout : MonoBehaviour
    {
        [SerializeField] private RectTransform topBar;
        [SerializeField] private RectTransform compactRoot;
        [SerializeField] private RectTransform compactContent;
        [SerializeField] private RectTransform regularRoot;
        [SerializeField] private RectTransform tallRoot;
        [SerializeField] private RectTransform bottomControls;
        [SerializeField] private RectTransform menuButton;
        [SerializeField] private RectTransform restartButton;
        [SerializeField] private GameplayButtonRowView buttonRow;
        // The board's side margin, which BoardCameraFitter uses. The HUD has its own (HudTierLayout.HudSideMargin).
        [SerializeField] private float sideMargin = 48f;

        private RectTransform safeAreaRoot;
        private Canvas canvas;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private float lastScaleFactor;
        private bool hasLayout;

        // Step 4 can use these same on-screen UI edges when fitting the camera.
        public RectTransform SafeAreaRoot => safeAreaRoot;
        public RectTransform TopBar => topBar;
        public RectTransform BottomControls => bottomControls;
        public float SideMargin => sideMargin;
        public const float BoardControlGap = 32f;
        public int LayoutVersion { get; private set; }

        private void Awake()
        {
            safeAreaRoot = GetComponent<RectTransform>();
            canvas = GetComponentInParent<Canvas>();
            if (canvas == null || topBar == null || bottomControls == null)
            {
                throw new InvalidOperationException("Assign a Canvas, TopBar and BottomControls to SafeAreaLayout.");
            }

            if (compactRoot == null || regularRoot == null || tallRoot == null
                || compactRoot == regularRoot || compactRoot == tallRoot || regularRoot == tallRoot
                || compactRoot.parent != topBar || regularRoot.parent != topBar || tallRoot.parent != topBar)
            {
                throw new InvalidOperationException("Assign distinct Compact, Regular and Tall HUD roots under TopBar to SafeAreaLayout.");
            }

            if (compactContent == null || compactContent.parent != compactRoot)
            {
                throw new InvalidOperationException("Assign the content directly under CompactHud to SafeAreaLayout.");
            }

            // The buttons are sized here but must sit in the row the fitter reads, or the board could overlap them.
            if (menuButton == null || restartButton == null
                || menuButton.parent != bottomControls || restartButton.parent != bottomControls)
            {
                throw new InvalidOperationException("Assign the Menu and Restart buttons inside BottomControls to SafeAreaLayout.");
            }
            if (!buttonRow)
                throw new InvalidOperationException("Assign the gameplay button row to SafeAreaLayout.");
            buttonRow.ValidateConfiguration(menuButton, restartButton);
        }

        private void OnEnable()
        {
            RefreshIfNeeded();
        }

        private void Update()
        {
            // Screen dimensions, insets and Canvas scale usually stay unchanged; only readjust when one changes.
            RefreshIfNeeded();
        }

        private void RefreshIfNeeded()
        {
            var screenSize = new Vector2Int(Screen.width, Screen.height);
            Rect safeArea = Screen.safeArea;
            float scaleFactor = canvas.scaleFactor;
            if (screenSize.x <= 0 || screenSize.y <= 0 || scaleFactor <= 0f)
            {
                return;
            }

            if (hasLayout && lastScreenSize == screenSize && lastSafeArea == safeArea
                && Mathf.Approximately(lastScaleFactor, scaleFactor))
            {
                return;
            }

            ApplyLayout(safeArea, screenSize, scaleFactor);
        }

        // The same calculation can be checked with simulated notch and gesture-bar rectangles.
        public void ApplyLayout(Rect safeArea, Vector2Int screenSize, float scaleFactor)
        {
            if (screenSize.x <= 0 || screenSize.y <= 0 || scaleFactor <= 0f
                || float.IsNaN(scaleFactor) || float.IsInfinity(scaleFactor)
                || safeArea.width < 0f || safeArea.height < 0f
                || safeArea.xMin < 0f || safeArea.yMin < 0f
                || safeArea.xMax > screenSize.x || safeArea.yMax > screenSize.y)
            {
                throw new ArgumentOutOfRangeException(nameof(safeArea), "Safe area must fit inside a positive screen and Canvas scale.");
            }

            safeAreaRoot.anchorMin = new Vector2(safeArea.xMin / screenSize.x, safeArea.yMin / screenSize.y);
            safeAreaRoot.anchorMax = new Vector2(safeArea.xMax / screenSize.x, safeArea.yMax / screenSize.y);
            safeAreaRoot.offsetMin = Vector2.zero;
            safeAreaRoot.offsetMax = Vector2.zero;

            Vector2 safeSize = safeArea.size / scaleFactor;
            HudTierMetrics tier = HudTierLayout.Metrics(HudTierLayout.Select(safeSize, sideMargin));
            bool useCompact = tier.Tier == HudTier.Compact;
            float hudWidth;
            if (useCompact)
            {
                CompactHudGeometry hud = HudTierLayout.CompactHud(safeSize, sideMargin);
                hudWidth = hud.Width;
                // Only the content scales. Explicitly assign 1 on recovery from a narrow SafeArea.
                compactContent.sizeDelta = new Vector2(hud.ContentWidth, tier.HudHeight);
                compactContent.localScale = new Vector3(hud.ContentScale, hud.ContentScale, 1f);
            }
            else
            {
                hudWidth = HudTierLayout.HudWidth(safeSize.x);
            }
            ControlsGeometry row = HudTierLayout.FitControls(tier.Tier, safeSize.x);

            topBar.anchoredPosition = new Vector2(0f, -tier.TopOffset);
            topBar.sizeDelta = new Vector2(hudWidth, tier.HudHeight);

            // The scene anchors Menu to the row's left edge and Restart to its right edge, so the gap is what
            // remains between them.
            bottomControls.anchoredPosition = new Vector2(0f, tier.BottomOffset);
            bottomControls.sizeDelta = new Vector2(row.RowWidth, row.ButtonHeight);
            var buttonSize = new Vector2(row.ButtonWidth, row.ButtonHeight);
            menuButton.sizeDelta = buttonSize;
            restartButton.sizeDelta = buttonSize;
            buttonRow.ApplyTier(tier.Tier);

            RectTransform selected = tier.Tier switch
            {
                HudTier.Compact => compactRoot,
                HudTier.Regular => regularRoot,
                HudTier.Tall => tallRoot,
                _ => throw new InvalidOperationException("The selected HUD tier has no root."),
            };
            if (compactRoot != selected) compactRoot.gameObject.SetActive(false);
            if (regularRoot != selected) regularRoot.gameObject.SetActive(false);
            if (tallRoot != selected) tallRoot.gameObject.SetActive(false);
            selected.gameObject.SetActive(true);

            lastSafeArea = safeArea;
            lastScreenSize = screenSize;
            lastScaleFactor = scaleFactor;
            hasLayout = true;
            LayoutVersion++;
        }
    }
}
