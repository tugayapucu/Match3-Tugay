using System;
using Match3.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Match3.Presentation
{
    // Celebrating: a won level's Victory Celebration is running; the outcome follows when it ends.
    public enum GameFlowMode { Uninitialized, MainMenu, Playing, Outcome, Confirmation, Settings, Celebrating }

    // Chooses sessions and navigation; Bootstrap and Core retain all in-level gameplay responsibilities.
    public sealed class GameFlowController : MonoBehaviour
    {
        public const string PrivacyPolicyUrl = "https://tugaykapucu.com/galaxplode/privacy.html";

        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private BoardBootstrap bootstrap;
        [SerializeField] private LevelHudView hud;
        [SerializeField] private MainMenuView mainMenu;
        [SerializeField] private ConfirmationView confirmation;
        [SerializeField] private SettingsView settings;
        // Optional, like Bootstrap's sound effects: without it the Settings Music control is shown unavailable.
        [SerializeField] private GameMusic music;

        private ProgressionStore store;
        private LevelStatus outcome;
        private InputAction backAction;
        private Action<string> openUrl;
        private GameFlowMode settingsOrigin;

        public GameFlowMode Mode { get; private set; }
        public int CurrentLevelIndex { get; private set; } = -1;
        public int Progression { get; private set; }
        public ConfirmationIntent? PendingConfirmation { get; private set; }
        public string MainMenuActionLabel => Progression == 0 ? "Play"
            : Progression == catalog.Count ? "Play Again" : "Continue";

        private void Awake()
        {
            // Keep native Back intercepted: changing this flag during a Back event can also background the new menu.
            if (Application.platform == RuntimePlatform.Android) UnityEngine.Input.backButtonLeavesApp = false;
            backAction = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");
            backAction.performed += HandleBackPerformed;
        }

        private void OnEnable() => backAction.Enable();
        private void OnDisable() => backAction.Disable();
        private void OnDestroy() => backAction?.Dispose();

        private void HandleBackPerformed(InputAction.CallbackContext context) => HandleBack();

        // In-game Back reuses guarded UI commands; only a separate Main Menu Back backgrounds Android.
        public bool HandleBack()
        {
            // Checked before the busy guard: a celebration is busy by design, and Back is how Android skips it.
            if (Mode == GameFlowMode.Celebrating) return bootstrap.SkipCelebration();
            if (Mode == GameFlowMode.Uninitialized || bootstrap.IsBusy) return false;
            switch (Mode)
            {
                case GameFlowMode.MainMenu:
                    if (Application.platform != RuntimePlatform.Android) return false;
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                        return activity.Call<bool>("moveTaskToBack", true);
                case GameFlowMode.Playing: return ReturnToMenu();
                case GameFlowMode.Confirmation: return CancelConfirmation();
                case GameFlowMode.Settings: return CloseSettings();
                case GameFlowMode.Outcome: return ReturnToMenu();
                default: return false;
            }
        }

        private void Start()
        {
            if (Mode == GameFlowMode.Uninitialized) Initialize();
        }

        // Tests isolate saves and record URL requests; production uses PlayerPrefs and the system browser.
        public void Initialize(ProgressionStore progressionStore = null, Action<string> openUrl = null)
        {
            if (Mode != GameFlowMode.Uninitialized)
                throw new InvalidOperationException("Game flow is already initialized.");
            if (catalog == null || bootstrap == null || hud == null || mainMenu == null || confirmation == null || settings == null)
                throw new InvalidOperationException("Assign the catalog, Bootstrap, HUD, Main Menu, confirmation and Settings before starting game flow.");
            catalog.Validate();
            store = progressionStore ?? new ProgressionStore(catalog.Count);
            int loaded = store.Load();
            this.openUrl = openUrl ?? Application.OpenURL;
            hud.Initialize(() => Restart(), HandleOutcomeAction, () => ReturnToMenu(), () => OpenSettings());
            mainMenu.Initialize(() => Play(), () => OpenPrivacyPolicy(), () => OpenSettings());
            confirmation.Initialize(() => Confirm(), () => CancelConfirmation());
            settings.Initialize(ToggleSound, ToggleMusic, LeaveFromSettings, () => CloseSettings());
            confirmation.Hide();
            settings.Hide();
            bootstrap.SetInputAvailable(false);
            Progression = loaded;
            Mode = GameFlowMode.MainMenu;
            hud.SetVisible(false);
            mainMenu.Show(MainMenuActionLabel);
        }

        public bool OpenPrivacyPolicy()
        {
            if (Mode != GameFlowMode.MainMenu || bootstrap.IsBusy) return false;
            bootstrap.SoundEffects?.Request(GameSoundEffects.SharedCue.Button);
            openUrl(PrivacyPolicyUrl);
            return true;
        }

        public bool Play()
        {
            if (Mode != GameFlowMode.MainMenu || bootstrap.IsBusy) return false;
            StartSession(Progression == catalog.Count ? 0 : Progression);
            return true;
        }

        public bool Restart()
        {
            return OpenConfirmation(ConfirmationIntent.Restart);
        }

        public bool OpenSettings()
        {
            if ((Mode != GameFlowMode.MainMenu && Mode != GameFlowMode.Playing) || bootstrap.IsBusy) return false;

            settingsOrigin = Mode;
            Mode = GameFlowMode.Settings;
            bool fromGameplay = settingsOrigin == GameFlowMode.Playing;
            if (fromGameplay)
            {
                bootstrap.SetInputAvailable(false);
                hud.SetGameplayActionsAvailable(false);
            }
            else mainMenu.SetControlsVisible(false);
            var sound = bootstrap.SoundEffects;
            settings.Show(fromGameplay, sound && sound.isActiveAndEnabled ? sound.IsMuted : (bool?)null,
                MusicAvailable ? music.IsMuted : (bool?)null);
            if (sound) sound.Request(GameSoundEffects.SharedCue.Button);
            return true;
        }

        public bool CloseSettings()
        {
            if (Mode != GameFlowMode.Settings) return false;

            settings.Hide();
            Mode = settingsOrigin;
            settingsOrigin = GameFlowMode.Uninitialized;
            if (Mode == GameFlowMode.Playing)
            {
                hud.SetGameplayActionsAvailable(true);
                bootstrap.SetInputAvailable(true);
            }
            else mainMenu.SetControlsVisible(true);
            bootstrap.SoundEffects?.Request(GameSoundEffects.SharedCue.Button);
            return true;
        }

        private void ToggleSound()
        {
            if (Mode != GameFlowMode.Settings) return;
            var sound = bootstrap.SoundEffects;
            if (!sound || !sound.isActiveAndEnabled) return;

            sound.SetMuted(!sound.IsMuted);
            settings.SetSoundState(sound.IsMuted);
            if (!sound.IsMuted) sound.Request(GameSoundEffects.SharedCue.Button);
        }

        // Music has its own setting: toggling it never changes Sound, and the tick follows the Sound setting as usual.
        private void ToggleMusic()
        {
            if (Mode != GameFlowMode.Settings || !MusicAvailable) return;

            music.SetMuted(!music.IsMuted);
            settings.SetMusicState(music.IsMuted);
            bootstrap.SoundEffects?.Request(GameSoundEffects.SharedCue.Button);
        }

        private bool MusicAvailable => music && music.isActiveAndEnabled && music.IsInitialized;

        private void LeaveFromSettings()
        {
            if (Mode == GameFlowMode.Settings && settingsOrigin == GameFlowMode.Playing)
                OpenConfirmation(ConfirmationIntent.Leave);
        }

        public bool Retry()
        {
            if (Mode != GameFlowMode.Outcome || outcome != LevelStatus.Lost || bootstrap.IsBusy) return false;
            StartSession(CurrentLevelIndex);
            return true;
        }

        public bool Next()
        {
            if (Mode != GameFlowMode.Outcome || outcome != LevelStatus.Won || bootstrap.IsBusy
                || CurrentLevelIndex + 1 >= catalog.Count) return false;
            StartSession(CurrentLevelIndex + 1);
            return true;
        }

        public bool PlayAgain()
        {
            if (Mode != GameFlowMode.Outcome || outcome != LevelStatus.Won || bootstrap.IsBusy
                || CurrentLevelIndex != catalog.Count - 1) return false;
            StartSession(0);
            return true;
        }

        public bool ReturnToMenu()
        {
            if (Mode == GameFlowMode.Playing) return OpenConfirmation(ConfirmationIntent.Leave);
            if (Mode != GameFlowMode.Outcome || bootstrap.IsBusy) return false;
            ShowMainMenu();
            return true;
        }

        private bool OpenConfirmation(ConfirmationIntent intent)
        {
            bool fromSettings = intent == ConfirmationIntent.Leave && Mode == GameFlowMode.Settings
                && settingsOrigin == GameFlowMode.Playing;
            if ((Mode != GameFlowMode.Playing && !fromSettings) || bootstrap.IsBusy) return false;
            bootstrap.SetInputAvailable(false);
            PendingConfirmation = intent;
            Mode = GameFlowMode.Confirmation;
            hud.SetGameplayActionsAvailable(false);
            if (fromSettings)
            {
                settingsOrigin = GameFlowMode.Uninitialized;
                settings.Hide();
            }
            confirmation.Show(intent);
            bootstrap.SoundEffects?.Request(GameSoundEffects.SharedCue.Button);
            return true;
        }

        public bool CancelConfirmation()
        {
            if (Mode != GameFlowMode.Confirmation || bootstrap.IsBusy) return false;
            PendingConfirmation = null;
            Mode = GameFlowMode.Playing;
            confirmation.Hide();
            hud.SetGameplayActionsAvailable(true);
            bootstrap.SetInputAvailable(true);
            bootstrap.SoundEffects?.Request(GameSoundEffects.SharedCue.Button);
            return true;
        }

        public bool Confirm()
        {
            if (Mode != GameFlowMode.Confirmation || bootstrap.IsBusy) return false;
            if (PendingConfirmation == ConfirmationIntent.Restart) StartSession(CurrentLevelIndex);
            else if (PendingConfirmation == ConfirmationIntent.Leave) ShowMainMenu();
            else throw new InvalidOperationException("A confirmation must have an explicit Restart or Leave intent.");
            return true;
        }

        private void ShowMainMenu()
        {
            bootstrap.SetInputAvailable(false);
            PendingConfirmation = null;
            Mode = GameFlowMode.MainMenu;
            confirmation.Hide();
            hud.SetGameplayActionsAvailable(true);
            hud.SetVisible(false);
            mainMenu.Show(MainMenuActionLabel);
            bootstrap.SoundEffects?.PlayAcceptedNavigation();
        }

        private void StartSession(int index)
        {
            // Build first; bad configuration must not change the current flow state.
            bootstrap.StartLevel(catalog[index], HandleLevelEnded, HandleCelebrationEnded);
            hud.SetLevel(index + 1, catalog.Count);
            CurrentLevelIndex = index;
            PendingConfirmation = null;
            Mode = GameFlowMode.Playing;
            confirmation.Hide();
            mainMenu.Hide();
            hud.SetGameplayActionsAvailable(true);
            hud.SetVisible(true);
            bootstrap.SetInputAvailable(true);
            bootstrap.SoundEffects?.PlayAcceptedNavigation();
        }

        private void HandleLevelEnded(LevelStatus status)
        {
            // A synchronous terminal callback is accepted once; it never navigates inside the move lock.
            if (Mode != GameFlowMode.Playing) return;
            if (status != LevelStatus.Won && status != LevelStatus.Lost)
                throw new ArgumentOutOfRangeException(nameof(status));
            // Saved now, before any celebration step: closing the app mid-celebration keeps the level completed.
            if (status == LevelStatus.Won) Progression = store.Save(CurrentLevelIndex + 1);
            outcome = status;
            // Bootstrap has already decided, inside this move, whether the win celebrates; it holds the outcome card.
            bool celebrating = status == LevelStatus.Won && bootstrap.IsCelebrating;
            Mode = celebrating ? GameFlowMode.Celebrating : GameFlowMode.Outcome;
            bootstrap.SetInputAvailable(false);
            ApplyOutcomePresentation();
            // A celebrating win plays its victory sound at the reveal instead.
            if (!celebrating) bootstrap.SoundEffects?.PresentOutcome(status == LevelStatus.Won);
            // Bootstrap's existing busy callback enables the outcome action only after FinishSwap unlocks.
        }

        // Bootstrap calls this once, for the current session only, after it has scored the celebration and released
        // the held card. The Mode check also absorbs a duplicate call.
        private void HandleCelebrationEnded()
        {
            if (Mode != GameFlowMode.Celebrating) return;
            Mode = GameFlowMode.Outcome;
            // Bootstrap's reveal redrew the card with the HUD's generic title; the flow's final-level wording wins.
            ApplyOutcomePresentation();
            bootstrap.SoundEffects?.PresentOutcome(true);
        }

        // Only the flow knows the catalog position, so it supplies the final title and action label.
        private void ApplyOutcomePresentation()
        {
            hud.SetOutcomePresentation(outcome == LevelStatus.Lost ? "Out of Moves"
                : CurrentLevelIndex + 1 < catalog.Count ? "Level Complete!" : "All Levels Complete",
                outcome == LevelStatus.Lost ? "Retry"
                : CurrentLevelIndex + 1 < catalog.Count ? "Next Level" : "Play Again");
        }

        private void HandleOutcomeAction()
        {
            if (Mode != GameFlowMode.Outcome) return;
            if (outcome == LevelStatus.Lost) Retry();
            else if (CurrentLevelIndex + 1 < catalog.Count) Next();
            else PlayAgain();
        }
    }
}
