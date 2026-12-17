using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.Presentation
{
    // One full-screen dimmer and one SafeArea card, shared by both settings entry points.
    public sealed class SettingsView : MonoBehaviour
    {
        [SerializeField] private LayoutElement card;
        [SerializeField] private Button soundButton;
        [SerializeField] private TMP_Text soundLabel;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text closeLabel;

        private Action onSoundRequested;
        private Action onMainMenuRequested;
        private Action onCloseRequested;

        public void Initialize(Action onSoundRequested, Action onMainMenuRequested, Action onCloseRequested)
        {
            if (!card || !soundButton || !soundLabel || !mainMenuButton || !closeButton || !closeLabel)
                throw new InvalidOperationException("Assign the Settings card, buttons and labels before initializing.");

            this.onSoundRequested = onSoundRequested ?? throw new ArgumentNullException(nameof(onSoundRequested));
            this.onMainMenuRequested = onMainMenuRequested ?? throw new ArgumentNullException(nameof(onMainMenuRequested));
            this.onCloseRequested = onCloseRequested ?? throw new ArgumentNullException(nameof(onCloseRequested));
        }

        private void Awake()
        {
            soundButton.onClick.AddListener(HandleSoundClicked);
            mainMenuButton.onClick.AddListener(HandleMainMenuClicked);
            closeButton.onClick.AddListener(HandleCloseClicked);
        }

        private void OnDestroy()
        {
            if (soundButton) soundButton.onClick.RemoveListener(HandleSoundClicked);
            if (mainMenuButton) mainMenuButton.onClick.RemoveListener(HandleMainMenuClicked);
            if (closeButton) closeButton.onClick.RemoveListener(HandleCloseClicked);
        }

        public void Show(bool fromGameplay, bool? muted)
        {
            // The extra Regular button and spacing add 136 + 20 units to the card.
            card.preferredHeight = fromGameplay ? 596f : 440f;
            mainMenuButton.gameObject.SetActive(fromGameplay);
            closeLabel.text = fromGameplay ? "Resume" : "Close";
            SetSoundState(muted);
            gameObject.SetActive(true);
            card.gameObject.SetActive(true);
        }

        public void SetSoundState(bool? muted)
        {
            soundButton.interactable = muted.HasValue;
            soundLabel.text = muted == true ? "Sound: Off" : "Sound: On";
        }

        public void Hide()
        {
            card.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        private void HandleSoundClicked() => onSoundRequested?.Invoke();
        private void HandleMainMenuClicked() => onMainMenuRequested?.Invoke();
        private void HandleCloseClicked() => onCloseRequested?.Invoke();
    }
}
