using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.Presentation.Tests
{
    // A VictoryCelebrationView with real TMP texts, a real Button and stand-ins for the layout sources, wired the way
    // the scene wires it in the Inspector.
    internal sealed class TestCelebrationView
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;

        public GameObject Root;
        public VictoryCelebrationView View;
        public RectTransform Content;
        public RectTransform Banner;
        public TMP_Text Title;
        public TMP_Text Detail;
        public Button Skip;
        public RectTransform TopBar;
        public RectTransform ButtonRow;
        public CanvasGroup GameplayControls;

        public static TestCelebrationView Create(Transform parent = null)
        {
            var celebration = new TestCelebrationView();
            // Inactive while wiring, so Awake (which hooks the Skip button) sees every reference.
            celebration.Root = new GameObject("TestCelebrationView", typeof(RectTransform));
            celebration.Root.SetActive(false);
            if (parent != null)
            {
                celebration.Root.transform.SetParent(parent, false);
            }

            celebration.TopBar = AddRect(celebration.Root.transform, "TopBar");
            celebration.ButtonRow = AddRect(celebration.Root.transform, "BottomControls");
            celebration.GameplayControls = celebration.ButtonRow.gameObject.AddComponent<CanvasGroup>();
            celebration.Content = AddRect(celebration.Root.transform, "Content");
            celebration.Content.gameObject.SetActive(false);
            // The scene's banner stretches over the bar, left of Skip; its texts stretch over the banner.
            celebration.Banner = AddRect(celebration.Content, "Banner");
            Stretch(celebration.Banner);
            celebration.Title = AddRect(celebration.Banner, "Title").gameObject.AddComponent<TextMeshProUGUI>();
            Stretch(celebration.Title.rectTransform);
            celebration.Detail = AddRect(celebration.Banner, "Detail").gameObject.AddComponent<TextMeshProUGUI>();
            Stretch(celebration.Detail.rectTransform);
            var skip = AddRect(celebration.Content, "Skip");
            skip.gameObject.AddComponent<Image>();
            celebration.Skip = skip.gameObject.AddComponent<Button>();

            celebration.View = celebration.Root.AddComponent<VictoryCelebrationView>();
            Set(celebration.View, "content", celebration.Content);
            Set(celebration.View, "banner", celebration.Banner);
            Set(celebration.View, "titleText", celebration.Title);
            Set(celebration.View, "detailText", celebration.Detail);
            Set(celebration.View, "skipButton", celebration.Skip);
            Set(celebration.View, "topBar", celebration.TopBar);
            Set(celebration.View, "gameplayControls", celebration.GameplayControls);
            celebration.Root.SetActive(true);
            return celebration;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static RectTransform AddRect(Transform parent, string name)
        {
            var rectObject = new GameObject(name, typeof(RectTransform));
            rectObject.transform.SetParent(parent, false);
            return (RectTransform)rectObject.transform;
        }

        private static void Set(VictoryCelebrationView view, string field, object value)
        {
            typeof(VictoryCelebrationView).GetField(field, Fields).SetValue(view, value);
        }
    }
}
