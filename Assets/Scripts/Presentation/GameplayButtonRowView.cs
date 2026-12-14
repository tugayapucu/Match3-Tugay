using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.Presentation
{
    public sealed class GameplayButtonRowView : MonoBehaviour
    {
        private const float MinTouchHeight = 144f;

        [Serializable]
        private struct Artwork
        {
            public Sprite normal, highlighted, pressed, disabled, shadow;

            public void Validate(HudTier tier)
            {
                if (!normal || !highlighted || !pressed || !disabled || !shadow)
                    throw new InvalidOperationException($"Assign all five {tier} gameplay button sprites.");
            }
        }

        [Serializable]
        private struct Control
        {
            public Button button;
            public Image surface, shadow;
            public TMP_Text label;

            public void Validate(RectTransform expected)
            {
                if (!button || button.transform != expected || !surface || !shadow || !label ||
                    surface == shadow || surface.transform.parent != expected ||
                    shadow.transform.parent != expected || label.transform.parent != expected ||
                    button.targetGraphic != surface)
                    throw new InvalidOperationException($"Invalid gameplay graphics or button for {expected.name}.");
            }

            public void Apply(Artwork art, float fontSize, bool compactTier, Vector4 raycastPadding)
            {
                float lip = compactTier ? 10f : 12f;
                float margin = compactTier ? 36f : 42f;
                float drop = compactTier ? 12f : 14f;
                shadow.sprite = art.shadow;
                shadow.rectTransform.offsetMin = new Vector2(-margin, -margin - drop);
                shadow.rectTransform.offsetMax = new Vector2(margin, margin - drop);
                label.rectTransform.offsetMin = new Vector2(0f, lip);
                label.rectTransform.offsetMax = Vector2.zero;
                label.fontSizeMax = fontSize;
                label.characterSpacing = compactTier ? 0f : 2f;

                surface.sprite = art.normal;
                surface.raycastPadding = raycastPadding;
                button.spriteState = new SpriteState
                {
                    highlightedSprite = art.highlighted,
                    selectedSprite = art.highlighted,
                    pressedSprite = art.pressed,
                    disabledSprite = art.disabled
                };
            }
        }

        [SerializeField] private Artwork compact, regular, tall;
        [SerializeField] private Control menu, restart;

        public void ValidateConfiguration(RectTransform menuButton, RectTransform restartButton)
        {
            if (menuButton == restartButton || menuButton.parent != transform || restartButton.parent != transform)
                throw new InvalidOperationException("Assign the gameplay row containing both distinct buttons.");
            menu.Validate(menuButton);
            restart.Validate(restartButton);
            compact.Validate(HudTier.Compact);
            regular.Validate(HudTier.Regular);
            tall.Validate(HudTier.Tall);
        }

        public void ApplyTier(HudTier tier)
        {
            var (art, fontSize) = tier switch
            {
                HudTier.Compact => (compact, 46f),
                HudTier.Regular => (regular, 50f),
                HudTier.Tall => (tall, 52f),
                _ => throw new ArgumentOutOfRangeException(nameof(tier))
            };
            float padding = Mathf.Max(0f, (MinTouchHeight - HudTierLayout.Metrics(tier).ButtonHeight) / 2f);
            var raycastPadding = new Vector4(0f, -padding, 0f, -padding);
            menu.Apply(art, fontSize, tier == HudTier.Compact, raycastPadding);
            restart.Apply(art, fontSize, tier == HudTier.Compact, raycastPadding);
        }
    }
}
