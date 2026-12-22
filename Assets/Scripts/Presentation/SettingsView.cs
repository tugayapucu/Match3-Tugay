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
        [SerializeField] private Button musicButton;
        [SerializeField] private TMP_Text musicLabel;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text closeLabel;

        private Action onSoundRequested;
        private Action onMusicRequested;
        private Action onMainMenuRequested;
        private Action onCloseRequested;

        public void Initialize(Action onSoundRequested, Action onMusicRequested, Action onMainMenuRequested,
            Action onCloseRequested)
        {
            if (!card || !soundButton || !soundLabel || !musicButton || !musicLabel || !mainMenuButton || !closeButton ||
                !closeLabel)
                throw new InvalidOperationException("Assign the Settings card, buttons and labels before initializing.");

            this.onSoundRequested = onSoundRequested ?? throw new ArgumentNullException(nameof(onSoundRequested));
            this.onMusicRequested = onMusicRequested ?? throw new ArgumentNullException(nameof(onMusicRequested));
            this.onMainMenuRequested = onMainMenuRequested ?? throw new ArgumentNullException(nameof(onMainMenuRequested));
            this.onCloseRequested = onCloseRequested ?? throw new ArgumentNullException(nameof(onCloseRequested));
        }

        private void Awake()
        {
            soundButton.onClick.AddListener(HandleSoundClicked);
            musicButton.onClick.AddListener(HandleMusicClicked);
            mainMenuButton.onClick.AddListener(HandleMainMenuClicked);
            closeButton.onClick.AddListener(HandleCloseClicked);
        }

        private void OnDestroy()
        {
            if (soundButton) soundButton.onClick.RemoveListener(HandleSoundClicked);
            if (musicButton) musicButton.onClick.RemoveListener(HandleMusicClicked);
            if (mainMenuButton) mainMenuButton.onClick.RemoveListener(HandleMainMenuClicked);
            if (closeButton) closeButton.onClick.RemoveListener(HandleCloseClicked);
        }

        // A null state means that control is unavailable and shown disabled.
        public void Show(bool fromGameplay, bool? soundMuted, bool? musicMuted)
        {
            // Padding, title, Sound, Music and Close; the gameplay-only button and spacing add 136 + 20 units.
            card.preferredHeight = fromGameplay ? 752f : 596f;
            mainMenuButton.gameObject.SetActive(fromGameplay);
            closeLabel.text = fromGameplay ? "Resume" : "Close";
            SetSoundState(soundMuted);
            SetMusicState(musicMuted);
            gameObject.SetActive(true);
            card.gameObject.SetActive(true);
        }

        public void SetSoundState(bool? muted)
        {
            soundButton.interactable = muted.HasValue;
            soundLabel.text = muted == true ? "Sound: Off" : "Sound: On";
        }

        public void SetMusicState(bool? muted)
        {
            musicButton.interactable = muted.HasValue;
            musicLabel.text = muted == true ? "Music: Off" : "Music: On";
        }

        public void Hide()
        {
            card.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        private void HandleSoundClicked() => onSoundRequested?.Invoke();
        private void HandleMusicClicked() => onMusicRequested?.Invoke();
        private void HandleMainMenuClicked() => onMainMenuRequested?.Invoke();
        private void HandleCloseClicked() => onCloseRequested?.Invoke();
    }
}
