using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Match3.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Match3.Presentation.Tests
{
    // Uses the real scene, colliders and UI module. All input goes through queued touchscreen events;
    // neither HandlePointerDown nor Button.onClick is called directly.
    public partial class SceneTouchInputTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private InputTestFixture input;
        private Touchscreen touchscreen;
        private Scene scene;
        private BoardBootstrap bootstrap;
        private BoardInputController controller;
        private BoardView boardView;
        private LevelHudView hud;
        private Camera inputCamera;
        private GameFlowController flow;
        private string progressKey;
        private List<string> openedUrls;
        private List<string> playbackCommands;
        private bool restoreRealSoundPreference;
        private bool hadRealSoundPreference;
        private int realSoundPreference;
        // Production-key tests write the real progression keys. TearDown restores their original presence and values.
        // Literal names, so these tests check the key production actually selects.
        private const string CampaignProgressKey = "Match3.Progression.v2";
        private const string LegacyProgressKey = "Match3.Progression.v1";
        private bool restoreRealProgression;
        private (bool has, int value) realCampaignProgress;
        private (bool has, int value) realLegacyProgress;
        private (bool has, int value) realSoundAtStart;
        // Step 18.6.4b: every test snapshots the real Music key before the scene loads and TearDown restores it,
        // including its absence. Scene loads initialize music with isolated keys unless a test opts into the real one.
        private const string RealMusicKey = "Match3.MusicMuted.v1";
        private (bool has, int value) realMusicAtStart;
        private GameMusic music;
        private List<string> musicCommands;
        private float listenerVolume;
        private UnityEngine.Events.UnityAction<Scene, LoadSceneMode> sceneLoaded;
        private float sceneLoadedHudAlpha;
        private (bool regular, bool compact, bool tall, float height, float alpha) firstMenuHud;
        private (bool regular, bool compact, bool tall, float height, float alpha) firstGameplayHud;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            input = new InputTestFixture();
            input.Setup();
            touchscreen = InputSystem.AddDevice<Touchscreen>();
            progressKey = "Match3.Tests.SceneFlow." + Guid.NewGuid().ToString("N");
            openedUrls = new List<string>();
            listenerVolume = AudioListener.volume;
            realMusicAtStart = SnapshotPreference(RealMusicKey);
            yield return LoadScene();
            firstMenuHud = CheckpointHud(hud);
            Assert.That(flow.Play(), Is.True);
            firstGameplayHud = CheckpointHud(hud);
            yield return null;
            Physics2D.SyncTransforms();
            Assert.That(bootstrap.LevelProgress.Status, Is.EqualTo(LevelStatus.Playing));
        }

        // productionProgression leaves initialization to GameFlowController.Start, so the flow selects its own
        // production progression key. Only the sound preference stays isolated.
        // realMusicPreference leaves music initialization to GameMusic.Start with the real keys; music playback is
        // always recorded instead of heard.
        private IEnumerator LoadScene(bool realSoundPreference = false, bool productionProgression = false,
            bool realMusicPreference = false)
        {
            // sceneLoaded runs before Start: inject an isolated store before production startup can save.
            sceneLoaded = (loaded, mode) =>
            {
                if (loaded.name != "SampleScene") return;
                flow = loaded.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<GameFlowController>(true)).Single();
                var sound = Read<BoardBootstrap>(flow, "bootstrap").SoundEffects;
                Assert.That(sound, Is.Not.Null);
                Assert.That(sound.isActiveAndEnabled, Is.True);
                var special = Read<AudioSource>(sound, "specialSource");
                playbackCommands = new List<string>();
                if (!realSoundPreference)
                {
                    sound.enabled = false;
                    typeof(GameSoundEffects).GetField("preference", Fields).SetValue(sound,
                        new SoundPreference(progressKey + ".sound"));
                }
                typeof(GameSoundEffects).GetField("playbackOverride", Fields).SetValue(sound,
                    (Action<AudioSource, AudioClip>)((source, clip) => playbackCommands.Add(
                        clip != null ? clip.name : source == special ? "stop-special" : "stop-shared")));
                if (!realSoundPreference) sound.enabled = true;
                music = loaded.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<GameMusic>(true)).Single();
                Assert.That(music.isActiveAndEnabled && !music.IsInitialized, Is.True, "Music waits for Start.");
                musicCommands = new List<string>();
                typeof(GameMusic).GetField("playbackOverride", Fields).SetValue(music,
                    (Action<string>)(command => musicCommands.Add(command)));
                if (!realMusicPreference)
                    music.Initialize(new SoundPreference(progressKey + ".music"),
                        realSoundPreference ? new SoundPreference() : new SoundPreference(progressKey + ".sound"));
                if (productionProgression) return;
                flow.Initialize(new ProgressionStore(Read<LevelCatalog>(flow, "catalog").Count, progressKey),
                    url => openedUrls.Add(url));
                // Check visibility before the first frame, even if the Canvas scale is still settling.
                sceneLoadedHudAlpha = Read<LevelHudView>(flow, "hud").GetComponent<CanvasGroup>().alpha;
            };
            SceneManager.sceneLoaded += sceneLoaded;
            yield return SceneManager.LoadSceneAsync("SampleScene", LoadSceneMode.Additive);
            SceneManager.sceneLoaded -= sceneLoaded;
            for (int frame = 0; productionProgression && flow.Mode == GameFlowMode.Uninitialized && frame < 5; frame++)
                yield return null;
            scene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            bootstrap = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<BoardBootstrap>(true)).Single();
            controller = Read<BoardInputController>(bootstrap, "inputController");
            boardView = Read<BoardView>(bootstrap, "boardView");
            hud = Read<LevelHudView>(bootstrap, "levelHud");
            inputCamera = Read<Camera>(bootstrap, "inputCamera");
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.MainMenu));
            Assert.That(bootstrap.LevelProgress, Is.Null, "Bootstrap must not autostart a session.");
            Assert.That(controller.enabled, Is.False);
            Assert.That(hud.GetComponentInParent<SafeAreaLayout>().TopBar.gameObject.activeInHierarchy, Is.True,
                "Hidden flow HUD must retain active layout objects for camera framing.");
            // Let the Menu render through the normal Canvas and SafeArea update before starting Play.
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SceneManager.sceneLoaded -= sceneLoaded;
            try
            {
                if (scene.IsValid() && scene.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(scene);
            }
            finally
            {
                if (restoreRealSoundPreference)
                {
                    if (hadRealSoundPreference) PlayerPrefs.SetInt(SoundPreference.DefaultKey, realSoundPreference);
                    else PlayerPrefs.DeleteKey(SoundPreference.DefaultKey);
                    AudioListener.volume = listenerVolume;
                    restoreRealSoundPreference = false;
                }
                if (restoreRealProgression)
                {
                    RestorePreference(LegacyProgressKey, realLegacyProgress);
                    RestorePreference(CampaignProgressKey, realCampaignProgress);
                    restoreRealProgression = false;
                }
                RestorePreference(RealMusicKey, realMusicAtStart);
                if (progressKey != null)
                {
                    PlayerPrefs.DeleteKey(progressKey);
                    PlayerPrefs.DeleteKey(progressKey + ".sound");
                    PlayerPrefs.DeleteKey(progressKey + ".music");
                    PlayerPrefs.DeleteKey(progressKey + ".unrelated");
                    PlayerPrefs.Save();
                }
                input?.TearDown();
            }
        }

        [UnityTest]
        public IEnumerator Audio_OnlyAcceptedReleaseRequestsUiTick()
        {
            var sound = bootstrap.SoundEffects;
            Assert.That(scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<GameSoundEffects>(true)),
                Is.EqualTo(new[] { sound }));
            Assert.That(sound.isActiveAndEnabled, Is.True);
            playbackCommands.Clear();
            Assert.That(flow.Restart(), Is.True);
            Assert.That(flow.CancelConfirmation(), Is.True);
            Assert.That(playbackCommands, Is.EqualTo(new[] { "ui-soft", "ui-soft" }));
            Assert.That(flow.ReturnToMenu(), Is.True);
            Assert.That(sound.isActiveAndEnabled, Is.True, "Confirmation keeps the same audio owner.");
            Assert.That(flow.Confirm(), Is.True);
            Assert.That(sound.isActiveAndEnabled, Is.True, "Main Menu keeps the same audio owner.");
            yield return null;
            var play = Read<Button>(Read<MainMenuView>(flow, "mainMenu"), "playButton");
            Vector2 point = ScreenRect((RectTransform)play.transform).center;
            playbackCommands.Clear();

            QueuePress(91, point); yield return null; yield return null;
            Assert.That(playbackCommands, Is.Empty);
            QueueRelease(91, new Vector2(10f, 10f)); yield return null; yield return null;
            Assert.That(playbackCommands, Is.Empty);
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.MainMenu));
            play.interactable = false;
            QueuePress(92, point); yield return null; yield return null;
            QueueRelease(92, point); yield return null; yield return null;
            Assert.That(playbackCommands, Is.Empty);
            play.interactable = true;

            QueuePress(93, point); yield return null; yield return null;
            Assert.That(playbackCommands, Is.Empty);
            QueueRelease(93, point); yield return null; yield return null;
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Playing));
            Assert.That(controller.SelectedPosition, Is.Null);
            Assert.That(playbackCommands, Is.EqualTo(new[] { "stop-special", "stop-shared", "ui-soft" }));
            int moves = bootstrap.LevelProgress.MovesRemaining;
            for (int i = 0; i < moves; i++)
                ReportMove(new ResolutionResult(Array.Empty<TileType>()));
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Outcome));
            Assert.That(bootstrap.SoundEffects, Is.SameAs(sound));
            Assert.That(sound.isActiveAndEnabled, Is.True);
        }

        [UnityTest]
        public IEnumerator Settings_MainMenuEntryBlocksUnderlyingActionsAndBackCloses()
        {
            Assert.That(flow.ReturnToMenu(), Is.True);
            Assert.That(flow.Confirm(), Is.True);
            yield return null;
            var menu = Read<MainMenuView>(flow, "mainMenu");
            var controls = Read<GameObject>(menu, "controls");
            var open = Read<Button>(menu, "settingsButton");
            var play = Read<Button>(menu, "playButton");
            var privacy = Read<Button>(menu, "privacyButton");
            var sound = bootstrap.SoundEffects;
            var listener = UnityEngine.Object.FindFirstObjectByType<AudioListener>();
            Vector2 privacyPoint = ButtonPoint(privacy);
            Assert.That(open.GetComponentInChildren<TMPro.TMP_Text>().text, Is.EqualTo("Settings"));
            yield return TapSettingsButton(21, open, cancel: true);
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.MainMenu));
            yield return TapSettingsButton(22, open);
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Settings));
            Assert.That(Read<TMPro.TMP_Text>(SettingsPanel, "closeLabel").text, Is.EqualTo("Close"));
            Assert.That(Read<Button>(SettingsPanel, "mainMenuButton").gameObject.activeSelf, Is.False);
            Assert.That(controller.enabled, Is.False);
            Assert.That(menu.gameObject.activeInHierarchy, Is.True);
            Assert.That(controls.activeInHierarchy, Is.False);
            Assert.That(sound.isActiveAndEnabled && listener.isActiveAndEnabled, Is.True);
            Assert.That(HitsAt(privacyPoint).First().gameObject, Is.SameAs(SettingsPanel.gameObject));
            QueuePress(121, privacyPoint); yield return null;
            QueueRelease(121, privacyPoint); yield return null;
            play.onClick.Invoke();
            privacy.onClick.Invoke();
            Assert.That(openedUrls, Is.Empty);
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Settings));
            yield return TapSettingsButton(122, Read<Button>(SettingsPanel, "closeButton"));
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.MainMenu));
            Assert.That(controls.activeInHierarchy, Is.True);
            Assert.That(HitsAt(privacyPoint).First().gameObject, Is.SameAs(privacy.image.gameObject));
            yield return TapSettingsButton(123, open);
            Assert.That(controls.activeInHierarchy, Is.False);
            yield return PressSettingsBack();
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.MainMenu));
            Assert.That(menu.gameObject.activeInHierarchy, Is.True);
            Assert.That(controls.activeInHierarchy, Is.True);
            Assert.That(HitsAt(privacyPoint).First().gameObject, Is.SameAs(privacy.image.gameObject));
            Assert.That(SettingsPanel.gameObject.activeSelf, Is.False);
            Assert.That(controller.enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator Settings_GameplayClosesWithSameSessionAndSelection([Values(false, true)] bool back)
        {
            var selected = new GridPosition(0, 0);
            Vector2 cell = inputCamera.WorldToScreenPoint(boardView.GetTileView(selected).transform.position);
            QueuePress(23, cell); yield return null;
            QueueRelease(23, cell); yield return null;
            Assert.That(controller.SelectedPosition, Is.EqualTo(selected));
            var session = bootstrap.LevelProgress;
            var board = SnapshotBoard();
            var facts = (session.MovesRemaining, session.Score, session.GoalProgress, flow.Progression);
            var runner = Read<BoardResolutionRunner>(controller, "resolution");
            var refill = Read<System.Random>(runner, "random");
            var targeting = Read<System.Random>(runner, "targetingRandom");
            var opener = Read<Button>(hud, "gameplayMenuButton");
            yield return TapSettingsButton(24, opener);
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Settings));
            Assert.That(opener.gameObject.activeInHierarchy, Is.True);
            var gem = boardView.GetTileView(selected).GetComponent<SpriteRenderer>();
            Assert.That(gem.enabled && gem.gameObject.activeInHierarchy, Is.True);
            Assert.That(Read<TMPro.TMP_Text>(SettingsPanel, "closeLabel").text, Is.EqualTo("Resume"));
            Assert.That(controller.enabled || opener.interactable || Read<Button>(hud, "restartButton").interactable, Is.False);
            Assert.That(HitsAt(cell).First().gameObject.name, Is.EqualTo("SettingsDimmer"));
            QueuePress(25, cell); yield return null;
            QueueRelease(25, cell); yield return null;
            Assert.That(controller.SelectedPosition, Is.EqualTo(selected));
            Assert.That(boardView.GetTileView(selected).transform.Find("SelectionHighlight").gameObject.activeSelf, Is.False);
            if (back) yield return PressSettingsBack();
            else yield return TapSettingsButton(26, Read<Button>(SettingsPanel, "closeButton"));
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Playing));
            Assert.That(controller.enabled && opener.interactable, Is.True);
            Assert.That(controller.SelectedPosition, Is.EqualTo(selected));
            Assert.That(boardView.GetTileView(selected).transform.Find("SelectionHighlight").gameObject.activeSelf, Is.True);
            Assert.That(bootstrap.LevelProgress, Is.SameAs(session));
            Assert.That(SnapshotBoard(), Is.EqualTo(board));
            Assert.That((session.MovesRemaining, session.Score, session.GoalProgress, flow.Progression), Is.EqualTo(facts));
            Assert.That(Read<BoardResolutionRunner>(controller, "resolution"), Is.SameAs(runner));
            Assert.That(Read<System.Random>(runner, "random"), Is.SameAs(refill));
            Assert.That(Read<System.Random>(runner, "targetingRandom"), Is.SameAs(targeting));
        }

        [UnityTest]
        public IEnumerator Settings_RejectsBusyRequestsWithoutOpeningAfterTheMove()
        {
            var opener = Read<Button>(hud, "gameplayMenuButton");
            yield return MakeGoalProducingTouchMove(() =>
            {
                Assert.That(opener.interactable, Is.False);
                Assert.That(flow.OpenSettings(), Is.False);
                opener.onClick.Invoke();
                Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Playing));
                Assert.That(SettingsPanel.gameObject.activeSelf, Is.False);
            });
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Playing));
            Assert.That(opener.interactable, Is.True);
            Assert.That(SettingsPanel.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator Settings_HandsOffToLeaveConfirmationWithOneTickAndKeepsInputGated()
        {
            var session = bootstrap.LevelProgress;
            var board = SnapshotBoard();
            yield return TapSettingsButton(27, Read<Button>(hud, "gameplayMenuButton"));
            Assert.That(controller.enabled, Is.False);
            playbackCommands.Clear();
            var leave = Read<Button>(SettingsPanel, "mainMenuButton");
            Assert.That(leave.GetComponentInChildren<TMPro.TMP_Text>().text, Is.EqualTo("Main Menu"));
            yield return TapSettingsButton(28, leave, cancel: true);
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Settings));
            Assert.That(playbackCommands, Is.Empty);
            yield return TapSettingsButton(29, leave);
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Confirmation));
            Assert.That(flow.PendingConfirmation, Is.EqualTo(ConfirmationIntent.Leave));
            Assert.That(playbackCommands, Is.EqualTo(new[] { "ui-soft" }));
            Assert.That(SettingsPanel.gameObject.activeSelf || controller.enabled, Is.False);
            Assert.That(controller.IsInputLocked, Is.False);
            Assert.That(SnapshotBoard(), Is.EqualTo(board));
            var prompt = Read<ConfirmationView>(flow, "confirmation");
            yield return TapSettingsButton(30, Read<Button>(prompt, "cancelButton"));
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Playing));
            Assert.That(controller.enabled, Is.True);
            Assert.That(bootstrap.LevelProgress, Is.SameAs(session));
            Assert.That(SnapshotBoard(), Is.EqualTo(board));
        }

        [UnityTest]
        public IEnumerator Settings_RealSoundPreferenceSurvivesFreshSceneAndUnmuteRequestsOneTick()
        {
            hadRealSoundPreference = PlayerPrefs.HasKey(SoundPreference.DefaultKey);
            realSoundPreference = PlayerPrefs.GetInt(SoundPreference.DefaultKey);
            restoreRealSoundPreference = true;
            yield return SceneManager.UnloadSceneAsync(scene);
            PlayerPrefs.DeleteKey(SoundPreference.DefaultKey);
            PlayerPrefs.Save();
            yield return LoadScene(realSoundPreference: true);
            var menu = Read<MainMenuView>(flow, "mainMenu");
            yield return ApplyCenteredSafeArea(544f);
            yield return TapSettingsButton(31, Read<Button>(menu, "settingsButton"));
            Assert.That(Read<TMPro.TMP_Text>(SettingsPanel, "soundLabel").text, Is.EqualTo("Sound: On"));
            CheckSettingsPanel(fromGameplay: false);
            playbackCommands.Clear();
            yield return TapSettingsButton(32, Read<Button>(SettingsPanel, "soundButton"));
            Assert.That(playbackCommands, Is.EqualTo(new[] { "stop-special", "stop-shared" }));
            Assert.That(bootstrap.SoundEffects.IsMuted, Is.True);
            Assert.That(AudioListener.volume, Is.EqualTo(listenerVolume), "Sound Off is SFX-only.");
            Assert.That(music.IsMuted, Is.False);
            Assert.That(musicCommands, Is.EqualTo(new[] { "play" }), "Sound Off leaves the music playing.");
            Assert.That(Read<TMPro.TMP_Text>(SettingsPanel, "soundLabel").text, Is.EqualTo("Sound: Off"));
            CheckSettingsPanel(fromGameplay: false);
            Assert.That(PlayerPrefs.GetInt(SoundPreference.DefaultKey), Is.EqualTo(1));

            yield return SceneManager.UnloadSceneAsync(scene);
            yield return LoadScene(realSoundPreference: true);
            Assert.That(bootstrap.SoundEffects.IsMuted, Is.True);
            Assert.That(AudioListener.volume, Is.EqualTo(listenerVolume));
            Assert.That(flow.Play(), Is.True);
            yield return ApplyCenteredSafeArea(544f);
            yield return TapSettingsButton(33, Read<Button>(hud, "gameplayMenuButton"));
            Assert.That(Read<TMPro.TMP_Text>(SettingsPanel, "soundLabel").text, Is.EqualTo("Sound: Off"));
            CheckSettingsPanel(fromGameplay: true);
            playbackCommands.Clear();
            yield return TapSettingsButton(34, Read<Button>(SettingsPanel, "soundButton"));
            Assert.That(bootstrap.SoundEffects.IsMuted, Is.False);
            Assert.That(AudioListener.volume, Is.EqualTo(listenerVolume));
            Assert.That(playbackCommands, Is.EqualTo(new[] { "ui-soft" }));
            Assert.That(musicCommands, Is.EqualTo(new[] { "play" }), "Sound On neither pauses nor restarts the music.");
            Assert.That(Read<TMPro.TMP_Text>(SettingsPanel, "soundLabel").text, Is.EqualTo("Sound: On"));
            CheckSettingsPanel(fromGameplay: true);
            Assert.That(PlayerPrefs.GetInt(SoundPreference.DefaultKey, -1), Is.Zero);
        }

        private SettingsView SettingsPanel => Read<SettingsView>(flow, "settings");

        private IEnumerator TapSettingsButton(int id, Button button, bool cancel = false)
        {
            var before = flow.Mode;
            Vector2 point = ButtonPoint(button);
            Assert.That(HitsAt(point).FirstOrDefault().gameObject, Is.SameAs(button.image.gameObject));
            QueuePress(id, point); yield return null; yield return null;
            Assert.That(flow.Mode, Is.EqualTo(before), "Press alone cannot transition the flow.");
            if (cancel)
            {
                point = new Vector2(10, 10);
                input.MoveTouch(id, point, queueEventOnly: true, screen: touchscreen);
                yield return null;
            }
            QueueRelease(id, point); yield return null; yield return null;
            if (cancel) Assert.That(flow.Mode, Is.EqualTo(before));
        }

        private static IEnumerator PressSettingsBack()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(Key.Escape));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                yield return null;
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }

        [UnityTest]
        public IEnumerator MainMenu_CoversScreen_BlocksBoardTouches_AndPlayStartsFreshWithoutLeakingATap()
        {
            var before = bootstrap.LevelProgress;
            Assert.That(flow.ReturnToMenu(), Is.True);
            Assert.That(flow.Confirm(), Is.True);
            var menu = Read<MainMenuView>(flow, "mainMenu");
            var controls = Read<GameObject>(menu, "controls");
            var button = Read<Button>(menu, "playButton");
            yield return null;
            Rect background = ScreenRect((RectTransform)menu.transform);
            Assert.That(background.xMin, Is.EqualTo(0f).Within(0.1f));
            Assert.That(background.yMin, Is.EqualTo(0f).Within(0.1f));
            Assert.That(background.width, Is.EqualTo(Screen.width).Within(0.1f));
            Assert.That(background.height, Is.EqualTo(Screen.height).Within(0.1f));
            Assert.That(menu.GetComponent<Image>().color.a, Is.EqualTo(1f));
            var safe = hud.GetComponentInParent<SafeAreaLayout>();
            Rect safeRect = ScreenRect(safe.SafeAreaRoot);
            Rect buttonRect = ScreenRect((RectTransform)button.transform);
            Assert.That(safeRect.Contains(buttonRect.min) && safeRect.Contains(buttonRect.max), Is.True);
            Assert.That(controls.activeInHierarchy, Is.True);
            Assert.That(controller.gameObject.activeInHierarchy, Is.True);

            // A press on a covered tile outside the menu button must not select or spend a move.
            Vector2 coveredTile = inputCamera.WorldToScreenPoint(boardView.GetTileView(new GridPosition(0, 0)).transform.position);
            Assert.That(buttonRect.Contains(coveredTile), Is.False);
            QueuePress(10, coveredTile); yield return null; yield return null;
            QueueRelease(10, coveredTile); yield return null; yield return null;
            Assert.That(controller.SelectedPosition, Is.Null);
            Assert.That(bootstrap.LevelProgress, Is.SameAs(before));
            Assert.That(before.MovesRemaining, Is.EqualTo(20));

            Vector2 buttonPoint = ButtonPoint(button);
            QueuePress(11, buttonPoint); yield return null; yield return null;
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.MainMenu));
            QueueRelease(11, buttonPoint); yield return null; yield return null;
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Playing));
            Assert.That(bootstrap.LevelProgress, Is.Not.SameAs(before));
            Assert.That(bootstrap.LevelProgress.MovesRemaining, Is.EqualTo(20));
            Assert.That(controller.SelectedPosition, Is.Null, "The menu release must not select the board behind it.");
            Assert.That(controller.IsInputLocked, Is.False);
            Assert.That(menu.gameObject.activeSelf || controls.activeSelf, Is.False);
        }

        // Step 11.2: Fredoka SemiBold in the ink colour, auto-sized up to 96 u. It renders at 96 where the 800 u box fits,
        // and shrinks on one line, with every glyph inside its box, in the narrow 700 u SafeArea.
        // Phase 18.5: the title's own material preset adds a deep-violet outline and a soft lilac halo, and a vertex
        // gradient fades the face to lilac. The glyph quads carry that effect padding, so 10 u side margins keep it inside.
        [UnityTest]
        public IEnumerator MainMenu_Title_ReadsGalaxplode_OnOneLine_WithoutOverflow([Values(false, true)] bool narrow)
        {
            Assert.That(flow.ReturnToMenu(), Is.True);
            Assert.That(flow.Confirm(), Is.True);
            var menu = Read<MainMenuView>(flow, "mainMenu");
            var controls = Read<GameObject>(menu, "controls");
            yield return null;
            if (narrow) yield return ApplyCenteredSafeArea(700f);
            Assert.That(controls.activeInHierarchy, Is.True);
            Transform titleTransform = controls.transform.Find("Title");
            Assert.That(titleTransform, Is.Not.Null);
            var title = titleTransform.GetComponent<TMPro.TMP_Text>();

            // Measure the laid-out result, not a stale mesh from before the menu was shown.
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)controls.transform);
            title.ForceMeshUpdate();

            Assert.That(title.text, Is.EqualTo("GALAXPLODE"));
            Assert.That(title.isTextOverflowing, Is.False);
            Assert.That(title.textInfo.lineCount, Is.EqualTo(1), "The longer title must not wrap.");
            Assert.That(title.textInfo.characterCount, Is.EqualTo("GALAXPLODE".Length));
            Assert.That(title.textBounds.size.x, Is.LessThanOrEqualTo(title.rectTransform.rect.width + 0.5f));
            Rect safeRect = ScreenRect(hud.GetComponentInParent<SafeAreaLayout>().SafeAreaRoot);
            Rect titleRect = ScreenRect(title.rectTransform);
            Assert.That(safeRect.Contains(titleRect.min) && safeRect.Contains(titleRect.max), Is.True);

            Assert.That(title.font.name, Is.EqualTo("Fredoka-SemiBold SDF"));
            var preset = title.fontSharedMaterial;
            Assert.That(preset, Is.Not.SameAs(title.font.material), "The title has its own preset; other text keeps the base material.");
            Assert.That(preset.name, Is.EqualTo("Fredoka-SemiBold Title"));
            Assert.That(preset.shader, Is.SameAs(title.font.material.shader), "No new shader.");
            Assert.That(preset.mainTexture, Is.SameAs(title.font.atlasTexture));
            Assert.That(preset.IsKeywordEnabled("OUTLINE_ON") && preset.IsKeywordEnabled("UNDERLAY_ON"), Is.True);
            Assert.That((Color32)preset.GetColor("_OutlineColor"), Is.EqualTo(new Color32(34, 22, 104, 255)));
            Assert.That(preset.GetFloat("_OutlineWidth"), Is.EqualTo(0.5f));
            Assert.That(preset.GetFloat("_FaceDilate"), Is.EqualTo(preset.GetFloat("_OutlineWidth")),
                "The outline sits outside the glyph, so the letters keep their weight.");
            Assert.That((Color32)preset.GetColor("_UnderlayColor"), Is.EqualTo(new Color32(130, 150, 255, 190)));
            Assert.That(preset.GetFloat("_UnderlayOffsetX") == 0f && preset.GetFloat("_UnderlayOffsetY") == 0f, Is.True,
                "A centred halo, not a drop shadow.");
            Assert.That(TMPro.ShaderUtilities.GetPadding(preset, false, false), Is.LessThanOrEqualTo((float)title.font.atlasPadding),
                "The outline and halo fit the atlas's distance range.");
            Assert.That(title.margin, Is.EqualTo(new Vector4(10f, 0f, 10f, 0f)));
            Assert.That(title.enableVertexGradient, Is.True);
            var gradient = title.colorGradient;
            Assert.That(new[] { (Color32)gradient.topLeft, (Color32)gradient.topRight, (Color32)gradient.bottomLeft, (Color32)gradient.bottomRight },
                Is.EqualTo(new[] { new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(214, 196, 255, 255), new Color32(214, 196, 255, 255) }));
            Assert.That(title.fontStyle, Is.EqualTo(TMPro.FontStyles.Normal));
            Assert.That((Color32)title.color, Is.EqualTo(new Color32(244, 246, 255, 255)));
            Assert.That(title.enableAutoSizing, Is.True);
            Assert.That(title.fontSizeMax, Is.EqualTo(96f));
            if (narrow)
            {
                Assert.That(title.rectTransform.rect.width, Is.LessThan(800f), "The narrow SafeArea must constrain the title box.");
                Assert.That(title.fontSize, Is.InRange(title.fontSizeMin, 96f));
            }
            else Assert.That(title.fontSize, Is.EqualTo(96f), "96 u fits the full 800 u box.");
            Rect box = title.rectTransform.rect;
            TMPro.TMP_TextInfo info = title.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMPro.TMP_CharacterInfo character = info.characterInfo[i];
                Assert.That(character.vertex_BL.position.x >= box.xMin && character.vertex_TR.position.x <= box.xMax
                    && character.vertex_BL.position.y >= box.yMin && character.vertex_TR.position.y <= box.yMax,
                    Is.True, $"Glyph {i} is clipped by the title box.");
            }
        }

        // Step 11.2: Play and Privacy Policy use the Regular gameplay button geometry at its native 480×136 u size, with
        // Sprite Swap states, a stationary label and the face as the only, rectangular, raycast target. Privacy is
        // secondary through its muted label. Every caption fits on one line at its design size, in every layout.
        // Phase 18.5: Play uses the violet-magenta Primary set (same size, borders and press shift); Privacy keeps Regular.
        [UnityTest]
        public IEnumerator MainMenu_Buttons_PrimaryPlayAndRegularPrivacy_AtNativeHeight_WithStationaryLabels(
            [Values("Full", "Asymmetric", "Narrow700")] string layoutCase)
        {
            Assert.That(flow.ReturnToMenu(), Is.True);
            Assert.That(flow.Confirm(), Is.True);
            var menu = Read<MainMenuView>(flow, "mainMenu");
            var controls = Read<GameObject>(menu, "controls");
            var play = Read<Button>(menu, "playButton");
            var privacy = Read<Button>(menu, "privacyButton");
            var safe = hud.GetComponentInParent<SafeAreaLayout>();
            yield return null;
            if (layoutCase == "Asymmetric")
            {
                safe.enabled = false;
                safe.ApplyLayout(new Rect(120f, 90f, Screen.width - 200f, Screen.height - 190f),
                    new Vector2Int(Screen.width, Screen.height), safe.GetComponentInParent<Canvas>().scaleFactor);
                yield return null;
            }
            else if (layoutCase == "Narrow700") yield return ApplyCenteredSafeArea(700f);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)controls.transform);
            Rect safeRect = ScreenRect(safe.SafeAreaRoot);
            var gameplayLabel = Read<Button>(hud, "restartButton").GetComponentInChildren<TMPro.TMP_Text>();
            var events = EventSystem.current;

            foreach (var control in new[] { play, privacy })
            {
                bool primary = control == play;
                var button = (RectTransform)control.transform;
                var image = control.GetComponent<Image>();
                Assert.That(button.rect.size, Is.EqualTo(new Vector2(480f, 136f)), control.name + ": the rendered size.");
                Assert.That(control.GetComponent<LayoutElement>().preferredHeight, Is.EqualTo(136f));
                Rect onScreen = ScreenRect(button);
                Assert.That(safeRect.Contains(onScreen.min) && safeRect.Contains(onScreen.max), Is.True, control.name);
                Assert.That(control.targetGraphic, Is.SameAs(image));
                Assert.That(image.color, Is.EqualTo(Color.white));
                Assert.That(image.type, Is.EqualTo(Image.Type.Sliced));
                Assert.That(image.alphaHitTestMinimumThreshold, Is.Zero);
                Assert.That(image.sprite.name, Is.EqualTo("Normal"));
                Assert.That(image.sprite.rect.size, Is.EqualTo(new Vector2(168f, 272f)), "The Regular button set.");
                Assert.That(image.sprite.border, Is.EqualTo(new Vector4(80f, 0f, 80f, 0f)));
                Assert.That(image.sprite.rect.height / image.pixelsPerUnit, Is.EqualTo(button.rect.height).Within(.01f),
                    "Native height: the art has no vertical slicing.");
                Assert.That(control.transition, Is.EqualTo(Selectable.Transition.SpriteSwap));
                Assert.That(control.navigation.mode, Is.EqualTo(Navigation.Mode.None));
                var states = control.spriteState;
                Assert.That(new[] { states.highlightedSprite.name, states.pressedSprite.name, states.disabledSprite.name },
                    Is.EqualTo(new[] { "Highlighted", "Pressed", "Disabled" }));
                Assert.That(states.selectedSprite, Is.SameAs(states.highlightedSprite));
                foreach (var state in new[] { states.highlightedSprite, states.pressedSprite, states.disabledSprite })
                    Assert.That(state.rect.size, Is.EqualTo(image.sprite.rect.size), state.name);
#if UNITY_EDITOR
                string folder = "Assets/Art/Hud/Buttons/" + (primary ? "Primary/" : "Regular/");
                foreach (var sprite in new[] { image.sprite, states.highlightedSprite, states.pressedSprite, states.disabledSprite })
                    Assert.That(UnityEditor.AssetDatabase.GetAssetPath(sprite), Is.EqualTo(folder + sprite.name + ".png"), control.name);
#endif
                Assert.That(button.GetComponentsInChildren<Graphic>().Where(g => g.raycastTarget), Is.EquivalentTo(new Graphic[] { image }));

                var label = button.GetComponentInChildren<TMPro.TMP_Text>();
                Assert.That(label.font.name, Is.EqualTo("Fredoka-SemiBold SDF"));
                Assert.That(label.fontSharedMaterial, Is.SameAs(gameplayLabel.fontSharedMaterial));
                Assert.That(label.fontStyle, Is.EqualTo(TMPro.FontStyles.Normal));
                Assert.That((Color32)label.color, Is.EqualTo(primary ? new Color32(232, 236, 255, 255) : new Color32(180, 189, 238, 255)));
                Assert.That(label.characterSpacing, Is.EqualTo(2f));
                Assert.That(label.enableAutoSizing, Is.True);
                Assert.That(label.fontSizeMin, Is.EqualTo(24f));
                Assert.That(label.fontSizeMax, Is.EqualTo(primary ? 50f : 46f));
                Assert.That(label.textWrappingMode, Is.EqualTo(TMPro.TextWrappingModes.NoWrap));
                Assert.That(label.rectTransform.offsetMin, Is.EqualTo(new Vector2(0f, 12f)), "Centered on the face, above the 12 u lip.");
                Assert.That(label.rectTransform.offsetMax, Is.EqualTo(Vector2.zero));

                var rectBefore = ScreenRect(label.rectTransform);
                var pointer = new PointerEventData(events);
                control.OnPointerDown(pointer);
                Assert.That(image.overrideSprite, Is.SameAs(states.pressedSprite), control.name);
                Assert.That(ScreenRect(label.rectTransform), Is.EqualTo(rectBefore), "The label stays still while the face drops.");
                Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.MainMenu), "A press alone triggers nothing.");
                control.OnPointerUp(pointer);
                Assert.That(image.overrideSprite, Is.SameAs(image.sprite));
                control.interactable = false;
                Assert.That(image.overrideSprite, Is.SameAs(states.disabledSprite));
                control.interactable = true;
                Assert.That(image.overrideSprite, Is.SameAs(image.sprite));

                var hits = new List<RaycastResult>();
                events.RaycastAll(new PointerEventData(events) { position = onScreen.min + Vector2.one }, hits);
                Assert.That(hits, Is.Not.Empty, control.name);
                Assert.That(hits[0].gameObject, Is.SameAs(image.gameObject), control.name + ": the transparent corner still hits.");
                hits.Clear();
                events.RaycastAll(new PointerEventData(events) { position = onScreen.min - Vector2.one * 4 }, hits);
                Assert.That(hits.Any(h => h.gameObject.transform.IsChildOf(button)), Is.False, control.name);
            }

            // Every caption the menu can show, from the flow's own labels for no, partial and complete progression.
            int count = Read<LevelCatalog>(flow, "catalog").Count;
            var captions = new List<(TMPro.TMP_Text label, RectTransform button, string text)>();
            foreach (int progression in new[] { 0, 1, count })
            {
                typeof(GameFlowController).GetProperty("Progression").SetValue(flow, progression);
                menu.Show(flow.MainMenuActionLabel);
                var label = Read<TMPro.TMP_Text>(menu, "playLabel");
                captions.Add((label, (RectTransform)play.transform, label.text));
            }
            Assert.That(captions.Select(c => c.text), Is.EqualTo(new[] { "Play", "Continue", "Play Again" }));
            captions.Add((privacy.GetComponentInChildren<TMPro.TMP_Text>(), (RectTransform)privacy.transform, "Privacy Policy"));
            foreach (var (label, button, text) in captions)
            {
                label.text = text;
                label.ForceMeshUpdate();
                uint[] missing;
                Assert.That(label.font.HasCharacters(text, out missing, false, false), Is.True, text);
                Assert.That(label.fontSize, Is.EqualTo(label.fontSizeMax), text + " fits at its design size.");
                Assert.That(label.textInfo.lineCount, Is.EqualTo(1), text);
                Assert.That(label.isTextOverflowing, Is.False, text);
                Rect quads = DrawnGlyphs(label, button);
                Assert.That(quads.xMin >= button.rect.xMin && quads.xMax <= button.rect.xMax
                    && quads.yMin >= button.rect.yMin && quads.yMax <= button.rect.yMax, Is.True, text);
            }
        }

        // Step 11.2: the menu shows a decorative space background through a RawImage with the gameplay background's
        // top-anchored cover fit. The opaque base still blocks input. Phase 18.5: the menu has its own 720×1560
        // illustration (planets, nebulae, a distant galaxy); gameplay keeps the original starfield.
        [UnityTest]
        public IEnumerator MainMenu_SpaceBackground_MatchesGameplayCover_AndTakesNoInput([Values(false, true)] bool asymmetricSafeArea)
        {
            Assert.That(flow.ReturnToMenu(), Is.True);
            Assert.That(flow.Confirm(), Is.True);
            var menu = Read<MainMenuView>(flow, "mainMenu");
            var safe = hud.GetComponentInParent<SafeAreaLayout>();
            yield return null;
            if (asymmetricSafeArea)
            {
                safe.enabled = false;
                safe.ApplyLayout(new Rect(30f, 20f, Screen.width - 70f, Screen.height - 90f),
                    new Vector2Int(Screen.width, Screen.height), safe.GetComponentInParent<Canvas>().scaleFactor);
                yield return null;
            }
            Canvas.ForceUpdateCanvases();
            var gameplay = scene.GetRootGameObjects().Single(root => root.name == "GameplayBackgroundCanvas").GetComponentInChildren<RawImage>();
            var space = menu.transform.GetChild(0);
            Assert.That(space.name, Is.EqualTo("SpaceBackground"), "It draws first, over the opaque base and under the controls.");
            Assert.That(space.GetComponents<Component>().Select(c => c.GetType()),
                Is.EquivalentTo(new[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(AspectRatioFitter) }));
            var image = space.GetComponent<RawImage>();
            var fitter = space.GetComponent<AspectRatioFitter>();
            Assert.That(image.texture.name, Is.EqualTo("MenuBackground"));
            Assert.That(gameplay.texture.name, Is.EqualTo("GameplayBackground"), "Gameplay keeps the original starfield.");
            Assert.That(new Vector2(image.texture.width, image.texture.height),
                Is.EqualTo(new Vector2(gameplay.texture.width, gameplay.texture.height)), "The same 720×1560 size, so the same fit.");
            Assert.That(image.uvRect, Is.EqualTo(gameplay.uvRect));
            Assert.That(image.color, Is.EqualTo(Color.white));
            Assert.That(image.raycastTarget, Is.False);
            Assert.That(fitter.aspectMode, Is.EqualTo(AspectRatioFitter.AspectMode.EnvelopeParent));
            Assert.That(fitter.aspectRatio, Is.EqualTo(gameplay.GetComponent<AspectRatioFitter>().aspectRatio));
            Assert.That(image.rectTransform.pivot, Is.EqualTo(new Vector2(0.5f, 1f)));

            Rect menuCover = ScreenRect(image.rectTransform);
            Rect gameplayCover = BackgroundScreenRect(gameplay.rectTransform);
            Assert.That(Vector2.Distance(menuCover.min, gameplayCover.min), Is.LessThan(0.5f), "The same cover as gameplay.");
            Assert.That(Vector2.Distance(menuCover.max, gameplayCover.max), Is.LessThan(0.5f));
            Assert.That(menuCover.xMin <= 0.1f && menuCover.yMin <= 0.1f && menuCover.xMax >= Screen.width - 0.1f
                && Mathf.Abs(menuCover.yMax - Screen.height) < 0.1f, Is.True, "Top-anchored and covering the screen.");

            var baseImage = menu.GetComponent<Image>();
            Assert.That(baseImage.color.a, Is.EqualTo(1f));
            Assert.That(baseImage.raycastTarget, Is.True, "The opaque base still blocks the board.");
            var hits = new List<RaycastResult>();
            var events = EventSystem.current;
            events.RaycastAll(new PointerEventData(events) { position = new Vector2(Screen.width * 0.5f, 4f) }, hits);
            Assert.That(hits, Is.Not.Empty);
            Assert.That(hits[0].gameObject, Is.SameAs(menu.gameObject), "Touches away from the controls land on the base.");
        }

        [UnityTest]
        public IEnumerator MainMenu_PrivacyTouch_OpensOnceOnRelease_KeepsBoardGated_AndPlayStillWorks(
            [Values(false, true)] bool asymmetricSafeArea)
        {
            Assert.That(flow.ReturnToMenu(), Is.True);
            Assert.That(flow.Confirm(), Is.True);
            var menu = Read<MainMenuView>(flow, "mainMenu");
            var privacy = Read<Button>(menu, "privacyButton");
            var play = Read<Button>(menu, "playButton");
            var safe = hud.GetComponentInParent<SafeAreaLayout>();
            if (asymmetricSafeArea)
            {
                safe.enabled = false;
                safe.ApplyLayout(new Rect(120f, 90f, Screen.width - 200f, Screen.height - 190f),
                    new Vector2Int(Screen.width, Screen.height), safe.GetComponentInParent<Canvas>().scaleFactor);
            }
            yield return null;
            Canvas.ForceUpdateCanvases();
            Rect safeRect = ScreenRect(safe.SafeAreaRoot);
            Rect privacyRect = ScreenRect((RectTransform)privacy.transform);
            Rect playRect = ScreenRect((RectTransform)play.transform);
            Assert.That(safeRect.Contains(privacyRect.min) && safeRect.Contains(privacyRect.max), Is.True);
            Assert.That(safeRect.Contains(playRect.min) && safeRect.Contains(playRect.max), Is.True);
            Assert.That(privacyRect.Overlaps(playRect), Is.False);
            Assert.That(privacyRect.yMax, Is.LessThan(playRect.yMin), "Privacy is secondary, below Play.");
            float scale = safe.GetComponentInParent<Canvas>().scaleFactor;
            Assert.That(privacyRect.height / scale, Is.GreaterThanOrEqualTo(128f - 0.1f));
            Assert.That(privacy.GetComponentInChildren<TMPro.TMP_Text>().text, Is.EqualTo("Privacy Policy"));
            Assert.That(privacy.gameObject.activeInHierarchy && privacy.interactable, Is.True);
            var progress = bootstrap.LevelProgress;
            var types = boardView.GetComponentsInChildren<TileView>().Select(tile => tile.Type).ToArray();
            string label = Read<TMPro.TMP_Text>(menu, "playLabel").text;
            bool hadSave = PlayerPrefs.HasKey(progressKey);

            Vector2 point = ButtonPoint(privacy);
            QueuePress(20, point); yield return null; yield return null;
            Assert.That(openedUrls, Is.Empty, "The URL opens on release, not press.");
            QueueRelease(20, point); yield return null; yield return null;

            Assert.That(openedUrls, Is.EqualTo(new[] { GameFlowController.PrivacyPolicyUrl }));
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.MainMenu));
            Assert.That(bootstrap.LevelProgress, Is.SameAs(progress));
            Assert.That(boardView.GetComponentsInChildren<TileView>().Select(tile => tile.Type), Is.EqualTo(types));
            Assert.That(progress.MovesRemaining, Is.EqualTo(20));
            Assert.That(progress.Score, Is.Zero);
            Assert.That(PlayerPrefs.HasKey(progressKey), Is.EqualTo(hadSave));
            Assert.That(controller.enabled, Is.False);
            Assert.That(controller.SelectedPosition, Is.Null);
            Assert.That(controller.IsInputLocked, Is.False);
            Assert.That(Read<TMPro.TMP_Text>(menu, "playLabel").text, Is.EqualTo(label));
            Assert.That(menu.gameObject.activeInHierarchy, Is.True);

            // A fresh press after the browser request follows the unchanged primary-action path.
            point = ButtonPoint(play);
            QueuePress(21, point); yield return null; yield return null;
            QueueRelease(21, point); yield return null; yield return null;
            AssertFreshLevel(progress);
            Assert.That(openedUrls.Count, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Start_InitialDefinitionPreservesLevel1ConfigurationAndBoard()
        {
#if UNITY_EDITOR
            Assert.That(Read<int>(bootstrap, "width"), Is.EqualTo(BoardBootstrapTests.CatalogBoardWidth),
                "The catalog session fixture must match production board dimensions.");
            Assert.That(Read<int>(bootstrap, "height"), Is.EqualTo(BoardBootstrapTests.CatalogBoardHeight));
            Assert.That(Read<TileType[]>(bootstrap, "palette"), Is.EqualTo(BoardBootstrapTests.CatalogPalette),
                "Palette order affects seeded generation; catalog tests must use the production order.");
#endif
            var definition = Read<LevelCatalog>(flow, "catalog")[0];
            Assert.That(definition.Seed, Is.EqualTo(42));
            Assert.That(definition.StartingMoveCount, Is.EqualTo(20));
            Assert.That(definition.GoalTileType, Is.EqualTo(TileType.Red));
            Assert.That(definition.GoalTarget, Is.EqualTo(25));
            Assert.That(bootstrap.LevelProgress.MovesRemaining, Is.EqualTo(20));
            Assert.That(bootstrap.LevelProgress.GoalTileType, Is.EqualTo(TileType.Red));
            Assert.That(bootstrap.LevelProgress.GoalTarget, Is.EqualTo(25));
            var expected = BoardGenerator.GeneratePlayable(8, 8, new[]
            {
                TileType.Red, TileType.Green, TileType.Blue, TileType.Yellow, TileType.Purple, TileType.Orange
            }, 42);
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    var cell = new GridPosition(x, y);
                    Assert.That(boardView.GetTileView(cell).Type, Is.EqualTo(expected.GetTile(cell)), cell.ToString());
                }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Picking_CellCornersAcceptTouch_WhileOutsideBoardDoesNot()
        {
            var cell = new GridPosition(0, 0);
            TileView view = boardView.GetTileView(cell);
            int movesBefore = bootstrap.LevelProgress.MovesRemaining;
            int touchId = 1;
            foreach (Vector3 offset in new[]
                { new Vector3(-0.51f, 0f, 0f), new Vector3(0f, -0.51f, 0f) })
            {
                Vector2 point = inputCamera.WorldToScreenPoint(view.transform.position + offset);
                QueuePress(touchId, point);
                yield return null;
                yield return null;
                Assert.That(controller.SelectedPosition, Is.Null, "Taps just outside the board must not pick a tile.");
                QueueRelease(touchId++, point);
                yield return null;
            }

            foreach (Vector2 corner in new[]
                { new Vector2(-0.49f, -0.49f), new Vector2(-0.49f, 0.49f),
                    new Vector2(0.49f, -0.49f), new Vector2(0.49f, 0.49f) })
            {
                // Inset 0.01 units from each cell edge, including transparent corners of the image.
                Vector3 world = view.transform.position + new Vector3(corner.x, corner.y, 0f);
                Vector2 point = inputCamera.WorldToScreenPoint(world);
                GridPosition? previousSelection = controller.SelectedPosition;
                QueuePress(touchId, point);
                yield return null;
                yield return null;
                Assert.That(controller.SelectedPosition, Is.EqualTo(previousSelection), "Press alone does not commit a tap.");
                Assert.That(controller.IsInputLocked, Is.False, "Repeated taps on one tile must not start a move.");
                QueueRelease(touchId++, point);
                yield return null;
                yield return null;
                GridPosition? expectedAfterTap = previousSelection.HasValue ? (GridPosition?)null : cell;
                Assert.That(controller.SelectedPosition, Is.EqualTo(expectedAfterTap),
                    "Each corner tap must pick this cell: select it, then cancel it on the next tap.");
                Assert.That(view.transform.Find("SelectionHighlight").gameObject.activeInHierarchy,
                    Is.EqualTo(expectedAfterTap.HasValue));
                Assert.That(view.transform.Find("SelectionHighlight/SelectionUnderlay").gameObject.activeInHierarchy,
                    Is.EqualTo(expectedAfterTap.HasValue));
            }

            Assert.That(bootstrap.LevelProgress.MovesRemaining, Is.EqualTo(movesBefore));
        }

        [UnityTest]
        public IEnumerator Picking_PointsEitherSideOfSharedBorders_SelectTheirOwnCell()
        {
            var offsets = new[]
            {
                new Vector3(0.49f, 0f, 0f), new Vector3(0.51f, 0f, 0f),
                new Vector3(0f, 0.49f, 0f), new Vector3(0f, 0.51f, 0f)
            };
            var expected = new[]
            {
                new GridPosition(0, 0), new GridPosition(1, 0),
                new GridPosition(0, 0), new GridPosition(0, 1)
            };
            for (int i = 0; i < offsets.Length; i++)
            {
                Assert.That(flow.Restart(), Is.True);
                Assert.That(flow.Confirm(), Is.True);
                TileView origin = boardView.GetTileView(new GridPosition(0, 0));
                Assert.That(origin.transform.Find("SelectionHighlight/SelectionUnderlay").gameObject.activeInHierarchy,
                    Is.False, "Restart must clear the previous cue.");
                Vector2 point = inputCamera.WorldToScreenPoint(origin.transform.position + offsets[i]);
                QueuePress(i + 1, point);
                yield return null;
                yield return null;
                Assert.That(controller.SelectedPosition, Is.Null);
                Assert.That(controller.IsInputLocked, Is.False);
                QueueRelease(i + 1, point);
                yield return null;
                yield return null;
                Assert.That(controller.SelectedPosition, Is.EqualTo(expected[i]));
                var selected = boardView.GetTileView(expected[i]);
                Assert.That(selected.transform.Find("SelectionHighlight/SelectionUnderlay").gameObject.activeInHierarchy,
                    Is.True);
                Assert.That(origin.transform.Find("SelectionHighlight/SelectionUnderlay").gameObject.activeInHierarchy,
                    Is.EqualTo(origin == selected));
            }
        }

        [UnityTest]
        public IEnumerator CameraFit_KeepsBoardBetweenControls_AndTilePickingWorks()
        {
            yield return null;
            AssertCameraFitAndPicking();
        }

        [Test]
        public void GameplayBackground_UsesBoardCameraAndCannotReceiveInput()
        {
            var background = scene.GetRootGameObjects().Single(root => root.name == "GameplayBackgroundCanvas");
            var canvas = background.GetComponent<Canvas>();
            var image = background.GetComponentInChildren<RawImage>();
            var fitter = image.GetComponent<AspectRatioFitter>();
            Assert.That(canvas.isRootCanvas, Is.True);
            Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceCamera));
            Assert.That(canvas.worldCamera, Is.SameAs(inputCamera));
            Assert.That(canvas.planeDistance, Is.EqualTo(25f));
            Assert.That(canvas.sortingLayerName, Is.EqualTo("Default"));
            Assert.That(canvas.sortingOrder, Is.EqualTo(-100));
            Assert.That(hud.GetComponentInParent<Canvas>().renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
            Assert.That(image.rectTransform.parent, Is.SameAs(canvas.transform));
            Assert.That(image.rectTransform.pivot, Is.EqualTo(new Vector2(0.5f, 1f)));
            Assert.That(image.uvRect, Is.EqualTo(new Rect(0, 0, 1, 1)));
            Assert.That(fitter.aspectMode, Is.EqualTo(AspectRatioFitter.AspectMode.EnvelopeParent));
            var texture = (Texture2D)image.texture;
            Assert.That(new Vector2Int(texture.width, texture.height), Is.EqualTo(new Vector2Int(720, 1560)));
            Assert.That(fitter.aspectRatio, Is.EqualTo((float)texture.width / texture.height).Within(0.00001f));
            Assert.That(background.GetComponentsInChildren<BaseRaycaster>(true), Is.Empty);
            Assert.That(background.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(background.GetComponentsInChildren<Collider2D>(true), Is.Empty);
            Assert.That(background.GetComponentsInChildren<Graphic>(true).Any(graphic => graphic.raycastTarget), Is.False);
        }

        [UnityTest]
        public IEnumerator GameplayBackground_FillsViewportAndKeepsPickingWithAsymmetricInsets()
        {
            var background = scene.GetRootGameObjects().Single(root => root.name == "GameplayBackgroundCanvas");
            var image = background.GetComponentInChildren<RawImage>();
            var before = BackgroundScreenRect(image.rectTransform);
            float scale = Mathf.Max(Screen.width / 720f, Screen.height / 1560f);
            Assert.That(before.width, Is.EqualTo(720f * scale).Within(0.1f));
            Assert.That(before.height, Is.EqualTo(1560f * scale).Within(0.1f));
            Assert.That(before.center.x, Is.EqualTo(Screen.width * 0.5f).Within(0.1f));
            Assert.That(before.yMax, Is.EqualTo(Screen.height).Within(0.1f));
            AssertCameraFitAndPicking();

            var layout = hud.GetComponentInParent<SafeAreaLayout>();
            var canvas = layout.GetComponentInParent<Canvas>();
            layout.enabled = false;
            layout.ApplyLayout(new Rect(30f, 20f, Screen.width - 70f, Screen.height - 90f),
                new Vector2Int(Screen.width, Screen.height), canvas.scaleFactor);
            yield return null;
            yield return null;

            var after = BackgroundScreenRect(image.rectTransform);
            Assert.That(Vector2.Distance(after.min, before.min), Is.LessThan(0.1f));
            Assert.That(Vector2.Distance(after.max, before.max), Is.LessThan(0.1f));
            AssertCameraFitAndPicking();
        }

        [Test]
        public void BoardPanel_SortsBetweenBackgroundAndGems_AndHasNoInputComponents()
        {
            var gameRoot = scene.GetRootGameObjects().Single(root => root.name == "GameRoot");
            var panel = gameRoot.transform.Find("BoardPanel");
            Assert.That(panel, Is.Not.Null);
            Assert.That(gameRoot.transform.Find("BoardRoot"), Is.Not.Null);
            Assert.That(panel.localPosition, Is.EqualTo(Vector3.zero));
            Assert.That(panel.localRotation, Is.EqualTo(Quaternion.identity));
            Assert.That(panel.localScale, Is.EqualTo(Vector3.one));
            Assert.That(panel.childCount, Is.Zero);
            Assert.That(panel.GetComponents<Component>().Select(component => component.GetType()),
                Is.EquivalentTo(new[] { typeof(Transform), typeof(SpriteRenderer) }));

            var renderer = panel.GetComponent<SpriteRenderer>();
            Assert.That(renderer.enabled, Is.True);
            Assert.That(renderer.sprite.name, Is.EqualTo("BoardPanel"));
            Assert.That(renderer.sharedMaterial.name, Is.EqualTo("Sprite-Unlit-Default"));
            Assert.That(renderer.sortingLayerName, Is.EqualTo("Default"));
            Assert.That(renderer.sortingOrder, Is.EqualTo(-10));
            var background = scene.GetRootGameObjects().Single(root => root.name == "GameplayBackgroundCanvas").GetComponent<Canvas>();
            Assert.That(background.sortingLayerID, Is.EqualTo(renderer.sortingLayerID));
            Assert.That(background.sortingOrder, Is.LessThan(renderer.sortingOrder));
            foreach (var gem in gameRoot.transform.Find("BoardRoot").GetComponentsInChildren<SpriteRenderer>())
            {
                Assert.That(gem.sortingLayerID, Is.EqualTo(renderer.sortingLayerID));
                Assert.That(gem.sortingOrder, Is.GreaterThan(renderer.sortingOrder));
            }
        }

        [UnityTest]
        public IEnumerator BoardPanel_KeepsCheckerAndShellAligned_AfterAsymmetricInsets()
        {
            var panel = scene.GetRootGameObjects().Single(root => root.name == "GameRoot")
                .transform.Find("BoardPanel").GetComponent<SpriteRenderer>();
            var layout = hud.GetComponentInParent<SafeAreaLayout>();
            AssertPanelGeometryAndPicking(panel);

            layout.enabled = false;
            layout.ApplyLayout(new Rect(30f, 20f, Screen.width - 70f, Screen.height - 90f),
                new Vector2Int(Screen.width, Screen.height), layout.GetComponentInParent<Canvas>().scaleFactor);
            yield return null;
            yield return null;
            AssertPanelGeometryAndPicking(panel);
        }

        private void AssertPanelGeometryAndPicking(SpriteRenderer panel)
        {
            AssertCameraFitAndPicking();
            Vector3 first = boardView.GetTileView(new GridPosition(0, 0)).transform.position;
            Vector3 last = boardView.GetTileView(new GridPosition(7, 7)).transform.position;
            Assert.That(Vector2.Distance(panel.bounds.center, (first + last) / 2f), Is.LessThan(0.001f));
            float cell = Mathf.Abs(inputCamera.WorldToScreenPoint(first + Vector3.right).x -
                inputCamera.WorldToScreenPoint(first).x);
            float spriteWidth = inputCamera.WorldToScreenPoint(panel.bounds.max).x -
                inputCamera.WorldToScreenPoint(panel.bounds.min).x;
            Assert.That(spriteWidth * (960f / 1368f), Is.EqualTo(8f * cell).Within(0.1f));
            Assert.That(spriteWidth * (1008f / 1368f), Is.EqualTo(8.4f * cell).Within(0.1f));
            Vector2 extent = (Vector2)(last - first);
            Assert.That(Mathf.Abs(extent.x), Is.EqualTo(7f).Within(0.001f));
            Assert.That(Mathf.Abs(extent.y), Is.EqualTo(7f).Within(0.001f));
        }

        private Rect BackgroundScreenRect(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector2 lower = RectTransformUtility.WorldToScreenPoint(inputCamera, corners[0]);
            Vector2 upper = RectTransformUtility.WorldToScreenPoint(inputCamera, corners[2]);
            return Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y);
        }

        [UnityTest]
        public IEnumerator CameraFit_UpdatesAfterAnAsymmetricSafeAreaChange()
        {
            var layout = hud.GetComponentInParent<SafeAreaLayout>();
            var canvas = layout.GetComponentInParent<Canvas>();
            layout.enabled = false;
            layout.ApplyLayout(new Rect(30f, 20f, Screen.width - 70f, Screen.height - 90f),
                new Vector2Int(Screen.width, Screen.height), canvas.scaleFactor);

            yield return null;
            AssertCameraFitAndPicking();
        }

        [UnityTest]
        public IEnumerator CameraFit_NoRoom_WarnsOnceKeepsCamera_AndRecoversWhenLayoutChanges([Values(false, true)] bool recoverCompact)
        {
            var layout = hud.GetComponentInParent<SafeAreaLayout>();
            float scale = layout.GetComponentInParent<Canvas>().scaleFactor;
            var screenSize = new Vector2Int(Screen.width, Screen.height);
            Vector3 previousPosition = inputCamera.transform.position;
            float previousSize = inputCamera.orthographicSize;
            layout.enabled = false;

            LogAssert.Expect(LogType.Warning,
                "Board camera fitting paused: the HUD and bottom controls leave no room. Keeping the current camera until the layout changes.");
            layout.ApplyLayout(new Rect(0f, 0f, Screen.width, 200f * scale), screenSize, scale);
            // No room for the board: the bar keeps its minimum content width and its full height.
            Assert.That(layout.TopBar.rect.size, Is.EqualTo(new Vector2(HudTierLayout.CompactMinContentWidth, 112f)));
            for (int frame = 0; frame < 4; frame++)
            {
                yield return null;
                Assert.That(inputCamera.transform.position, Is.EqualTo(previousPosition));
                Assert.That(inputCamera.orthographicSize, Is.EqualTo(previousSize));
            }

            // Another unusable layout retries without warning again during the same no-room period.
            layout.ApplyLayout(new Rect(0f, 0f, Screen.width, 220f * scale), screenSize, scale);
            yield return null;
            yield return null;
            Assert.That(inputCamera.transform.position, Is.EqualTo(previousPosition));
            Assert.That(inputCamera.orthographicSize, Is.EqualTo(previousSize));
            LogAssert.NoUnexpectedReceived();

            // A changed usable layout must fit again rather than retaining a cached failed attempt.
            inputCamera.orthographicSize = 77f;
            inputCamera.transform.position = new Vector3(12f, 13f, previousPosition.z);
            Rect recoveryArea = recoverCompact ? new Rect(0, 0, Screen.width, 1440f * scale) : Screen.safeArea;
            layout.ApplyLayout(recoveryArea, screenSize, scale);
            HudTier tier = HudTierLayout.Select(recoveryArea.size / scale, layout.SideMargin);
            Assert.That(layout.TopBar.rect.height, Is.EqualTo(HudTierLayout.Metrics(tier).HudHeight));
            if (recoverCompact)
            {
                Assert.That(tier, Is.EqualTo(HudTier.Compact));
                CompactHudGeometry recovered = HudTierLayout.CompactHud(recoveryArea.size / scale, layout.SideMargin);
                Assert.That(recovered.Mode, Is.EqualTo(CompactHudMode.Aligned));
                Assert.That(recovered.ContentScale, Is.EqualTo(1f));
                Assert.That(layout.TopBar.rect.width, Is.EqualTo(recovered.Width).Within(0.001f));
                Assert.That(layout.TopBar.rect.height, Is.EqualTo(112f));
            }
            yield return null;
            yield return null;
            AssertCameraFitAndPicking();
        }

        // Compare either active tier to the old 96 u bar and 128 u buttons:
        // 120 px at 1080x1920 and 95.61 px with the 120/90 inset (an 880x1730 SafeArea).
        [UnityTest]
        public IEnumerator CameraFit_KeepsTheCellSizeOfThePreviousLayout(
            [Values(false, true)] bool inset, [Values(false, true)] bool compact)
        {
            var layout = hud.GetComponentInParent<SafeAreaLayout>();
            float scale = layout.GetComponentInParent<Canvas>().scaleFactor;
            Rect safe = inset ? new Rect(120f, 90f, Screen.width - 200f, Screen.height - 190f) : Screen.safeArea;
            if (compact)
                safe.height = 1440f * scale;
            layout.enabled = false;
            layout.ApplyLayout(safe, new Vector2Int(Screen.width, Screen.height), scale);
            yield return null;

            const float PreviousReservedHeight = 24f + 96f + 48f + 128f + 2f * SafeAreaLayout.BoardControlGap;
            float expected = Mathf.Min(safe.width / scale - 2f * layout.SideMargin, safe.height / scale - PreviousReservedHeight)
                / BoardCameraFraming.BoardEnvelopeSize * scale;
            Vector3 low = inputCamera.WorldToScreenPoint(new Vector3(-4f, -4f, 0f));
            Vector3 high = inputCamera.WorldToScreenPoint(new Vector3(4f, 4f, 0f));
            Assert.That((high.x - low.x) / 8f, Is.EqualTo(expected).Within(0.01f));
            Assert.That((high.y - low.y) / 8f, Is.EqualTo(expected).Within(0.01f));
            if (Screen.width == 1080 && Screen.height == 1920)
            {
                Assert.That(expected, Is.EqualTo(inset ? 95.609756f : 120f).Within(0.001f));
            }
            AssertCameraFitAndPicking();
        }

        [UnityTest]
        public IEnumerator Scene_ButtonRowUsesTheHudButtons_EdgeAligned_WithTierStyle([Values(HudTier.Compact, HudTier.Regular, HudTier.Tall)] HudTier tier)
        {
            var layout = hud.GetComponentInParent<SafeAreaLayout>();
            yield return ApplySafeArea(tier == HudTier.Tall ? new Rect(88, 30, 904, 1860)
                : new Rect(0, 0, 1080, tier == HudTier.Compact ? 1440 : 1920));
            var menu = Read<RectTransform>(layout, "menuButton");
            var restart = Read<RectTransform>(layout, "restartButton");
            Assert.That(menu, Is.SameAs(Read<Button>(hud, "gameplayMenuButton").transform));
            Assert.That(restart, Is.SameAs(Read<Button>(hud, "restartButton").transform));

            Assert.That(menu.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(menu.anchorMax, Is.EqualTo(Vector2.zero));
            Assert.That(menu.pivot, Is.EqualTo(Vector2.zero));
            Assert.That(menu.anchoredPosition, Is.EqualTo(Vector2.zero));
            Assert.That(restart.anchorMin, Is.EqualTo(new Vector2(1f, 0f)));
            Assert.That(restart.anchorMax, Is.EqualTo(new Vector2(1f, 0f)));
            Assert.That(restart.pivot, Is.EqualTo(new Vector2(1f, 0f)));
            Assert.That(restart.anchoredPosition, Is.EqualTo(Vector2.zero));

            Rect row = ScreenRect(layout.BottomControls);
            Rect left = ScreenRect(menu);
            Rect right = ScreenRect(restart);
            float scale = layout.GetComponentInParent<Canvas>().scaleFactor;
            Assert.That(left.xMin, Is.EqualTo(row.xMin).Within(0.1f));
            Assert.That(right.xMax, Is.EqualTo(row.xMax).Within(0.1f));
            Assert.That((right.xMin - left.xMax) / scale, Is.EqualTo(HudTierLayout.Metrics(tier).ButtonGap).Within(0.1f));

            foreach (RectTransform button in new[] { menu, restart })
            {
                var image = button.Find("Surface").GetComponent<Image>();
                var shadow = button.Find("Shadow").GetComponent<Image>();
                var control = button.GetComponent<Button>();
                Assert.That(image.color, Is.EqualTo(Color.white), button.name);
                Assert.That(control.targetGraphic, Is.SameAs(image));
                Assert.That(control.navigation.mode, Is.EqualTo(Navigation.Mode.None));
                Assert.That(image.alphaHitTestMinimumThreshold, Is.Zero);
                Assert.That(button.GetComponentsInChildren<Graphic>().Where(g => g.raycastTarget), Is.EquivalentTo(new[] {image}));
                Assert.That(ScreenRect(image.rectTransform), Is.EqualTo(ScreenRect(button)));
                Assert.That(image.type, Is.EqualTo(Image.Type.Sliced), button.name);
                Assert.That(control.transition, Is.EqualTo(Selectable.Transition.SpriteSwap), button.name);
                Assert.That(image.sprite.name, Is.EqualTo("Normal"));
                Assert.That(shadow.sprite.rect.height / shadow.pixelsPerUnit, Is.EqualTo(shadow.rectTransform.rect.height).Within(.01f));
                Assert.That(image.sprite.rect.height / image.pixelsPerUnit, Is.EqualTo(button.rect.height).Within(.01f));
                bool compact = tier == HudTier.Compact;
                float lip = compact ? 10f : 12f;
                float margin = compact ? 36f : 42f;
                float drop = compact ? 12f : 14f;
                Assert.That(shadow.rectTransform.offsetMin, Is.EqualTo(new Vector2(-margin, -margin-drop)));
                Assert.That(shadow.rectTransform.offsetMax, Is.EqualTo(new Vector2(margin, margin-drop)));
                Assert.That(shadow.sprite.border.x - image.sprite.border.x, Is.EqualTo(margin * 2));
                float cap = compact ? 68f : 80f;
                Assert.That(image.sprite.border, Is.EqualTo(new Vector4(cap, 0, cap, 0)));
                Assert.That(shadow.sprite.border, Is.EqualTo(new Vector4(cap + margin*2, 0, cap + margin*2, 0)));
                float size = compact ? 46f : tier == HudTier.Regular ? 50f : 52f;
                var label = button.GetComponentInChildren<TMPro.TMP_Text>();
                Assert.That(label.enableAutoSizing, Is.True, button.name);
                Assert.That(label.fontSizeMin, Is.EqualTo(24f), button.name);
                Assert.That(label.fontSizeMax, Is.EqualTo(size), button.name);
                Assert.That(label.characterSpacing, Is.EqualTo(compact ? 0f : 2f));
                Assert.That(label.rectTransform.offsetMin, Is.EqualTo(new Vector2(0, lip)));
                Assert.That(label.rectTransform.offsetMax, Is.EqualTo(Vector2.zero));
                Assert.That((ScreenRect(label.rectTransform).center.y - ScreenRect(button).yMin) / scale,
                    Is.EqualTo((button.rect.height + lip) / 2f).Within(.01f));
                Assert.That(label.textWrappingMode, Is.EqualTo(TMPro.TextWrappingModes.NoWrap), button.name);
                label.ForceMeshUpdate();
                Assert.That(label.fontSize, Is.EqualTo(size), button.name);
                Assert.That(label.font.name, Is.EqualTo("Fredoka-SemiBold SDF"));
                var material = label.fontSharedMaterial;
                Assert.That(material, Is.SameAs(menu.GetComponentInChildren<TMPro.TMP_Text>().fontSharedMaterial));
                Assert.That(material, Is.Not.SameAs(label.font.material));
                Assert.That(material.IsKeywordEnabled("UNDERLAY_ON"), Is.True);
                Assert.That((Color32)material.GetColor("_UnderlayColor"), Is.EqualTo(new Color32(5,8,40,153)));
                Assert.That(material.GetFloat("_UnderlaySoftness"), Is.Zero);
                Assert.That(material.GetFloat("_UnderlayOffsetX"), Is.Zero);
                float offsetAtFifty = material.GetFloat("_UnderlayOffsetY") * material.GetFloat("_GradientScale")
                    * material.GetFloat("_ScaleRatioC") * 50 * label.font.faceInfo.scale / label.font.faceInfo.pointSize;
                Assert.That(offsetAtFifty, Is.EqualTo(-2).Within(.01f));
#if UNITY_EDITOR
                if (button == restart) AssertPressedFaceShift(image.sprite, control.spriteState.pressedSprite,
                    Mathf.RoundToInt(label.rectTransform.offsetMin.y * image.pixelsPerUnit));
#endif
                var events = EventSystem.current;
                var pointer = new PointerEventData(events);
                var rectBefore = ScreenRect(label.rectTransform);
                control.OnPointerEnter(pointer);
                Assert.That(image.overrideSprite, Is.SameAs(control.spriteState.highlightedSprite));
                events.SetSelectedGameObject(control.gameObject);
                control.OnPointerExit(pointer);
                Assert.That(image.overrideSprite, Is.SameAs(control.spriteState.selectedSprite));
                Assert.That(control.spriteState.selectedSprite, Is.SameAs(control.spriteState.highlightedSprite));
                events.SetSelectedGameObject(null);
                Assert.That(image.overrideSprite, Is.SameAs(image.sprite));
                control.OnPointerDown(pointer);
                Assert.That(image.overrideSprite, Is.SameAs(control.spriteState.pressedSprite));
                control.OnPointerUp(pointer);
                control.interactable = false;
                Assert.That(image.overrideSprite, Is.SameAs(control.spriteState.disabledSprite));
                control.interactable = true;
                Assert.That(image.overrideSprite, Is.SameAs(image.sprite));
                Assert.That(ScreenRect(label.rectTransform), Is.EqualTo(rectBefore));
                Vector2 corner = ScreenRect(button).min + Vector2.one;
                var hits = new List<RaycastResult>();
                events.RaycastAll(new PointerEventData(events) {position = corner}, hits);
                Assert.That(hits[0].gameObject, Is.SameAs(image.gameObject));
                hits.Clear();
                events.RaycastAll(new PointerEventData(events) {position = corner - Vector2.one * 4}, hits);
                Assert.That(hits.Any(h => h.gameObject.transform.IsChildOf(button)), Is.False);
            }
            yield break;
        }

        // Labels are checked by their drawn glyph quads (the mesh TMP renders, SDF padding included), not by
        // textBounds, which follows the advance width. At the 220 u button minimum (a 544 u SafeArea) both labels
        // stay readable on one line and draw entirely inside their buttons.
        [UnityTest]
        public IEnumerator MinimumWidthButtons_LabelsDrawInsideTheirButtons()
        {
            yield return ApplyCenteredSafeArea(544f);

            foreach (string field in new[] { "gameplayMenuButton", "restartButton" })
            {
                RectTransform button = (RectTransform)Read<Button>(hud, field).transform;
                Assert.That(button.rect.width, Is.EqualTo(HudTierLayout.MinButtonWidth).Within(0.001f), field);
                var label = button.GetComponentInChildren<TMPro.TMP_Text>();
                label.ForceMeshUpdate();
                Assert.That(label.text, Is.EqualTo(field == "restartButton" ? "Restart" : "Settings"), field);
                if (field == "restartButton") Assert.That(label.fontSize, Is.EqualTo(46f), field);
                else Assert.That(label.fontSize, Is.InRange(40f, 46f), field);
                Assert.That(label.textInfo.lineCount, Is.EqualTo(1), field);
                var expectedMargin = field == "gameplayMenuButton" ? new Vector4(8f, 0f, 8f, 0f) : Vector4.zero;
                Rect quads = DrawnGlyphs(label, button, expectedMargin);
                Rect inside = button.rect;
                Assert.That(quads.xMin, Is.GreaterThanOrEqualTo(inside.xMin), field);
                Assert.That(quads.xMax, Is.LessThanOrEqualTo(inside.xMax), field);
                Assert.That(quads.yMin, Is.GreaterThanOrEqualTo(inside.yMin), field);
                Assert.That(quads.yMax, Is.LessThanOrEqualTo(inside.yMax), field);
            }
        }

        // Below the 220 u minimum the layout is unsupported: auto-size shrinks the label on one line, but it does not
        // guarantee that the padded glyph quads stay within a 98 u button.
        [UnityTest]
        public IEnumerator BelowMinimumButtons_LabelsAutoSizeOnOneLine_WithoutAFitGuarantee()
        {
            yield return ApplyCenteredSafeArea(300f);

            var restart = (RectTransform)Read<Button>(hud, "restartButton").transform;
            Assert.That(restart.rect.width, Is.EqualTo(98f).Within(0.001f));
            var label = restart.GetComponentInChildren<TMPro.TMP_Text>();
            Assert.That(label.fontSize, Is.InRange(24f, 45.99f), "Restart auto-sizes down, no lower than 24 u.");
            Assert.That(label.textInfo.lineCount, Is.EqualTo(1), "NoWrap keeps the label on one line.");
            Rect quads = DrawnGlyphs(label, restart);
            Assert.That(quads.width, Is.LessThan(restart.rect.width + 2f), "Measured overshoot stays about 1 u.");
        }

        private IEnumerator ApplyCenteredSafeArea(float canvasWidth)
        {
            var layout = hud.GetComponentInParent<SafeAreaLayout>();
            float scale = layout.GetComponentInParent<Canvas>().scaleFactor;
            layout.enabled = false;
            layout.ApplyLayout(new Rect((Screen.width - canvasWidth * scale) * 0.5f, 0f, canvasWidth * scale, Screen.height),
                new Vector2Int(Screen.width, Screen.height), scale);
            yield return null;
            Canvas.ForceUpdateCanvases();
            foreach (string field in new[] { "gameplayMenuButton", "restartButton" })
            {
                Read<Button>(hud, field).GetComponentInChildren<TMPro.TMP_Text>().ForceMeshUpdate();
            }
        }

        // The union of the visible characters' quads, in the button's local space. The label's text area is its own
        // rect minus its margins; the label rect itself is the button rect (stretched, zero offsets), checked here.
        private static Rect DrawnGlyphs(TMPro.TMP_Text label, RectTransform button, Vector4 expectedMargin = default)
        {
            Rect labelOnScreen = ScreenRect(label.rectTransform);
            Rect buttonOnScreen = ScreenRect(button);
            Assert.That(labelOnScreen.xMin, Is.EqualTo(buttonOnScreen.xMin).Within(0.1f), button.name);
            Assert.That(labelOnScreen.xMax, Is.EqualTo(buttonOnScreen.xMax).Within(0.1f), button.name);
            Assert.That(label.margin, Is.EqualTo(expectedMargin), button.name + ": expected text insets.");

            float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
            TMPro.TMP_TextInfo info = label.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMPro.TMP_CharacterInfo character = info.characterInfo[i];
                if (!character.isVisible) continue;
                Vector3 low = button.InverseTransformPoint(label.transform.TransformPoint(character.vertex_BL.position));
                Vector3 high = button.InverseTransformPoint(label.transform.TransformPoint(character.vertex_TR.position));
                xMin = Mathf.Min(xMin, low.x);
                yMin = Mathf.Min(yMin, low.y);
                xMax = Mathf.Max(xMax, high.x);
                yMax = Mathf.Max(yMax, high.y);
            }
            Assert.That(xMax, Is.GreaterThan(xMin), button.name + ": the label must draw visible characters.");
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        [UnityTest]
        public IEnumerator GameplayConfirmation_TouchOpensOnRelease_ThenCancelsOrConfirmsWithoutLeaking(
            [Values(ConfirmationIntent.Restart, ConfirmationIntent.Leave)] ConfirmationIntent intent,
            [Values(false, true)] bool confirm)
        {
            var first = new GridPosition(0, 0);
            Vector2 tilePoint = inputCamera.WorldToScreenPoint(boardView.GetTileView(first).transform.position);
            QueuePress(1, tilePoint);
            yield return null;
            yield return null;
            Assert.That(controller.SelectedPosition, Is.Null, "Press must not commit selection.");
            QueueRelease(1, tilePoint);
            yield return null;
            yield return null;
            Assert.That(controller.SelectedPosition, Is.EqualTo(first), "The scene must receive the completed real touch tap.");

            var before = bootstrap.LevelProgress;
            var button = Read<Button>(hud, intent == ConfirmationIntent.Restart ? "restartButton" : "gameplayMenuButton");
            if (intent == ConfirmationIntent.Leave)
            {
                yield return TapSettingsButton(42, button);
                Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Settings));
                Assert.That(controller.enabled, Is.False);
                button = Read<Button>(SettingsPanel, "mainMenuButton");
            }
            Vector2 point = ButtonPoint(button);
            if (intent == ConfirmationIntent.Restart)
                Assert.That(Physics2D.GetRayIntersection(inputCamera.ScreenPointToRay(point)).collider, Is.Null,
                    "Camera fitting must leave both gameplay controls clear of board colliders.");
            QueuePress(2, point);
            yield return null;
            yield return null;

            Assert.That(bootstrap.LevelProgress, Is.SameAs(before), "UI clicks fire on release.");
            Assert.That(controller.SelectedPosition, Is.EqualTo(first), "UI press must not change board selection.");
            QueueRelease(2, point);
            yield return null;
            yield return null;
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Confirmation));
            Assert.That(flow.PendingConfirmation, Is.EqualTo(intent));
            Assert.That(bootstrap.LevelProgress, Is.SameAs(before));
            Assert.That(controller.enabled, Is.False);
            Assert.That(controller.SelectedPosition, Is.EqualTo(first));
            Assert.That(boardView.GetTileView(first).transform.Find("SelectionHighlight").gameObject.activeSelf, Is.False);
            Assert.That(Read<Button>(hud, "restartButton").interactable
                || Read<Button>(hud, "gameplayMenuButton").interactable, Is.False);
            var prompt = Read<ConfirmationView>(flow, "confirmation");
            Rect dim = ScreenRect((RectTransform)prompt.transform);
            Assert.That(dim.min, Is.EqualTo(Vector2.zero));
            Assert.That(dim.width, Is.EqualTo(Screen.width).Within(0.1f));
            Assert.That(dim.height, Is.EqualTo(Screen.height).Within(0.1f));
            var card = Read<GameObject>(prompt, "card");
            var safe = hud.GetComponentInParent<SafeAreaLayout>();
            Rect safeRect = ScreenRect(safe.SafeAreaRoot);
            Rect cardRect = ScreenRect((RectTransform)card.transform);
            Assert.That(safeRect.Contains(cardRect.min) && safeRect.Contains(cardRect.max), Is.True);

            // The raw board picker must stay gated even where the full-screen dimmer covers a collider.
            QueuePress(3, tilePoint); yield return null; yield return null;
            QueueRelease(3, tilePoint); yield return null; yield return null;
            Assert.That(controller.SelectedPosition, Is.EqualTo(first));
            Assert.That(bootstrap.LevelProgress, Is.SameAs(before));
            var decision = Read<Button>(prompt, confirm ? "confirmButton" : "cancelButton");
            Vector2 decisionPoint = ButtonPoint(decision);
            QueuePress(4, decisionPoint); yield return null; yield return null;
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Confirmation), "A decision is also made on release.");
            QueueRelease(4, decisionPoint); yield return null; yield return null;
            Assert.That(prompt.gameObject.activeSelf || card.activeSelf, Is.False);
            Assert.That(flow.PendingConfirmation, Is.Null);
            if (!confirm)
            {
                Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Playing));
                Assert.That(bootstrap.LevelProgress, Is.SameAs(before));
                Assert.That(controller.enabled, Is.True);
                Assert.That(controller.SelectedPosition, Is.EqualTo(first));
                Assert.That(boardView.GetTileView(first).transform.Find("SelectionHighlight").gameObject.activeSelf, Is.True);
                Assert.That(controller.IsInputLocked, Is.False);
            }
            else if (intent == ConfirmationIntent.Restart) AssertFreshLevel(before);
            else
            {
                Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.MainMenu));
                Assert.That(bootstrap.LevelProgress, Is.SameAs(before));
                Assert.That(controller.enabled, Is.False);
                Assert.That(Read<MainMenuView>(flow, "mainMenu").gameObject.activeInHierarchy, Is.True);
            }
        }

        private void AssertCameraFitAndPicking()
        {
            var layout = hud.GetComponentInParent<SafeAreaLayout>();
            var canvas = layout.GetComponentInParent<Canvas>();
            Rect safe = ScreenRect(layout.SafeAreaRoot);
            Rect top = ScreenRect(layout.TopBar);
            Rect restart = ScreenRect(layout.BottomControls);
            float margin = layout.SideMargin * canvas.scaleFactor;
            float gap = SafeAreaLayout.BoardControlGap * canvas.scaleFactor;

            Vector3 low = inputCamera.WorldToScreenPoint(new Vector3(-4.1f, -4.1f, 0f));
            Vector3 high = inputCamera.WorldToScreenPoint(new Vector3(4.1f, 4.1f, 0f));
            Assert.That(low.x, Is.GreaterThanOrEqualTo(safe.xMin + margin - 0.1f));
            Assert.That(high.x, Is.LessThanOrEqualTo(safe.xMax - margin + 0.1f));
            Assert.That(low.y, Is.GreaterThanOrEqualTo(restart.yMax + gap - 0.1f));
            Assert.That(high.y, Is.LessThanOrEqualTo(top.yMin - gap + 0.1f));
            Assert.That((low.x + high.x) * 0.5f, Is.EqualTo(safe.center.x).Within(0.1f));
            Assert.That((low.y + high.y) * 0.5f,
                Is.EqualTo((restart.yMax + top.yMin) * 0.5f).Within(0.1f));

            var restartCenter = new Vector2(restart.center.x, restart.center.y);
            Assert.That(Physics2D.GetRayIntersection(inputCamera.ScreenPointToRay(restartCenter)).collider, Is.Null);
            foreach (string field in new[] { "restartButton", "gameplayMenuButton" })
            {
                Rect control = ScreenRect((RectTransform)Read<Button>(hud, field).transform);
                Assert.That(control.xMin, Is.GreaterThanOrEqualTo(restart.xMin - 0.1f));
                Assert.That(control.xMax, Is.LessThanOrEqualTo(restart.xMax + 0.1f));
                Assert.That(control.yMax, Is.LessThanOrEqualTo(restart.yMax + 0.1f));
                Assert.That(Physics2D.GetRayIntersection(inputCamera.ScreenPointToRay(control.center)).collider, Is.Null);
            }
            foreach (var cell in new[] { new GridPosition(0, 0), new GridPosition(7, 7) })
            {
                TileView view = boardView.GetTileView(cell);
                Vector2 point = inputCamera.WorldToScreenPoint(view.transform.position);
                Assert.That(Physics2D.GetRayIntersection(inputCamera.ScreenPointToRay(point)).collider,
                    Is.SameAs(view.GetComponent<Collider2D>()));
            }
        }

        private static Rect ScreenRect(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector2 lower = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            Vector2 upper = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            return Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y);
        }

        [UnityTest]
        public IEnumerator OutcomeAction_TouchAfterWon_StartsNextWithoutSelectingTheBoardUnderneath()
        {
            // Outcome calculation is already tested elsewhere. Supply the same resolved-move facts that
            // the controller reports to Bootstrap, then test the real touchscreen/UI restart path.
            var progress = bootstrap.LevelProgress;
            ReportMove(new ResolutionResult(Enumerable.Repeat(progress.GoalTileType, progress.GoalTarget)));
            Assert.That(bootstrap.LevelProgress.Status, Is.EqualTo(LevelStatus.Won));
            yield return CompleteCelebration();
            yield return VerifyOutcomeTouch(1);
        }

        [UnityTest]
        public IEnumerator Retry_TouchAfterLost_RestartsWithoutSelectingTheBoardUnderneath()
        {
            int moves = bootstrap.LevelProgress.MovesRemaining;
            for (int i = 0; i < moves; i++)
            {
                ReportMove(new ResolutionResult(Array.Empty<TileType>()));
            }
            Assert.That(bootstrap.LevelProgress.Status, Is.EqualTo(LevelStatus.Lost));
            yield return VerifyOutcomeTouch(0);
        }

        [UnityTest]
        public IEnumerator FinalOutcome_PlayAgainTouch_StartsLevelOneAndKeepsCompletedProgress()
        {
            int count = Read<LevelCatalog>(flow, "catalog").Count;
            for (int index = 0; index < count; index++)
            {
                var progress = bootstrap.LevelProgress;
                ReportMove(new ResolutionResult(Enumerable.Repeat(progress.GoalTileType, progress.GoalTarget)));
                yield return CompleteCelebration();
                if (index + 1 < count) Assert.That(flow.Next(), Is.True);
            }
            yield return null;
            Assert.That(Read<TMPro.TMP_Text>(hud, "outcomeTitleText").text, Is.EqualTo("All Levels Complete"));
            Assert.That(Read<TMPro.TMP_Text>(hud, "outcomeActionText").text, Is.EqualTo("Play Again"));
            Assert.That(flow.Next(), Is.False);
            yield return VerifyOutcomeTouch(0);
            Assert.That(PlayerPrefs.GetInt(progressKey), Is.EqualTo(count));
        }

        [UnityTest]
        public IEnumerator LegacyCodeFourProgress_IsIgnored_TheCampaignStartsAtLevelOne()
        {
            // Code 4 saved 6 under v1 after its final level. The redesigned twenty-level campaign deliberately starts
            // afresh under v2 (one-time approved reset); v1 is never read, migrated or changed.
            yield return ReloadWithRealProgression(legacy: 6, campaign: null);
            var menu = Read<MainMenuView>(flow, "mainMenu");
            Assert.That(Read<LevelCatalog>(flow, "catalog").Count, Is.EqualTo(20));
            Assert.That(flow.Progression, Is.Zero);
            Assert.That(Read<TMPro.TMP_Text>(menu, "playLabel").text, Is.EqualTo("Play"));
            Assert.That(PlayerPrefs.HasKey(CampaignProgressKey), Is.False, "Loading must not create a save.");

            yield return TapMenuPlay(menu, 70);
            Assert.That(flow.CurrentLevelIndex, Is.Zero);
            Assert.That(bootstrap.LevelProgress.MovesRemaining, Is.EqualTo(20));
            Assert.That(bootstrap.LevelProgress.GoalTileType, Is.EqualTo(TileType.Red));
            AssertHudLevel("1", "/ 20");
            Assert.That(PlayerPrefs.HasKey(CampaignProgressKey), Is.False, "Starting a level does not save.");
            Assert.That(PlayerPrefs.GetInt(LegacyProgressKey), Is.EqualTo(6), "The legacy value stays untouched.");
            AssertUnrelatedPreferencesUnchanged();
        }

        [UnityTest]
        public IEnumerator CampaignProgress_PersistsAcrossReopen_AndLegacyProgressCannotOverrideIt()
        {
            yield return ReloadWithRealProgression(legacy: 6, campaign: null);
            yield return TapMenuPlay(Read<MainMenuView>(flow, "mainMenu"), 71);

            // Wins save under v2 only.
            yield return WinCurrentLevel();
            Assert.That(PlayerPrefs.GetInt(CampaignProgressKey), Is.EqualTo(1));
            Assert.That(flow.Next(), Is.True);
            yield return WinCurrentLevel();
            Assert.That(PlayerPrefs.GetInt(CampaignProgressKey), Is.EqualTo(2));
            Assert.That(flow.Next(), Is.True);
            Assert.That(flow.CurrentLevelIndex, Is.EqualTo(2));

            // A loss and its retry neither lower nor advance the save.
            LoseCurrentLevel();
            yield return null;
            Assert.That(Read<TMPro.TMP_Text>(hud, "outcomeTitleText").text, Is.EqualTo("Out of Moves"));
            Assert.That(PlayerPrefs.GetInt(CampaignProgressKey), Is.EqualTo(2));
            Assert.That(flow.Retry(), Is.True);
            Assert.That(flow.CurrentLevelIndex, Is.EqualTo(2));
            Assert.That(PlayerPrefs.GetInt(CampaignProgressKey), Is.EqualTo(2));

            // Reopening resumes from v2; the larger legacy value is ignored and unchanged.
            yield return ReopenWithRealProgression();
            var menu = Read<MainMenuView>(flow, "mainMenu");
            Assert.That(flow.Progression, Is.EqualTo(2));
            Assert.That(Read<TMPro.TMP_Text>(menu, "playLabel").text, Is.EqualTo("Continue"));
            yield return TapMenuPlay(menu, 72);
            Assert.That(flow.CurrentLevelIndex, Is.EqualTo(2));
            AssertHudLevel("3", "/ 20");
            Assert.That(PlayerPrefs.GetInt(CampaignProgressKey), Is.EqualTo(2));
            Assert.That(PlayerPrefs.GetInt(LegacyProgressKey), Is.EqualTo(6));
            AssertUnrelatedPreferencesUnchanged();
        }

        [UnityTest]
        public IEnumerator CampaignCompletion_AfterLevelTwenty_PlayAgainKeepsTheSaveAcrossReopen()
        {
            yield return ReloadWithRealProgression(legacy: 6, campaign: 19);
            var menu = Read<MainMenuView>(flow, "mainMenu");
            Assert.That(flow.Progression, Is.EqualTo(19));
            Assert.That(Read<TMPro.TMP_Text>(menu, "playLabel").text, Is.EqualTo("Continue"));
            yield return TapMenuPlay(menu, 73);
            Assert.That(flow.CurrentLevelIndex, Is.EqualTo(19));
            AssertHudLevel("20", "/ 20");

            yield return WinCurrentLevel();
            yield return null;
            Assert.That(Read<TMPro.TMP_Text>(hud, "outcomeTitleText").text, Is.EqualTo("All Levels Complete"));
            Assert.That(Read<TMPro.TMP_Text>(hud, "outcomeActionText").text, Is.EqualTo("Play Again"));
            Assert.That(flow.Next(), Is.False);
            Assert.That(PlayerPrefs.GetInt(CampaignProgressKey), Is.EqualTo(20));
            yield return VerifyOutcomeTouch(0);
            AssertHudLevel("1", "/ 20");
            Assert.That(PlayerPrefs.GetInt(CampaignProgressKey), Is.EqualTo(20), "Play Again keeps the completed save.");

            yield return ReopenWithRealProgression();
            Assert.That(flow.Progression, Is.EqualTo(20));
            Assert.That(Read<TMPro.TMP_Text>(Read<MainMenuView>(flow, "mainMenu"), "playLabel").text,
                Is.EqualTo("Play Again"));
            Assert.That(PlayerPrefs.GetInt(LegacyProgressKey), Is.EqualTo(6));
            AssertUnrelatedPreferencesUnchanged();
        }

        // Snapshots the real progression and sound keys once, so TearDown can restore them even after a failure.
        // Then writes the requested progression (null deletes the key) and an unrelated sentinel, and starts the
        // scene through production initialization.
        private IEnumerator ReloadWithRealProgression(int? legacy, int? campaign)
        {
            if (!restoreRealProgression)
            {
                realLegacyProgress = SnapshotPreference(LegacyProgressKey);
                realCampaignProgress = SnapshotPreference(CampaignProgressKey);
                realSoundAtStart = SnapshotPreference(SoundPreference.DefaultKey);
                restoreRealProgression = true;
            }
            yield return SceneManager.UnloadSceneAsync(scene);
            WritePreference(LegacyProgressKey, legacy);
            WritePreference(CampaignProgressKey, campaign);
            PlayerPrefs.SetInt(progressKey + ".unrelated", 4242);
            PlayerPrefs.Save();
            yield return LoadScene(productionProgression: true);
        }

        private IEnumerator ReopenWithRealProgression()
        {
            yield return SceneManager.UnloadSceneAsync(scene);
            yield return LoadScene(productionProgression: true);
        }

        private static (bool has, int value) SnapshotPreference(string key)
        {
            return (PlayerPrefs.HasKey(key), PlayerPrefs.GetInt(key));
        }

        private static void WritePreference(string key, int? value)
        {
            if (value.HasValue) PlayerPrefs.SetInt(key, value.Value);
            else PlayerPrefs.DeleteKey(key);
        }

        private static void RestorePreference(string key, (bool has, int value) snapshot)
        {
            WritePreference(key, snapshot.has ? snapshot.value : (int?)null);
        }

        private IEnumerator TapMenuPlay(MainMenuView menu, int touchId)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            var play = Read<Button>(menu, "playButton");
            Vector2 point = ButtonPoint(play);
            Assert.That(HitsAt(point).FirstOrDefault().gameObject, Is.SameAs(play.image.gameObject));
            QueuePress(touchId, point); yield return null; yield return null;
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.MainMenu), "Press alone cannot start the level.");
            QueueRelease(touchId, point); yield return null; yield return null;
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Playing));
        }

        private void AssertHudLevel(string number, string total)
        {
            foreach (string field in new[] { "stats", "regularStats", "tallStats" })
            {
                var stats = Read<HudStatsView>(hud, field);
                Assert.That(Read<TMPro.TMP_Text>(stats, "levelNumberText").text, Is.EqualTo(number), field);
                Assert.That(Read<TMPro.TMP_Text>(stats, "levelTotalText").text, Is.EqualTo(total), field);
            }
        }

        private IEnumerator WinCurrentLevel()
        {
            var progress = bootstrap.LevelProgress;
            ReportMove(new ResolutionResult(Enumerable.Repeat(progress.GoalTileType, progress.GoalTarget)));
            yield return CompleteCelebration();
        }

        // The scene celebrates a win that leaves moves (or specials) to fire. Skip it as a player would, with a real
        // touch on the real Skip button, then wait for the genuine reveal. A win with nothing to celebrate is already
        // showing its outcome, so this does nothing then.
        private IEnumerator CompleteCelebration(int touchId = 120)
        {
            if (flow.Mode != GameFlowMode.Celebrating) yield break;
            var celebration = Read<VictoryCelebrationView>(bootstrap, "celebrationView");
            Assert.That(celebration.IsShowing, Is.True);
            yield return null;
            Canvas.ForceUpdateCanvases();
            var skip = Read<Button>(celebration, "skipButton");
            Vector2 point = CenterOf(skip);
            Assert.That(HitsAt(point).FirstOrDefault().gameObject, Is.SameAs(skip.image.gameObject));
            QueuePress(touchId, point); yield return null; yield return null;
            QueueRelease(touchId, point); yield return null; yield return null;
            float deadline = Time.realtimeSinceStartup + 10f;
            while (flow.Mode == GameFlowMode.Celebrating)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The skipped celebration did not reveal.");
                yield return null;
            }
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Outcome));
            Assert.That(celebration.IsShowing, Is.False);
        }

        private void LoseCurrentLevel()
        {
            for (int i = 0, moves = bootstrap.LevelProgress.MovesRemaining; i < moves; i++)
                ReportMove(new ResolutionResult(Array.Empty<TileType>()));
        }

        private void AssertUnrelatedPreferencesUnchanged()
        {
            Assert.That(SnapshotPreference(SoundPreference.DefaultKey), Is.EqualTo(realSoundAtStart), "Real sound preference");
            Assert.That(SnapshotPreference(RealMusicKey), Is.EqualTo(realMusicAtStart), "Real music preference");
            Assert.That(PlayerPrefs.GetInt(progressKey + ".unrelated", -1), Is.EqualTo(4242), "Unrelated preference");
        }

        [UnityTest]
        public IEnumerator OutcomeMenuTouch_ReturnsToMenuWithoutLeakingInputOrChangingTheSession(
            [Values(false, true)] bool won)
        {
            var progress = bootstrap.LevelProgress;
            if (won) ReportMove(new ResolutionResult(Enumerable.Repeat(progress.GoalTileType, progress.GoalTarget)));
            else
                for (int i = 0, moves = progress.MovesRemaining; i < moves; i++)
                    ReportMove(new ResolutionResult(Array.Empty<TileType>()));
            yield return CompleteCelebration();
            yield return null;
            var button = Read<Button>(hud, "outcomeMenuButton");
            var primary = Read<Button>(hud, "playAgainButton");
            var safe = hud.GetComponentInParent<SafeAreaLayout>();
            Rect safeRect = ScreenRect(safe.SafeAreaRoot);
            Rect buttonRect = ScreenRect((RectTransform)button.transform);
            Assert.That(safeRect.Contains(buttonRect.min) && safeRect.Contains(buttonRect.max), Is.True);
            Assert.That(buttonRect.Overlaps(ScreenRect((RectTransform)primary.transform)), Is.False);
            Assert.That(button.gameObject.activeInHierarchy && button.interactable, Is.True);
            Assert.That(Read<Button>(hud, "restartButton").interactable, Is.False);
            int saved = PlayerPrefs.GetInt(progressKey, 0);
            Vector2 point = ButtonPoint(button);
            QueuePress(1, point); yield return null; yield return null;
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Outcome), "Menu acts on release.");
            QueueRelease(1, point); yield return null; yield return null;

            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.MainMenu));
            Assert.That(bootstrap.LevelProgress, Is.SameAs(progress));
            Assert.That(PlayerPrefs.GetInt(progressKey, 0), Is.EqualTo(saved));
            Assert.That(controller.enabled, Is.False);
            Assert.That(controller.IsInputLocked, Is.False);
            Assert.That(controller.SelectedPosition, Is.Null);
            var menu = Read<MainMenuView>(flow, "mainMenu");
            Assert.That(menu.gameObject.activeInHierarchy, Is.True);
            Assert.That(Read<TMPro.TMP_Text>(menu, "playLabel").text, Is.EqualTo(won ? "Continue" : "Play"));
            Assert.That(controller.gameObject.activeInHierarchy, Is.True);
        }

        [UnityTest]
        public IEnumerator OutcomeDimmer_CoversTheScreen_WhileTheCardAndButtonsStayInSafeArea(
            [Values("Won", "Lost", "AllLevelsComplete")] string outcome, [Values(false, true)] bool asymmetricSafeArea)
        {
            yield return ReachOutcome(outcome);
            string expectedTitle = OutcomeTitle(outcome);
            var safe = hud.GetComponentInParent<SafeAreaLayout>();
            if (asymmetricSafeArea)
            {
                safe.enabled = false;
                safe.ApplyLayout(new Rect(120f, 90f, Screen.width - 200f, Screen.height - 190f),
                    new Vector2Int(Screen.width, Screen.height), safe.GetComponentInParent<Canvas>().scaleFactor);
            }
            yield return null;
            Canvas.ForceUpdateCanvases();

            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Outcome));
            Assert.That(Read<TMPro.TMP_Text>(hud, "outcomeTitleText").text, Is.EqualTo(expectedTitle));
            var dimmer = Read<GameObject>(hud, "outcomeDimmer");
            Assert.That(dimmer.activeInHierarchy, Is.True);
            Rect dim = ScreenRect((RectTransform)dimmer.transform);
            Assert.That(dim.xMin, Is.EqualTo(0f).Within(0.1f));
            Assert.That(dim.yMin, Is.EqualTo(0f).Within(0.1f));
            Assert.That(dim.width, Is.EqualTo(Screen.width).Within(0.1f));
            Assert.That(dim.height, Is.EqualTo(Screen.height).Within(0.1f));

            Rect safeRect = ScreenRect(safe.SafeAreaRoot);
            if (asymmetricSafeArea) Assert.That(safeRect.width, Is.LessThan(Screen.width), "The inset must be in effect.");
            var card = Read<GameObject>(hud, "outcomePanel").transform.Find("Card");
            Rect cardRect = ScreenRect((RectTransform)card);
            Assert.That(safeRect.Contains(cardRect.min) && safeRect.Contains(cardRect.max), Is.True);
            foreach (string field in new[] { "playAgainButton", "outcomeMenuButton" })
            {
                Rect button = ScreenRect((RectTransform)Read<Button>(hud, field).transform);
                Assert.That(safeRect.Contains(button.min) && safeRect.Contains(button.max), Is.True, field);
            }
            // The card's own sorting Canvas draws it, and takes its touches, above the later full-screen dimmer.
            var cardCanvas = card.GetComponent<Canvas>();
            Assert.That(cardCanvas.overrideSorting, Is.True);
            Assert.That(cardCanvas.sortingOrder, Is.GreaterThan(dimmer.GetComponentInParent<Canvas>().sortingOrder));
            Assert.That(card.GetComponent<GraphicRaycaster>(), Is.Not.Null);
            foreach (string field in new[] { "playAgainButton", "outcomeMenuButton" })
            {
                var button = Read<Button>(hud, field);
                var hits = new List<UnityEngine.EventSystems.RaycastResult>();
                var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
                    { position = CenterOf(button) };
                UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer, hits);
                Assert.That(hits, Is.Not.Empty, field);
                Assert.That(hits[0].gameObject.transform.IsChildOf(button.transform), Is.True,
                    field + ": the top UI hit is the card's button, not the dimmer.");
            }
        }

        [UnityTest]
        public IEnumerator OutcomeThenMenu_HiddenCardAndDimmerDoNotInterceptMenuTouches([Values(false, true)] bool won)
        {
            yield return ReachOutcome(won ? "Won" : "Lost");
            yield return null;
            Assert.That(flow.ReturnToMenu(), Is.True);
            yield return null;
            Canvas.ForceUpdateCanvases();
            var menu = Read<MainMenuView>(flow, "mainMenu");
            var play = Read<Button>(menu, "playButton");
            var privacy = Read<Button>(menu, "privacyButton");
            var card = Read<GameObject>(hud, "outcomePanel").transform.Find("Card");

            Assert.That(Read<GameObject>(hud, "outcomeDimmer").activeInHierarchy, Is.False, "The menu is not dimmed.");
            Assert.That(card.gameObject.activeInHierarchy, Is.False, "The outcome card is not drawn on the menu.");
            // Precondition: the card's area overlaps the menu buttons, so a stray card raycast would be caught.
            Assert.That(ScreenRect((RectTransform)card).Overlaps(ScreenRect((RectTransform)play.transform)), Is.True);
            // The same UI raycast the input module uses must not reach anything on the hidden card,
            // including where its own buttons are (a tap there would otherwise be swallowed silently).
            foreach (string field in new[] { "playAgainButton", "outcomeMenuButton" })
            {
                var hits = new List<UnityEngine.EventSystems.RaycastResult>();
                var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
                    { position = CenterOf(Read<Button>(hud, field)) };
                UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer, hits);
                Assert.That(hits.Any(hit => hit.gameObject.transform.IsChildOf(card)), Is.False, field);
            }

            var progress = bootstrap.LevelProgress;
            Vector2 point = CenterOf(privacy);
            QueuePress(30, point); yield return null; yield return null;
            QueueRelease(30, point); yield return null; yield return null;
            Assert.That(openedUrls, Is.EqualTo(new[] { GameFlowController.PrivacyPolicyUrl }));
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.MainMenu));

            point = CenterOf(play);
            QueuePress(31, point); yield return null; yield return null;
            QueueRelease(31, point); yield return null; yield return null;
            AssertFreshLevel(progress);
            Assert.That(flow.CurrentLevelIndex, Is.EqualTo(won ? 1 : 0));
            Assert.That(Read<GameObject>(hud, "outcomeDimmer").activeInHierarchy, Is.False);
        }

        // Step 11.1: both modal cards reuse the Regular HUD shell (drawn twice for near-opaque coverage) and the
        // Compact gameplay button art. The button's own Image is its face: the only raycast target, hit on its full
        // rectangle, swapping sprites while the label stays put. The sprites slice only horizontally, so each button
        // must be exactly the sprite's native height.
        [UnityTest]
        public IEnumerator ModalCards_ReuseHudShellAndCompactButtonArt_WithRectangularFaceHits()
        {
            Assert.That(flow.Restart(), Is.True);
            yield return null;
            var prompt = Read<ConfirmationView>(flow, "confirmation");
            AssertModalCardStyle(Read<GameObject>(prompt, "card"),
                Read<Button>(prompt, "cancelButton"), Read<Button>(prompt, "confirmButton"));
            Assert.That(flow.CancelConfirmation(), Is.True);

            yield return ReachOutcome("Won");
            yield return null;
            AssertModalCardStyle(Read<GameObject>(hud, "outcomePanel").transform.Find("Card").gameObject,
                Read<Button>(hud, "playAgainButton"), Read<Button>(hud, "outcomeMenuButton"));
        }

        private void AssertModalCardStyle(GameObject card, Button left, Button right)
        {
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)card.transform;
            Assert.That(rect.rect.size, Is.EqualTo(new Vector2(640f, 440f)), card.name);
            var shell = card.GetComponent<Image>();
            var second = card.transform.GetChild(0);
            Assert.That(second.name, Is.EqualTo("SecondShellLayer"), card.name + ": the second shell draws first, under the content.");
            Assert.That(second.GetComponents<Component>().Select(c => c.GetType()),
                Is.EquivalentTo(new[] { typeof(RectTransform), typeof(CanvasRenderer), typeof(Image) }));
            Assert.That(ScreenRect((RectTransform)second), Is.EqualTo(ScreenRect(rect)));
            foreach (var layer in new[] { shell, second.GetComponent<Image>() })
            {
                Assert.That(layer.sprite.name, Is.EqualTo("HudShell"), card.name);
                Assert.That(layer.sprite, Is.SameAs(shell.sprite));
                Assert.That(layer.sprite.rect.size, Is.EqualTo(new Vector2(200f, 880f)), "The Regular shell: 440 u tall at 200 PPU.");
                Assert.That(layer.sprite.border, Is.EqualTo(new Vector4(96f, 96f, 96f, 96f)));
                Assert.That(layer.type, Is.EqualTo(Image.Type.Sliced));
                Assert.That(layer.color, Is.EqualTo(Color.white));
                Assert.That(layer.raycastTarget, Is.False, card.name + ": decorative shells never take touches.");
            }
            var cardCanvas = card.GetComponent<Canvas>();
            Assert.That(cardCanvas.overrideSorting, Is.True);
            Assert.That(cardCanvas.sortingOrder, Is.EqualTo(1));
            Assert.That(card.GetComponent<GraphicRaycaster>(), Is.Not.Null);
            Assert.That(card.GetComponentsInChildren<Graphic>().Where(g => g.raycastTarget),
                Is.EquivalentTo(new Graphic[] { left.targetGraphic, right.targetGraphic }));

            var gameplayLabel = Read<Button>(hud, "restartButton").GetComponentInChildren<TMPro.TMP_Text>();
            var events = EventSystem.current;
            foreach (var control in new[] { left, right })
            {
                var button = (RectTransform)control.transform;
                var image = control.GetComponent<Image>();
                Assert.That(control.targetGraphic, Is.SameAs(image), control.name);
                Assert.That(image.color, Is.EqualTo(Color.white), control.name);
                Assert.That(image.type, Is.EqualTo(Image.Type.Sliced));
                Assert.That(image.alphaHitTestMinimumThreshold, Is.Zero);
                Assert.That(image.sprite.name, Is.EqualTo("Normal"));
                Assert.That(image.sprite.rect.size, Is.EqualTo(new Vector2(144f, 224f)), "The Compact button set.");
                Assert.That(image.sprite.border, Is.EqualTo(new Vector4(68f, 0f, 68f, 0f)));
                Assert.That(button.rect.size, Is.EqualTo(new Vector2(268f, 112f)), control.name);
                Assert.That(image.sprite.rect.height / image.pixelsPerUnit, Is.EqualTo(button.rect.height).Within(.01f),
                    "Native height: the art has no vertical slicing.");
                Assert.That(control.transition, Is.EqualTo(Selectable.Transition.SpriteSwap));
                Assert.That(control.navigation.mode, Is.EqualTo(Navigation.Mode.None));
                var states = control.spriteState;
                Assert.That(new[] { states.highlightedSprite.name, states.pressedSprite.name, states.disabledSprite.name },
                    Is.EqualTo(new[] { "Highlighted", "Pressed", "Disabled" }));
                Assert.That(states.selectedSprite, Is.SameAs(states.highlightedSprite));
                foreach (var state in new[] { states.highlightedSprite, states.pressedSprite, states.disabledSprite })
                    Assert.That(state.rect.size, Is.EqualTo(image.sprite.rect.size), state.name);

                var label = button.GetComponentInChildren<TMPro.TMP_Text>();
                Assert.That(label.transform.parent, Is.SameAs(button));
                Assert.That(label.font.name, Is.EqualTo("Fredoka-SemiBold SDF"));
                Assert.That(label.fontSharedMaterial, Is.SameAs(gameplayLabel.fontSharedMaterial), "The gameplay button label material.");
                Assert.That(label.fontStyle, Is.EqualTo(TMPro.FontStyles.Normal));
                Assert.That((Color32)label.color, Is.EqualTo(new Color32(232, 236, 255, 255)));
                Assert.That(label.enableAutoSizing, Is.True);
                Assert.That(label.fontSizeMin, Is.EqualTo(24f));
                Assert.That(label.fontSizeMax, Is.EqualTo(46f));
                Assert.That(label.textWrappingMode, Is.EqualTo(TMPro.TextWrappingModes.NoWrap));
                Assert.That(label.rectTransform.offsetMin, Is.EqualTo(new Vector2(0f, 10f)), "Centered on the face, above the 10 u lip.");
                Assert.That(label.rectTransform.offsetMax, Is.EqualTo(Vector2.zero));
                label.ForceMeshUpdate();
                Assert.That(label.fontSize, Is.EqualTo(46f), label.text);
                Assert.That(label.textInfo.lineCount, Is.EqualTo(1));
                Rect quads = DrawnGlyphs(label, button);
                Assert.That(quads.xMin >= button.rect.xMin && quads.xMax <= button.rect.xMax
                    && quads.yMin >= button.rect.yMin && quads.yMax <= button.rect.yMax, Is.True, label.text);

                var rectBefore = ScreenRect(label.rectTransform);
                var pointer = new PointerEventData(events);
                control.OnPointerDown(pointer);
                Assert.That(image.overrideSprite, Is.SameAs(states.pressedSprite), control.name);
                Assert.That(ScreenRect(label.rectTransform), Is.EqualTo(rectBefore), "The label stays still while the face drops.");
                control.OnPointerUp(pointer);
                Assert.That(image.overrideSprite, Is.SameAs(image.sprite));
                control.interactable = false;
                Assert.That(image.overrideSprite, Is.SameAs(states.disabledSprite));
                control.interactable = true;
                Assert.That(image.overrideSprite, Is.SameAs(image.sprite));

                // Transparent sprite corners still hit: the whole rectangle is the touch target, as before.
                var hits = new List<RaycastResult>();
                events.RaycastAll(new PointerEventData(events) { position = ScreenRect(button).min + Vector2.one }, hits);
                Assert.That(hits, Is.Not.Empty, control.name);
                Assert.That(hits[0].gameObject, Is.SameAs(image.gameObject), control.name);
                hits.Clear();
                events.RaycastAll(new PointerEventData(events) { position = ScreenRect(button).min - Vector2.one * 4 }, hits);
                Assert.That(hits.Any(h => h.gameObject.transform.IsChildOf(button)), Is.False, control.name);
            }
        }

        // Step 11.1: every prompt and outcome title, message, number and button caption uses Fredoka, has every glyph
        // in its Static atlas without a fallback, and draws on one line inside its box; the text sits above the buttons.
        [UnityTest]
        public IEnumerator ModalText_UsesFredokaAndFitsOnOneLine_ForEveryPromptAndOutcome(
            [Values("Restart", "Leave", "Lost", "Won", "AllLevelsComplete")] string state)
        {
            GameObject card;
            Button[] buttons;
            var ink = new Color32(244, 246, 255, 255);
            var muted = new Color32(180, 189, 238, 255);
            if (state == "Restart" || state == "Leave")
            {
                Assert.That(state == "Restart" ? flow.Restart() : flow.ReturnToMenu(), Is.True);
                var prompt = Read<ConfirmationView>(flow, "confirmation");
                card = Read<GameObject>(prompt, "card");
                buttons = new[] { Read<Button>(prompt, "cancelButton"), Read<Button>(prompt, "confirmButton") };
            }
            else
            {
                yield return ReachOutcome(state);
                card = Read<GameObject>(hud, "outcomePanel").transform.Find("Card").gameObject;
                buttons = new[] { Read<Button>(hud, "playAgainButton"), Read<Button>(hud, "outcomeMenuButton") };
            }
            yield return null;
            Canvas.ForceUpdateCanvases();
            float buttonsTop = buttons.Max(b => ScreenRect((RectTransform)b.transform).yMax);

            var texts = card.GetComponentsInChildren<TMPro.TMP_Text>().Where(t => !buttons.Any(b => t.transform.IsChildOf(b.transform))).ToList();
            Assert.That(texts.Select(t => t.name), Is.EquivalentTo(state == "Restart" || state == "Leave"
                ? new[] { "Title", "Message" } : new[] { "OutcomeTitle", "FinalScoreLabel", "OutcomeScore" }));
            var samples = new Dictionary<TMPro.TMP_Text, string[]>();
            foreach (var text in texts) samples[text] = new[] { text.text };
            var score = texts.FirstOrDefault(t => t.name == "OutcomeScore");
            if (score != null) samples[score] = new[] { score.text, "0", "2500", "9999999" };

            foreach (var text in texts)
            {
                bool title = text.name == "Title" || text.name == "OutcomeTitle";
                bool message = text.name == "Message";
                bool label = text.name == "FinalScoreLabel";
                Assert.That(text.font.name, Is.EqualTo(message ? "Fredoka-Medium SDF" : "Fredoka-SemiBold SDF"), text.name);
                Assert.That(text.fontSharedMaterial, Is.SameAs(text.font.material), text.name + ": the font's base material.");
                Assert.That(text.fontStyle, Is.EqualTo(TMPro.FontStyles.Normal), text.name + ": no faux bold on SemiBold.");
                Assert.That((Color32)text.color, Is.EqualTo(message || label ? muted : ink), text.name);
                Assert.That(text.characterSpacing, Is.EqualTo(label ? 12f : 0f), text.name + ": only the caps label is tracked.");
                foreach (string sample in samples[text])
                {
                    text.text = sample;
                    text.ForceMeshUpdate();
                    uint[] missing;
                    Assert.That(text.font.HasCharacters(sample, out missing, false, false), Is.True, sample);
                    Assert.That(text.fontSize, Is.EqualTo(title ? 60f : message || label ? 32f : 56f), sample);
                    Assert.That(text.textInfo.lineCount, Is.EqualTo(1), sample);
                    Assert.That(text.isTextOverflowing, Is.False, sample);
                    Rect box = text.rectTransform.rect;
                    Assert.That(text.margin, Is.EqualTo(Vector4.zero), text.name);
                    TMPro.TMP_TextInfo info = text.textInfo;
                    for (int i = 0; i < info.characterCount; i++)
                    {
                        TMPro.TMP_CharacterInfo character = info.characterInfo[i];
                        if (!character.isVisible) continue;
                        Assert.That(character.vertex_BL.position.x >= box.xMin && character.vertex_TR.position.x <= box.xMax
                            && character.vertex_BL.position.y >= box.yMin && character.vertex_TR.position.y <= box.yMax,
                            Is.True, $"'{sample}' character {i} draws outside {text.name}.");
                    }
                }
                text.text = samples[text][0];
                text.ForceMeshUpdate();
                Assert.That(ScreenRect(text.rectTransform).yMin, Is.GreaterThan(buttonsTop), text.name + " sits above the buttons.");
            }

            // The captions this state shows, including Leave, Retry and Play Again, draw at the design size on one
            // line with every glyph in the Static atlas and every glyph quad inside the button.
            var captions = new Dictionary<string, string[]>
            {
                { "Restart", new[] { "Cancel", "Restart" } }, { "Leave", new[] { "Cancel", "Leave" } },
                { "Lost", new[] { "Retry", "Menu" } }, { "Won", new[] { "Next Level", "Menu" } },
                { "AllLevelsComplete", new[] { "Play Again", "Menu" } },
            };
            for (int index = 0; index < buttons.Length; index++)
            {
                var button = (RectTransform)buttons[index].transform;
                var caption = button.GetComponentInChildren<TMPro.TMP_Text>();
                caption.ForceMeshUpdate();
                Assert.That(caption.text, Is.EqualTo(captions[state][index]), button.name);
                Assert.That(caption.font.name, Is.EqualTo("Fredoka-SemiBold SDF"), caption.text);
                uint[] missing;
                Assert.That(caption.font.HasCharacters(caption.text, out missing, false, false), Is.True, caption.text);
                Assert.That(caption.fontSize, Is.EqualTo(46f), caption.text);
                Assert.That(caption.textInfo.lineCount, Is.EqualTo(1), caption.text);
                Assert.That(caption.isTextOverflowing, Is.False, caption.text);
                Rect quads = DrawnGlyphs(caption, button);
                Assert.That(quads.xMin >= button.rect.xMin && quads.xMax <= button.rect.xMax
                    && quads.yMin >= button.rect.yMin && quads.yMax <= button.rect.yMax, Is.True, caption.text);
            }
        }

        // Reaches an outcome through the same resolved-move facts the controller reports. Each win's celebration is
        // skipped through the real Skip button before the next step; OutcomeTitle gives the title to expect.
        private IEnumerator ReachOutcome(string outcome)
        {
            if (outcome == "Lost")
            {
                for (int i = 0, moves = bootstrap.LevelProgress.MovesRemaining; i < moves; i++)
                    ReportMove(new ResolutionResult(Array.Empty<TileType>()));
                yield break;
            }
            int count = outcome == "AllLevelsComplete"
                ? Read<LevelCatalog>(flow, "catalog").Count - flow.CurrentLevelIndex : 1;
            for (int index = 0; index < count; index++)
            {
                var progress = bootstrap.LevelProgress;
                ReportMove(new ResolutionResult(Enumerable.Repeat(progress.GoalTileType, progress.GoalTarget)));
                yield return CompleteCelebration();
                if (index + 1 < count) Assert.That(flow.Next(), Is.True);
            }
        }

        private static string OutcomeTitle(string outcome)
        {
            if (outcome == "Lost") return "Out of Moves";
            return outcome == "AllLevelsComplete" ? "All Levels Complete" : "Level Complete!";
        }

        private static Vector2 CenterOf(Button button)
        {
            var rect = (RectTransform)button.transform;
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }

        private IEnumerator VerifyOutcomeTouch(int expectedLevelIndex)
        {
            var before = bootstrap.LevelProgress;
            Assert.That(controller.enabled, Is.False);
            yield return null;
            var button = Read<Button>(hud, "playAgainButton");
            Assert.That(button.gameObject.activeInHierarchy && button.interactable, Is.True);
            Vector2 point = ButtonPoint(button);
            QueuePress(1, point);
            yield return null;
            yield return null;

            Assert.That(bootstrap.LevelProgress, Is.SameAs(before));
            Assert.That(controller.SelectedPosition, Is.Null);
            Assert.That(controller.IsInputLocked, Is.False);
            QueueRelease(1, point);
            yield return null;
            yield return null;
            AssertFreshLevel(before);
            Assert.That(flow.CurrentLevelIndex, Is.EqualTo(expectedLevelIndex));
        }

        private void AssertFreshLevel(LevelProgress before)
        {
            Assert.That(bootstrap.LevelProgress, Is.Not.SameAs(before), "The real UI button must request a fresh session.");
            Assert.That(bootstrap.LevelProgress.Status, Is.EqualTo(LevelStatus.Playing));
            Assert.That(bootstrap.LevelProgress.MovesRemaining,
                Is.EqualTo(Read<LevelCatalog>(flow, "catalog")[flow.CurrentLevelIndex].StartingMoveCount));
            Assert.That(bootstrap.LevelProgress.Score, Is.Zero);
            Assert.That(bootstrap.LevelProgress.GoalProgress, Is.Zero);
            Assert.That(controller.enabled, Is.True);
            Assert.That(controller.SelectedPosition, Is.Null);
            Assert.That(controller.IsInputLocked, Is.False);
            Assert.That(Read<GameObject>(hud, "outcomePanel").activeSelf, Is.False);
        }

        private Vector2 ButtonPoint(Button button)
        {
            var rect = (RectTransform)button.transform;
            // Prefer a point also occupied by a tile, when the outcome button overlays the board.
            // This exercises terminal-state protection rather than relying on an empty gap between tiles.
            foreach (var view in boardView.GetComponentsInChildren<TileView>())
            {
                Vector2 point = inputCamera.WorldToScreenPoint(view.transform.position);
                if (RectTransformUtility.RectangleContainsScreenPoint(rect, point))
                {
                    return point;
                }
            }
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }

#if UNITY_EDITOR
        private static void AssertPressedFaceShift(Sprite normal, Sprite pressed, int lipPixels)
        {
            Color32[] Pixels(Sprite sprite)
            {
                var texture = new Texture2D(2, 2);
                try
                {
                    var bytes = System.IO.File.ReadAllBytes(UnityEditor.AssetDatabase.GetAssetPath(sprite));
                    Assert.That(texture.LoadImage(bytes), Is.True);
                    return texture.GetPixels32();
                }
                finally { UnityEngine.Object.DestroyImmediate(texture); }
            }
            var rest = Pixels(normal);
            var down = Pixels(pressed);
            int width = (int)normal.rect.width, height = (int)normal.rect.height;
            Assert.That(pressed.rect.size, Is.EqualTo(normal.rect.size));
            int middle = width / 2;
            Assert.That(rest[middle], Is.Not.EqualTo(down[middle]), "The lip is exposed only at rest.");
            for (int y = 0; y < height - lipPixels; y++)
                Assert.That(down[y * width + middle], Is.EqualTo(rest[(y + lipPixels) * width + middle]), $"Face row {y}");
        }
#endif

        [UnityTest]
        public IEnumerator Restart_HeldAcrossTierSwitch_ClicksOnlyOnReleaseInside([Values(false, true)] bool outside)
        {
            yield return ApplySafeArea(new Rect(0, 0, 1080, 1440));
            var button = Read<Button>(hud, "restartButton");
            var surface = button.image;
            var label = button.GetComponentInChildren<TMPro.TMP_Text>();
            Rect original = ScreenRect(surface.rectTransform);
            var point = new Vector2(original.center.x, original.yMax - 20);
            var labelAtRest = ScreenRect(label.rectTransform);
            var session = bootstrap.LevelProgress;
            int clicks = 0;
            button.onClick.AddListener(() => clicks++);
            QueuePress(54, point); yield return null; yield return null;
            var compactPressed = button.spriteState.pressedSprite;
            Assert.That(surface.overrideSprite, Is.SameAs(compactPressed));
            Assert.That(ScreenRect(label.rectTransform), Is.EqualTo(labelAtRest));
            Assert.That(ScreenRect(surface.rectTransform), Is.EqualTo(original));

            yield return ApplySafeArea(new Rect(0, 0, 1080, 1920));
            Rect regular = ScreenRect(surface.rectTransform);
            Assert.That(original.Contains(point) && regular.Contains(point), Is.True);
            Assert.That(button.spriteState.pressedSprite, Is.Not.SameAs(compactPressed));
            Assert.That(surface.overrideSprite, Is.SameAs(button.spriteState.pressedSprite));
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Playing));
            Assert.That(clicks, Is.Zero);
            if (outside)
            {
                point = regular.max + Vector2.one * 10;
                input.MoveTouch(54, point, queueEventOnly: true, screen: touchscreen);
                yield return null; yield return null;
            }
            QueueRelease(54, point); yield return null; yield return null;
            Assert.That(clicks, Is.EqualTo(outside ? 0 : 1));
            Assert.That(bootstrap.LevelProgress, Is.SameAs(session));
            if (outside)
            {
                Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Playing));
                Assert.That(surface.overrideSprite, Is.SameAs(surface.sprite));
                // A cancelled drag must also leave the control ready for the next ordinary tap.
                QueuePress(55, regular.center); yield return null; yield return null;
                QueueRelease(55, regular.center); yield return null; yield return null;
                Assert.That(clicks, Is.EqualTo(1));
                Assert.That(flow.PendingConfirmation, Is.EqualTo(ConfirmationIntent.Restart));
                yield break;
            }
            Assert.That(flow.PendingConfirmation, Is.EqualTo(ConfirmationIntent.Restart));
            var regularDisabled = button.spriteState.disabledSprite;
            Assert.That(surface.overrideSprite, Is.SameAs(regularDisabled));
            yield return ApplySafeArea(new Rect(88, 30, 904, 1860));
            foreach (var control in new[] { button, Read<Button>(hud, "gameplayMenuButton") })
            {
                Assert.That(control.spriteState.disabledSprite, Is.Not.SameAs(regularDisabled));
                Assert.That(control.image.overrideSprite, Is.SameAs(control.spriteState.disabledSprite));
            }
            Assert.That(flow.CancelConfirmation(), Is.True);
            yield return null;
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Playing));
            Assert.That(surface.overrideSprite, Is.Not.SameAs(button.spriteState.disabledSprite));
            Assert.That(clicks, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator TouchTargets_GameplayPaddingClearsEveryColliderAcrossSafeAreas()
        {
            var profiles = new[]
            {
                (new Rect(0, 0, 1080, 1200), HudTier.Compact, 16f),
                (new Rect(190, 0, 700, 1920), HudTier.Compact, 16f),
                (new Rect(268, 0, 544, 1920), HudTier.Compact, 16f),
                (new Rect(0, 0, 1080, 1920), HudTier.Regular, 4f),
                (new Rect(120, 70, 880, 1820), HudTier.Regular, 4f),
                (new Rect(60, 70, 940, 1850), HudTier.Regular, 4f),
                (new Rect(88, 30, 904, 1860), HudTier.Tall, 0f),
                (new Rect(60, 7, 940, 1910), HudTier.Tall, 0f),
                (new Rect(0, 0, 1080, 1200), HudTier.Compact, 16f)
            };
            var layout = hud.GetComponentInParent<SafeAreaLayout>();
            var menu = Read<Button>(hud, "gameplayMenuButton");
            var restart = Read<Button>(hud, "restartButton");
            foreach (var (area, tier, padding) in profiles)
            {
                yield return ApplySafeArea(area);
                AssertActiveStats(tier);
                var targets = CheckTouchPair(menu, restart, padding);
                var cells = boardView.GetComponentsInChildren<BoxCollider2D>().Where(c => c.enabled).ToArray();
                Assert.That(cells, Has.Length.EqualTo(64));
                float clearance = float.PositiveInfinity;
                foreach (var cell in cells)
                {
                    Bounds bounds = cell.bounds;
                    Vector2 min = inputCamera.WorldToScreenPoint(bounds.min);
                    Vector2 max = inputCamera.WorldToScreenPoint(bounds.max);
                    var cellRect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                    foreach (var target in targets)
                    {
                        Assert.That(target.Overlaps(cellRect), Is.False, $"{tier} {area}: {target} vs {cellRect}");
                        clearance = Mathf.Min(clearance, cellRect.yMin - target.yMax);
                    }
                }
                Assert.That(clearance, Is.GreaterThan(0f), $"{tier} {area}: vertical collider clearance");
                float scale = layout.GetComponentInParent<Canvas>().scaleFactor;
                Debug.Log(FormattableString.Invariant(
                    $"TouchTargets {tier} safe={area} scale={scale:F6} cellPx={BoardCellPixels():F4} settings={targets[0].ToString("F4")} restart={targets[1].ToString("F4")} clearancePx={clearance:F4}"));
                float cellSize = BoardCellPixels();
                Assert.That(flow.OpenSettings(), Is.True);
                yield return null;
                CheckSettingsPanel(fromGameplay: true);
                Assert.That(BoardCellPixels(), Is.EqualTo(cellSize).Within(.01f));
                Assert.That(flow.CloseSettings(), Is.True);
            }
            Assert.That(flow.ReturnToMenu(), Is.True);
            Assert.That(flow.Confirm(), Is.True);
            foreach (var (area, tier, padding) in profiles)
            {
                yield return ApplySafeArea(area);
                Assert.That(flow.OpenSettings(), Is.True);
                yield return null;
                CheckSettingsPanel(fromGameplay: false);
                Assert.That(flow.CloseSettings(), Is.True);
            }
        }

        private void CheckSettingsPanel(bool fromGameplay)
        {
            Canvas.ForceUpdateCanvases();
            var layout = hud.GetComponentInParent<SafeAreaLayout>();
            Rect safe = ScreenRect(layout.SafeAreaRoot);
            float scale = layout.GetComponentInParent<Canvas>().scaleFactor;
            var card = Read<LayoutElement>(SettingsPanel, "card").GetComponent<RectTransform>();
            Rect cardRect = ScreenRect(card);
            Assert.That(cardRect.center.x, Is.EqualTo(safe.center.x).Within(.02f));
            Assert.That(cardRect.center.y, Is.EqualTo(safe.center.y).Within(.02f));
            float cardWidth = Mathf.Min(640f, safe.width / scale - 48f);
            Assert.That(card.rect.width, Is.EqualTo(cardWidth).Within(.02f));
            // Step 18.6.4b: the Music row sits directly under Sound and adds 136 + 20 units to both cards.
            Assert.That(card.rect.height, Is.EqualTo(fromGameplay ? 752f : 596f).Within(.02f));
            Assert.That(safe.Contains(cardRect.min) && safe.Contains(cardRect.max), Is.True,
                $"The Settings card stays inside the safe area: {cardRect} in {safe}");
            var sound = Read<Button>(SettingsPanel, "soundButton");
            var music = Read<Button>(SettingsPanel, "musicButton");
            var leave = Read<Button>(SettingsPanel, "mainMenuButton");
            var close = Read<Button>(SettingsPanel, "closeButton");
            Assert.That(music.transform.GetSiblingIndex(), Is.EqualTo(sound.transform.GetSiblingIndex() + 1));
            Assert.That(leave.gameObject.activeInHierarchy, Is.EqualTo(fromGameplay));
            CheckTouchPair(sound, music, 4);
            if (fromGameplay)
            {
                CheckTouchPair(music, leave, 4);
                CheckTouchPair(leave, close, 4);
            }
            else CheckTouchPair(music, close, 4);
            var buttons = fromGameplay ? new[] { sound, music, leave, close } : new[] { sound, music, close };
            foreach (var button in buttons)
            {
                var hit = EffectiveTouchRect(button.image);
                Assert.That(hit.width / scale, Is.EqualTo(Mathf.Min(480f, cardWidth - 64f)).Within(.02f));
                Assert.That(cardRect.Contains(hit.min) && cardRect.Contains(hit.max), Is.True);
                var control = (RectTransform)button.transform;
                var text = button.GetComponentInChildren<TMPro.TMP_Text>();
                text.ForceMeshUpdate();
                Assert.That(text.textInfo.lineCount, Is.EqualTo(1));
                Assert.That(text.isTextOverflowing, Is.False);
                var glyphs = DrawnGlyphs(text, control);
                Assert.That(control.rect.Contains(glyphs.min) && control.rect.Contains(glyphs.max), Is.True, text.text);
            }
            Debug.Log(FormattableString.Invariant(
                $"SettingsGeometry gameplay={fromGameplay} safe={safe.ToString("F2")} card={card.rect.size.ToString("F2")} cardPx={cardRect.ToString("F2")} hit={(EffectiveTouchRect(sound.image).size / scale).ToString("F2")} musicHit={(EffectiveTouchRect(music.image).size / scale).ToString("F2")}"));
        }

        [UnityTest]
        public IEnumerator TouchTargets_GameplayStripsClickOnReleaseWithoutTouchingTheBoard()
        {
            var selected = new GridPosition(0, 0);
            Vector2 tile = inputCamera.WorldToScreenPoint(boardView.GetTileView(selected).transform.position);
            QueuePress(60, tile); yield return null; yield return null;
            QueueRelease(60, tile); yield return null; yield return null;
            Assert.That(controller.SelectedPosition, Is.EqualTo(selected));
            var menu = Read<Button>(hud, "gameplayMenuButton");
            var restart = Read<Button>(hud, "restartButton");
            int id = 61;
            foreach (var area in new[] { new Rect(0, 0, 1080, 1200), new Rect(120, 70, 880, 1820) })
            {
                yield return ApplySafeArea(area);
                foreach (var (button, intent) in new[] { (menu, ConfirmationIntent.Leave), (restart, ConfirmationIntent.Restart) })
                {
                    foreach (var (upper, cancel) in new[] { (false, true), (false, false), (true, false) })
                    {
                        yield return TouchStrip(button, id++, upper, cancel);
                        Assert.That(controller.SelectedPosition, Is.EqualTo(selected));
                        if (cancel)
                        {
                            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Playing));
                            continue;
                        }
                        if (intent == ConfirmationIntent.Leave)
                        {
                            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Settings));
                            Assert.That(controller.enabled, Is.False);
                            yield return TapSettingsButton(id++, Read<Button>(SettingsPanel, "mainMenuButton"));
                        }
                        Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Confirmation));
                        Assert.That(flow.PendingConfirmation, Is.EqualTo(intent));
                        Assert.That(controller.enabled, Is.False);
                        Assert.That(flow.CancelConfirmation(), Is.True);
                        yield return null;
                        Assert.That(controller.SelectedPosition, Is.EqualTo(selected));
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator TouchTargets_MainMenuStripsSupportPlayContinuePlayAgainAndPrivacy()
        {
            var menu = Read<MainMenuView>(flow, "mainMenu");
            var play = Read<Button>(menu, "playButton");
            var privacy = Read<Button>(menu, "privacyButton");
            yield return ApplySafeArea(new Rect(120, 70, 700, 1820));
            Assert.That(flow.ReturnToMenu(), Is.True);
            Assert.That(flow.Confirm(), Is.True);
            int id = 70;
            foreach (string caption in new[] { "Play", "Continue", "Play Again" })
            {
                yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.That(flow.MainMenuActionLabel, Is.EqualTo(caption));
                Assert.That(controller.enabled, Is.False);
                CheckTouchPair(play, privacy, 4f);
                int before = openedUrls.Count;
                yield return TouchStrip(privacy, id++, upper: false, cancel: true);
                Assert.That(openedUrls.Count, Is.EqualTo(before));
                yield return TouchStrip(privacy, id++, upper: true);
                Assert.That(openedUrls.Skip(before), Is.EqualTo(new[] { GameFlowController.PrivacyPolicyUrl }));
                Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.MainMenu));
                var progress = bootstrap.LevelProgress;
                int expectedLevel = caption == "Continue" ? flow.Progression : 0;
                yield return TouchStrip(play, id++, upper: false, changesSession: true);
                AssertFreshLevel(progress);
                Assert.That(flow.CurrentLevelIndex, Is.EqualTo(expectedLevel));
                if (caption == "Play Again") break;
                yield return ReachOutcome(caption == "Play" ? "Won" : "AllLevelsComplete");
                Assert.That(flow.ReturnToMenu(), Is.True);
            }
        }

        [UnityTest]
        public IEnumerator TouchTargets_ConfirmationStripsRespectTheDimmerAndBothIntents()
        {
            yield return ApplySafeArea(new Rect(40, 30, 1000, 1860));
            var prompt = Read<ConfirmationView>(flow, "confirmation");
            var cancel = Read<Button>(prompt, "cancelButton");
            var confirm = Read<Button>(prompt, "confirmButton");
            var selected = new GridPosition(0, 0);
            Vector2 tile = inputCamera.WorldToScreenPoint(boardView.GetTileView(selected).transform.position);
            QueuePress(80, tile); yield return null; yield return null;
            QueueRelease(80, tile); yield return null; yield return null;
            Assert.That(controller.SelectedPosition, Is.EqualTo(selected));
            int id = 81;
            foreach (var intent in new[] { ConfirmationIntent.Restart, ConfirmationIntent.Leave })
            {
                bool restart = intent == ConfirmationIntent.Restart;
                Assert.That(restart ? flow.Restart() : flow.ReturnToMenu(), Is.True);
                yield return null;
                CheckTouchPair(cancel, confirm, 16f);
                yield return TapBlockedGameplayStrip(id++);
                yield return TouchStrip(confirm, id++, upper: true, cancel: true);
                Assert.That(flow.PendingConfirmation, Is.EqualTo(intent));
                yield return TouchStrip(cancel, id++, upper: false);
                Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Playing));
                Assert.That(controller.SelectedPosition, Is.EqualTo(restart ? selected : (GridPosition?)null));
                Assert.That(restart ? flow.Restart() : flow.ReturnToMenu(), Is.True);
                yield return null;
                var before = bootstrap.LevelProgress;
                yield return TouchStrip(confirm, id++, upper: false, changesSession: restart);
                if (restart) AssertFreshLevel(before);
                else Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.MainMenu));
            }
        }

        [UnityTest]
        public IEnumerator TouchTargets_OutcomeStripsRespectTerminalInputGating()
        {
            var action = Read<Button>(hud, "playAgainButton");
            var menu = Read<Button>(hud, "outcomeMenuButton");
            int id = 94;
            foreach (string outcome in new[] { "Lost", "Won", "AllLevelsComplete" })
            {
                yield return ReachOutcome(outcome);
                yield return null;
                CheckTouchPair(action, menu, 16f);
                yield return TapBlockedGameplayStrip(id++);
                yield return TouchStrip(action, id++, upper: true, cancel: true);
                Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Outcome));
                var before = bootstrap.LevelProgress;
                int expected = outcome == "Lost" ? flow.CurrentLevelIndex : outcome == "Won" ? flow.CurrentLevelIndex + 1 : 0;
                yield return TouchStrip(action, id++, upper: false, changesSession: true);
                AssertFreshLevel(before);
                Assert.That(flow.CurrentLevelIndex, Is.EqualTo(expected));
            }
            yield return ReachOutcome("Won");
            yield return null;
            yield return TouchStrip(menu, id, upper: true);
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.MainMenu));
            Assert.That(menu.gameObject.activeInHierarchy, Is.False);
        }

        private Rect[] CheckTouchPair(Button first, Button second, float pad)
        {
            var layout = hud.GetComponentInParent<SafeAreaLayout>();
            var safe = ScreenRect(layout.SafeAreaRoot);
            float scale = layout.GetComponentInParent<Canvas>().scaleFactor;
            var pair = new[] { first, second };
            var targets = new Rect[2];
            for (int i = 0; i < pair.Length; i++)
            {
                var image = pair[i].image;
                var visible = ScreenRect(image.rectTransform);
                var target = EffectiveTouchRect(image);
                targets[i] = target;
                Assert.That(image.raycastPadding, Is.EqualTo(new Vector4(0, -pad, 0, -pad)));
                Assert.That(target.width, Is.EqualTo(visible.width).Within(.02f));
                Assert.That(target.height / scale, Is.EqualTo(144f).Within(.02f));
                Assert.That(safe.xMin <= target.xMin && safe.xMax >= target.xMax
                    && safe.yMin <= target.yMin && safe.yMax >= target.yMax, Is.True, $"SafeArea: {image.name}");
                var edges = new[] { new Vector2(target.center.x, target.yMin), new Vector2(target.center.x, target.yMax),
                    new Vector2(target.xMin, target.center.y), new Vector2(target.xMax, target.center.y) };
                var inward = new[] { Vector2.up, Vector2.down, Vector2.right, Vector2.left };
                for (int edge = 0; edge < edges.Length; edge++)
                {
                    var hits = HitsAt(edges[edge] + inward[edge]);
                    Assert.That(hits.FirstOrDefault().gameObject, Is.SameAs(image.gameObject), $"Inner edge {edge} of {image.name}");
                    Assert.That(hits.Any(hit => hit.gameObject == pair[1 - i].image.gameObject), Is.False);
                    Assert.That(HitsAt(edges[edge] - inward[edge]).Any(hit => hit.gameObject == image.gameObject),
                        Is.False, $"Outer edge {edge} of {image.name}");
                }
                if (pad > 0)
                    foreach (bool upper in new[] { false, true })
                        Assert.That(HitsAt(StripPoint(image, upper)).FirstOrDefault().gameObject, Is.SameAs(image.gameObject));
            }
            Assert.That(targets[0].Overlaps(targets[1]), Is.False);
            Vector2 gap = (targets[0].center + targets[1].center) * .5f;
            Assert.That(HitsAt(gap).Any(hit => pair.Any(b => hit.gameObject == b.image.gameObject)), Is.False);
            return targets;
        }

        private static Rect EffectiveTouchRect(Image image)
        {
            var rt = image.rectTransform;
            Rect rect = rt.rect;
            Vector4 pad = image.raycastPadding;
            Vector2 min = RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(
                new Vector3(rect.xMin + pad.x, rect.yMin + pad.y)));
            Vector2 max = RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(
                new Vector3(rect.xMax - pad.z, rect.yMax - pad.w)));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static List<RaycastResult> HitsAt(Vector2 point)
        {
            var system = EventSystem.current;
            var hits = new List<RaycastResult>();
            system.RaycastAll(new PointerEventData(system) { position = point }, hits);
            return hits;
        }

        private static Vector2 StripPoint(Image image, bool upper)
        {
            Rect visible = ScreenRect(image.rectTransform);
            Rect target = EffectiveTouchRect(image);
            float y = upper ? (visible.yMax + target.yMax) * .5f : (visible.yMin + target.yMin) * .5f;
            var point = new Vector2(visible.center.x, y);
            Assert.That(visible.Contains(point), Is.False, "Queued touch must start outside the visible Image.");
            Assert.That(target.Contains(point), Is.True);
            return point;
        }

        private IEnumerator TouchStrip(Button button, int id, bool upper, bool cancel = false, bool changesSession = false)
        {
            var image = button.image;
            Vector2 point = StripPoint(image, upper);
            Assert.That(HitsAt(point).FirstOrDefault().gameObject, Is.SameAs(image.gameObject));
            var progress = bootstrap.LevelProgress;
            var levelFacts = (progress.MovesRemaining, progress.GoalProgress, progress.Score, progress.Status);
            var selection = controller.SelectedPosition;
            var mode = flow.Mode;
            int unlocked = flow.Progression;
            int? saved = PlayerPrefs.HasKey(progressKey) ? PlayerPrefs.GetInt(progressKey) : (int?)null;
            var board = SnapshotBoard();
            int clicks = 0;
            UnityEngine.Events.UnityAction countClick = () => clicks++;
            button.onClick.AddListener(countClick);
            try
            {
                QueuePress(id, point); yield return null; yield return null;
                Assert.That(image.overrideSprite, Is.SameAs(button.spriteState.pressedSprite));
                Assert.That(clicks, Is.Zero);
                Assert.That(flow.Mode, Is.EqualTo(mode));
                Assert.That(bootstrap.LevelProgress, Is.SameAs(progress));
                Assert.That(controller.SelectedPosition, Is.EqualTo(selection));
                Assert.That((progress.MovesRemaining, progress.GoalProgress, progress.Score, progress.Status), Is.EqualTo(levelFacts));
                if (cancel)
                {
                    Rect hit = EffectiveTouchRect(image);
                    point.y = upper ? hit.yMax + 2 : hit.yMin - 2;
                    Assert.That(HitsAt(point).Any(entry => entry.gameObject == image.gameObject), Is.False);
                    input.MoveTouch(id, point, queueEventOnly: true, screen: touchscreen);
                    yield return null; yield return null;
                }
                QueueRelease(id, point); yield return null; yield return null;
                Assert.That(clicks, Is.EqualTo(cancel ? 0 : 1));
                Assert.That(controller.IsInputLocked || bootstrap.IsBusy, Is.False, "A UI touch must not start a board swap.");
                Assert.That(flow.Progression, Is.EqualTo(unlocked));
                Assert.That(PlayerPrefs.HasKey(progressKey) ? PlayerPrefs.GetInt(progressKey) : (int?)null, Is.EqualTo(saved));
                Assert.That((progress.MovesRemaining, progress.GoalProgress, progress.Score, progress.Status), Is.EqualTo(levelFacts));
                if (cancel) Assert.That(flow.Mode, Is.EqualTo(mode));
                if (!changesSession)
                {
                    Assert.That(bootstrap.LevelProgress, Is.SameAs(progress));
                    Assert.That(controller.SelectedPosition, Is.EqualTo(selection));
                    Assert.That(SnapshotBoard(), Is.EqualTo(board));
                }
            }
            finally { button.onClick.RemoveListener(countClick); }
        }

        private (GridPosition position, TileType type, Vector3 center)[] SnapshotBoard() =>
            boardView.GetComponentsInChildren<TileView>().Select(view => (view.Position, view.Type, view.transform.position)).ToArray();

        private IEnumerator TapBlockedGameplayStrip(int id)
        {
            var restart = Read<Button>(hud, "restartButton");
            Vector2 point = StripPoint(restart.image, true);
            var dimmer = HitsAt(point).FirstOrDefault().gameObject;
            Assert.That(dimmer, Is.Not.Null);
            Assert.That(dimmer.name, Is.EqualTo(flow.Mode == GameFlowMode.Confirmation ? "ConfirmationDimmer" : "OutcomeDimmer"));
            Assert.That(restart.interactable || controller.enabled, Is.False);
            var mode = flow.Mode;
            var session = bootstrap.LevelProgress;
            var selection = controller.SelectedPosition;
            var board = SnapshotBoard();
            QueuePress(id, point); yield return null; yield return null;
            QueueRelease(id, point); yield return null; yield return null;
            Assert.That(flow.Mode, Is.EqualTo(mode));
            Assert.That(bootstrap.LevelProgress, Is.SameAs(session));
            Assert.That(controller.SelectedPosition, Is.EqualTo(selection));
            Assert.That(SnapshotBoard(), Is.EqualTo(board));
        }

        private void QueuePress(int id, Vector2 position)
        {
            // Let the next real player-loop update process both the controller and InputSystemUIInputModule.
            input.BeginTouch(id, position, queueEventOnly: true, screen: touchscreen);
        }

        private void QueueRelease(int id, Vector2 position)
        {
            input.EndTouch(id, position, queueEventOnly: true, screen: touchscreen);
        }

        private void ReportMove(ResolutionResult result)
        {
            typeof(BoardBootstrap).GetMethod("HandleValidMoveResolved", Fields)
                .Invoke(bootstrap, new object[] { result });
        }

        [UnityTest]
        public IEnumerator Scene_StatsViewIsTheCompactPrefabAndShowsTheSessionValues()
        {
            yield return ApplySafeArea(new Rect(0, 0, 1080, 1440));
            var stats = Read<HudStatsView>(hud, "stats");
            Transform topBar = hud.GetComponentInParent<SafeAreaLayout>().TopBar;
            Transform compact = topBar.Find("CompactHud");
            Assert.That(compact.gameObject.activeSelf, Is.True);
            Assert.That(stats.transform, Is.SameAs(compact));
            var moves = Read<TMPro.TMP_Text>(stats, "movesText");
            var score = Read<TMPro.TMP_Text>(stats, "scoreText");
            var goal = Read<TMPro.TMP_Text>(stats, "goalCountText");
            var total = Read<TMPro.TMP_Text>(stats, "goalTotalText");
            var icon = Read<Image>(stats, "goalIcon");
            Assert.That(moves.transform, Is.SameAs(compact.Find("Content/Moves/Value")));
            Assert.That(score.transform, Is.SameAs(compact.Find("Content/Score/Value")));
            Assert.That(goal.transform, Is.SameAs(compact.Find("Content/Goal/Data/Values/Count")));
            Assert.That(icon.transform, Is.SameAs(compact.Find("Content/Goal/Halo/Icon")));

            LevelProgress progress = bootstrap.LevelProgress;
            Assert.That(moves.text, Is.EqualTo(progress.MovesRemaining.ToString()));
            Assert.That(score.text, Is.EqualTo(progress.Score.ToString()));
            Assert.That(goal.text, Is.EqualTo(HudFormat.Count(progress.GoalProgress)));
            Assert.That(total.text, Is.EqualTo(HudFormat.OutOf(progress.GoalTarget)));
            var catalog = Read<LevelCatalog>(flow, "catalog");
            Assert.That(Read<TMPro.TMP_Text>(stats, "levelNumberText").text,
                Is.EqualTo(HudFormat.Count(flow.CurrentLevelIndex + 1)));
            Assert.That(Read<TMPro.TMP_Text>(stats, "levelTotalText").text,
                Is.EqualTo(HudFormat.OutOf(catalog.Count)));
            Assert.That(icon.sprite, Is.SameAs(Read<Sprite>(hud, progress.GoalTileType.ToString().ToLowerInvariant() + "GoalSprite")));
            yield break;
        }

        // Phase 18.6.2: the production board shows special-effect visuals from the generated assets.
        [Test]
        public void Scene_BoardShowsSpecialEffectVisuals_FromTheGeneratedAssets()
        {
            var visuals = boardView.GetComponent<SpecialEffectVisuals>();
            Assert.That(visuals, Is.Not.Null);
            Assert.That(Read<SpecialEffectVisuals>(boardView, "effectVisuals"), Is.SameAs(visuals));
            Assert.DoesNotThrow(visuals.ValidateConfiguration);
            Assert.That(Read<Material>(visuals, "spriteMaterial").shader.name,
                Is.EqualTo("Universal Render Pipeline/2D/Sprite-Unlit-Default"), "Effects are not dimmed by 2D lights.");
#if UNITY_EDITOR
            foreach (var field in new[] { "glowSprite", "ringSprite", "streakSprite" })
            {
                Assert.That(UnityEditor.AssetDatabase.GetAssetPath(Read<Sprite>(visuals, field)),
                    Does.StartWith("Assets/Art/Vfx/Vfx"), field);
            }

            Assert.That(UnityEditor.AssetDatabase.GetAssetPath(Read<Material>(visuals, "particleMaterial")),
                Is.EqualTo("Assets/Art/Vfx/VfxParticle.mat"));
            Assert.That(UnityEditor.AssetDatabase.GetAssetPath(Read<Material>(visuals, "lineMaterial")),
                Is.EqualTo("Assets/Art/Vfx/VfxLine.mat"));
#endif
        }

        [Test]
        public void Scene_HudHiddenAtLoad_ShowsTheSelectedTierAtPlay()
        {
            var layout = hud.GetComponentInParent<SafeAreaLayout>();
            float scale = layout.GetComponentInParent<Canvas>().scaleFactor;
            HudTier tier = HudTierLayout.Select(Screen.safeArea.size / scale, layout.SideMargin);
            bool regular = tier == HudTier.Regular;
            float height = HudTierLayout.Metrics(tier).HudHeight;
            Assert.That(sceneLoadedHudAlpha, Is.Zero, "The HUD should start hidden in Menu.");
            Assert.That(firstMenuHud, Is.EqualTo((regular, tier == HudTier.Compact, tier == HudTier.Tall, height, 0f)),
                "The normal Menu layout pass should select the HUD tier while it remains hidden.");
            Assert.That(firstGameplayHud, Is.EqualTo((regular, tier == HudTier.Compact, tier == HudTier.Tall, height, 1f)),
                "The first visible gameplay HUD should match the selected tier.");
        }

        [UnityTest]
        public IEnumerator Scene_RealGoalMove_UpdatesAllHudViewsAcrossTierSwitches([Values(false, true)] bool startCompact)
        {
            var firstTier = startCompact ? HudTier.Compact : HudTier.Regular;
            var secondTier = startCompact ? HudTier.Regular : HudTier.Compact;
            var firstArea = new Rect(0, 0, 1080, startCompact ? 1440 : 1920);
            var secondArea = new Rect(0, 0, 1080, startCompact ? 1920 : 1440);
            yield return ApplySafeArea(firstArea);
            var regular = Read<HudStatsView>(hud, "regularStats");
            AssertActiveStats(firstTier);
            var progress = bootstrap.LevelProgress;
            AssertAllStatsMatchSession();
            float cellSize = BoardCellPixels();
            yield return MakeGoalProducingTouchMove();
            AssertAllStatsMatchSession();
            yield return ApplySafeArea(secondArea);
            AssertActiveStats(secondTier);
            Assert.That(bootstrap.LevelProgress, Is.SameAs(progress));
            AssertAllStatsMatchSession();
            if (secondTier == HudTier.Regular)
                AssertRegularReadoutAlignment(regular);
            AssertCameraFitAndPicking();

            yield return ApplySafeArea(firstArea);
            AssertActiveStats(firstTier);
            Assert.That(bootstrap.LevelProgress, Is.SameAs(progress));
            AssertAllStatsMatchSession();
            if (firstTier == HudTier.Regular)
                AssertRegularReadoutAlignment(regular);
            Assert.That(BoardCellPixels(), Is.EqualTo(cellSize).Within(.01f));
            AssertCameraFitAndPicking();
        }

        [UnityTest]
        public IEnumerator Scene_BoardAndAllGoalIconsShareSpritesAcrossTiers()
        {
            var session = bootstrap.LevelProgress;
            int progression = flow.Progression;
            var views = new[]
            {
                Read<HudStatsView>(hud, "stats"),
                Read<HudStatsView>(hud, "regularStats"),
                Read<HudStatsView>(hud, "tallStats")
            };
            // Exercise every identity independently of which colors the opening board happens to contain.
            var tile = boardView.GetTileView(new GridPosition(0, 0));
            TileType original = tile.Type;
            var renderer = tile.GetComponent<SpriteRenderer>();
            var layouts = new[]
            {
                (HudTier.Compact, new Rect(268, 0, 544, 1920)),
                (HudTier.Tall, new Rect(88, 30, 904, 1860)),
                (HudTier.Regular, new Rect(0, 0, 1080, 1920))
            };
            foreach (var type in new[]
            {
                TileType.Red, TileType.Green, TileType.Blue, TileType.Yellow, TileType.Purple, TileType.Orange
            })
            {
                tile.SetTileType(type);
                hud.Show(new LevelProgress(20, type, 25, 100));
                Assert.That(renderer.sprite, Is.Not.Null);
                foreach (var (tier, area) in layouts)
                {
                    yield return ApplySafeArea(area);
                    AssertActiveStats(tier);
                    foreach (var view in views)
                        Assert.That(Read<Image>(view, "goalIcon").sprite, Is.SameAs(renderer.sprite),
                            $"{tier} / {type} / {view.name}");
                }
            }

            tile.SetTileType(original);
            hud.Show(session);
            Assert.That(bootstrap.LevelProgress, Is.SameAs(session));
            Assert.That(flow.Progression, Is.EqualTo(progression));
            AssertAllStatsMatchSession();
        }

        [UnityTest]
        public IEnumerator Scene_RealGoalMove_KeepsAllViewsAndCellSizeAcrossThreeTiers()
        {
            var tallArea = new Rect(88, 30, 904, 1860);
            Assert.That(flow.ReturnToMenu(), Is.True);
            Assert.That(flow.Confirm(), Is.True);
            yield return ApplySafeArea(tallArea);
            AssertActiveStats(HudTier.Tall);
            Assert.That(hud.GetComponent<CanvasGroup>().alpha, Is.Zero);
            Assert.That(flow.Play(), Is.True);
            AssertActiveStats(HudTier.Tall);
            Assert.That(hud.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1));
            yield return null;
            AssertAllStatsMatchSession();
            float cellSize = BoardCellPixels();
            float scale = hud.GetComponentInParent<Canvas>().scaleFactor;
            Assert.That(cellSize / scale, Is.EqualTo(808f / BoardCameraFraming.BoardEnvelopeSize).Within(.01f));
            var session = bootstrap.LevelProgress;
            int progression = flow.Progression;
            yield return MakeGoalProducingTouchMove();
            AssertAllStatsMatchSession();
            AssertTierGeometry(HudTier.Tall);
            AssertCameraFitAndPicking();
            AssertPickingAtCentreAndOuterEdges();

            foreach (var (tier, area) in new[]
            {
                (HudTier.Regular, new Rect(88, 160, 904, 1600)),
                (HudTier.Compact, new Rect(88, 210, 904, 1500)),
                (HudTier.Tall, tallArea),
            })
            {
                yield return ApplySafeArea(area);
                AssertActiveStats(tier);
                Assert.That(bootstrap.LevelProgress, Is.SameAs(session));
                Assert.That(flow.Progression, Is.EqualTo(progression));
                AssertAllStatsMatchSession();
                Assert.That(BoardCellPixels(), Is.EqualTo(cellSize).Within(.01f));
                AssertTierGeometry(tier);
                AssertCameraFitAndPicking();
                AssertPickingAtCentreAndOuterEdges();
                if (tier == HudTier.Regular)
                    AssertRegularReadoutAlignment(Read<HudStatsView>(hud, "regularStats"));
                if (tier == HudTier.Tall)
                    AssertTallReadoutAlignment();
            }
        }

        // The first adjacent swap on the current board that matches the goal colour; first == second when there is none.
        private (GridPosition first, GridPosition second) FindGoalMove()
        {
            var progress = bootstrap.LevelProgress;
            var board = Read<Board>(bootstrap, "board");
            var scratch = new Board(board.Width, board.Height);
            return (from y in Enumerable.Range(0, board.Height)
                    from x in Enumerable.Range(0, board.Width)
                    let first = new GridPosition(x, y)
                    from second in new[] { new GridPosition(x + 1, y), new GridPosition(x, y + 1) }
                    where board.IsInBounds(second)
                    select (first, second)).FirstOrDefault(pair =>
            {
                scratch.CopyTilesFrom(board);
                scratch.TrySwapAdjacent(pair.first, pair.second);
                return MatchFinder.FindMatches(scratch).Any(cell => scratch.GetTile(cell) == progress.GoalTileType);
            });
        }

        private IEnumerator MakeGoalProducingTouchMove(Action whileBusy = null)
        {
            var progress = bootstrap.LevelProgress;
            var goalMove = FindGoalMove();
            Assert.That(goalMove.first, Is.Not.EqualTo(goalMove.second), "The starting board must offer a goal match.");

            int movesBefore = progress.MovesRemaining;
            int scoreBefore = progress.Score;
            int goalBefore = progress.GoalProgress;
            Assert.That(goalBefore, Is.Zero);
            Vector2 firstPoint = inputCamera.WorldToScreenPoint(boardView.GetTileView(goalMove.first).transform.position);
            Vector2 secondPoint = inputCamera.WorldToScreenPoint(boardView.GetTileView(goalMove.second).transform.position);
            QueuePress(1, firstPoint);
            yield return null;
            QueueRelease(1, firstPoint);
            yield return null;
            Assert.That(controller.SelectedPosition, Is.EqualTo(goalMove.first));
            QueuePress(2, secondPoint);
            yield return null;
            QueueRelease(2, secondPoint);
            yield return null;
            Assert.That(bootstrap.IsBusy, Is.True, "The touch must enter normal move resolution.");
            whileBusy?.Invoke();

            float deadline = Time.realtimeSinceStartup + 10f;
            while (bootstrap.IsBusy)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The real move did not settle.");
                yield return null;
            }

            Assert.That(bootstrap.LevelProgress, Is.SameAs(progress));
            Assert.That(progress.MovesRemaining, Is.EqualTo(movesBefore - 1));
            Assert.That(progress.Score, Is.GreaterThan(scoreBefore));
            Assert.That(progress.GoalProgress, Is.GreaterThan(goalBefore));
        }

        private float BoardCellPixels() =>
            inputCamera.WorldToScreenPoint(Vector3.right).x - inputCamera.WorldToScreenPoint(Vector3.zero).x;

        private void AssertTierGeometry(HudTier tier)
        {
            var geometry = HudTierLayout.Metrics(tier);
            var layout = hud.GetComponentInParent<SafeAreaLayout>();
            Assert.That(layout.TopBar.rect.height, Is.EqualTo(geometry.HudHeight));
            Assert.That(layout.BottomControls.rect.size,
                Is.EqualTo(new Vector2(geometry.ControlsWidth, geometry.ButtonHeight)));
            Assert.That(layout.BottomControls.anchoredPosition.y, Is.EqualTo(geometry.BottomOffset));
        }

        private void AssertPickingAtCentreAndOuterEdges()
        {
            foreach (var (cell, direction) in new[]
            {
                (new GridPosition(3, 3), Vector2.zero),
                (new GridPosition(0, 0), -Vector2.one),
                (new GridPosition(7, 7), Vector2.one),
            })
            {
                var collider = boardView.GetTileView(cell).GetComponent<Collider2D>();
                Vector2 edge = (Vector2)collider.bounds.center + Vector2.Scale(collider.bounds.extents, direction) * .8f;
                Vector2 screen = inputCamera.WorldToScreenPoint(edge);
                Assert.That(Physics2D.GetRayIntersection(inputCamera.ScreenPointToRay(screen)).collider, Is.SameAs(collider));
            }
        }

        [UnityTest]
        public IEnumerator TierSwitch_WhileConfirmationOrOutcomeIsVisible_KeepsFlowAndHitTargets()
        {
            Assert.That(flow.Restart(), Is.True);
            yield return ApplySafeArea(new Rect(0, 0, 1080, 1440));
            var confirmation = Read<ConfirmationView>(flow, "confirmation");
            var confirm = Read<Button>(confirmation, "confirmButton");
            AssertFirstRaycastHits(confirm);
            yield return ApplySafeArea(new Rect(88, 30, 904, 1860));
            AssertActiveStats(HudTier.Tall);
            AssertFirstRaycastHits(confirm);
            Assert.That(flow.Confirm(), Is.True);
            ReportMove(new ResolutionResult(Enumerable.Repeat(bootstrap.LevelProgress.GoalTileType, bootstrap.LevelProgress.GoalTarget)));
            yield return CompleteCelebration();
            yield return ApplySafeArea(new Rect(0, 0, 1080, 1920));
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Outcome));
            var outcome = Read<Button>(hud, "playAgainButton");
            AssertFirstRaycastHits(outcome);
            yield return ApplySafeArea(new Rect(88, 30, 904, 1860));
            AssertActiveStats(HudTier.Tall);
            AssertFirstRaycastHits(outcome);
            Assert.That(flow.Progression, Is.EqualTo(1));
            Assert.That(flow.Next(), Is.True);
            Assert.That(flow.CurrentLevelIndex, Is.EqualTo(1));
            AssertAllStatsMatchSession();
            Assert.That(flow.ReturnToMenu(), Is.True);
            Assert.That(flow.Confirm(), Is.True);
            yield return null;
            Assert.That(hud.GetComponent<CanvasGroup>().alpha, Is.Zero);
            Assert.That(Read<GameObject>(hud, "outcomeDimmer").activeSelf, Is.False);
        }

        private static void AssertFirstRaycastHits(Button button)
        {
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            var eventSystem = UnityEngine.EventSystems.EventSystem.current;
            var pointer = new UnityEngine.EventSystems.PointerEventData(eventSystem)
                { position = ScreenRect((RectTransform)button.transform).center };
            eventSystem.RaycastAll(pointer, hits);
            Assert.That(hits, Is.Not.Empty, button.name);
            Assert.That(hits[0].gameObject.transform.IsChildOf(button.transform), Is.True, button.name);
        }

        private void AssertStatsMatchSession(HudStatsView stats)
        {
            LevelProgress progress = bootstrap.LevelProgress;
            var fill = Read<Image>(stats, "goalFill");
            Assert.That(Read<TMPro.TMP_Text>(stats, "movesText").text, Is.EqualTo(HudFormat.Count(progress.MovesRemaining)));
            Assert.That(Read<TMPro.TMP_Text>(stats, "scoreText").text, Is.EqualTo(HudFormat.Count(progress.Score)));
            Assert.That(Read<TMPro.TMP_Text>(stats, "goalCountText").text, Is.EqualTo(HudFormat.Count(progress.GoalProgress)));
            Assert.That(Read<TMPro.TMP_Text>(stats, "goalTotalText").text, Is.EqualTo(HudFormat.OutOf(progress.GoalTarget)));
            Assert.That(fill.enabled, Is.EqualTo(progress.GoalProgress > 0));
            Assert.That(fill.rectTransform.anchorMax.x, Is.EqualTo((float)progress.GoalProgress / progress.GoalTarget).Within(.0001f));
            Assert.That(Read<TMPro.TMP_Text>(stats, "levelNumberText").text, Is.EqualTo(HudFormat.Count(flow.CurrentLevelIndex + 1)));
            Assert.That(Read<TMPro.TMP_Text>(stats, "levelTotalText").text, Is.EqualTo(HudFormat.OutOf(Read<LevelCatalog>(flow, "catalog").Count)));
            Assert.That(Read<Image>(stats, "goalIcon").sprite,
                Is.SameAs(Read<Sprite>(hud, progress.GoalTileType.ToString().ToLowerInvariant() + "GoalSprite")));
            var color = Read<TMPro.TMP_Text>(stats, "goalColorText");
            if (color != null)
            {
                Assert.That(color.text, Is.EqualTo(HudFormat.CollectGoalLabel(progress.GoalTileType)));
                Assert.That(Read<TMPro.TMP_Text>(stats, "goalRemainingText").text,
                    Is.EqualTo(HudFormat.GoalRemaining(progress.GoalProgress, progress.GoalTarget)));
            }
        }

        private void AssertAllStatsMatchSession()
        {
            AssertStatsMatchSession(Read<HudStatsView>(hud, "stats"));
            AssertStatsMatchSession(Read<HudStatsView>(hud, "regularStats"));
            AssertStatsMatchSession(Read<HudStatsView>(hud, "tallStats"));
        }

        private void AssertActiveStats(HudTier tier)
        {
            var layout = hud.GetComponentInParent<SafeAreaLayout>();
            Assert.That(Read<HudStatsView>(hud, "stats").transform, Is.SameAs(Read<RectTransform>(layout, "compactRoot")));
            Assert.That(Read<HudStatsView>(hud, "regularStats").transform, Is.SameAs(Read<RectTransform>(layout, "regularRoot")));
            Assert.That(Read<HudStatsView>(hud, "tallStats").transform, Is.SameAs(Read<RectTransform>(layout, "tallRoot")));
            Assert.That(Read<HudStatsView>(hud, "stats").gameObject.activeSelf, Is.EqualTo(tier == HudTier.Compact));
            Assert.That(Read<HudStatsView>(hud, "regularStats").gameObject.activeSelf, Is.EqualTo(tier == HudTier.Regular));
            Assert.That(Read<HudStatsView>(hud, "tallStats").gameObject.activeSelf, Is.EqualTo(tier == HudTier.Tall));
        }

        private void AssertTallReadoutAlignment()
        {
            var stats = Read<HudStatsView>(hud, "tallStats");
            float scale = stats.GetComponentInParent<Canvas>().scaleFactor;
            var level = Read<TMPro.TMP_Text>(stats, "levelNumberText").rectTransform;
            var readout = (RectTransform)level.parent;
            var row = (RectTransform)readout.parent;
            var count = Read<TMPro.TMP_Text>(stats, "goalCountText").rectTransform;
            var total = Read<TMPro.TMP_Text>(stats, "goalTotalText").rectTransform;
            var collect = Read<TMPro.TMP_Text>(stats, "goalColorText").rectTransform;
            Assert.That(ScreenRect(readout).center.x, Is.EqualTo(ScreenRect(row).center.x).Within(.01f));
            Assert.That((ScreenRect(total).xMin - ScreenRect(count).xMax) / scale, Is.EqualTo(16f).Within(.01f));
            Assert.That(ScreenRect(count).xMin, Is.EqualTo(ScreenRect(collect).xMin).Within(.01f));
        }

        private static (bool regular, bool compact, bool tall, float height, float alpha) CheckpointHud(LevelHudView view)
        {
            var topBar = view.GetComponentInParent<SafeAreaLayout>().TopBar;
            return (Read<HudStatsView>(view, "regularStats").gameObject.activeSelf,
                Read<HudStatsView>(view, "stats").gameObject.activeSelf,
                Read<HudStatsView>(view, "tallStats").gameObject.activeSelf, topBar.rect.height,
                view.GetComponent<CanvasGroup>().alpha);
        }

        private static void AssertRegularReadoutAlignment(HudStatsView stats)
        {
            // ApplySafeArea has yielded two real frames. Inspect the layout Unity built for rendering.
            var level = Read<TMPro.TMP_Text>(stats, "levelNumberText").rectTransform;
            var levelTotal = Read<TMPro.TMP_Text>(stats, "levelTotalText").rectTransform;
            var readout = (RectTransform)level.parent;
            var levelRow = (RectTransform)readout.parent;
            var levelLabel = (RectTransform)readout.Find("Label");
            var collect = Read<TMPro.TMP_Text>(stats, "goalColorText").rectTransform;
            var count = Read<TMPro.TMP_Text>(stats, "goalCountText").rectTransform;
            var total = Read<TMPro.TMP_Text>(stats, "goalTotalText").rectTransform;
            var remaining = Read<TMPro.TMP_Text>(stats, "goalRemainingText").rectTransform;
            var countRow = (RectTransform)count.parent;
            float scale = stats.GetComponentInParent<Canvas>().scaleFactor;
            float CanvasUnits(float pixels) => pixels / scale;
            const float tolerance = .01f;
            Assert.That(CanvasUnits(ScreenRect(readout).center.x - ScreenRect(levelRow).center.x), Is.Zero.Within(tolerance));
            Assert.That(CanvasUnits(ScreenRect(level).xMin - ScreenRect(levelLabel).xMax), Is.EqualTo(14f).Within(tolerance));
            Assert.That(CanvasUnits(ScreenRect(levelTotal).xMin - ScreenRect(level).xMax), Is.EqualTo(10f).Within(tolerance));
            Assert.That(CanvasUnits(ScreenRect(count).xMin - ScreenRect(collect).xMin), Is.Zero.Within(tolerance));
            Assert.That(CanvasUnits(ScreenRect(total).xMin - ScreenRect(count).xMax), Is.EqualTo(10f).Within(tolerance));
            Assert.That(CanvasUnits(ScreenRect(remaining).xMax - ScreenRect(countRow).xMax), Is.Zero.Within(tolerance));
            Assert.That(CanvasUnits(ScreenRect(remaining).xMin - ScreenRect(total).xMax), Is.GreaterThanOrEqualTo(12f - tolerance));
        }

        private IEnumerator ApplySafeArea(Rect units)
        {
            var layout = hud.GetComponentInParent<SafeAreaLayout>();
            float scale = layout.GetComponentInParent<Canvas>().scaleFactor;
            layout.enabled = false;
            layout.ApplyLayout(new Rect(units.position * scale, units.size * scale),
                new Vector2Int(Screen.width, Screen.height), scale);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator CompactContent_ExpandedOrScaled_RecoversWithUnchangedCellSize([Values(700, 1080)] int width)
        {
            var layout = hud.GetComponentInParent<SafeAreaLayout>();
            var content = (RectTransform)layout.TopBar.Find("CompactHud/Content");
            var canvas = layout.GetComponentInParent<Canvas>();
            float scale = canvas.scaleFactor;
            float height = width == 1080 ? 1000 : Screen.height;
            var area = new Rect((Screen.width - width) * .5f, 0, width, height);
            layout.enabled = false;
            layout.ApplyLayout(area, new Vector2Int(Screen.width, Screen.height), scale);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            yield return null;

            var geometry = HudTierLayout.CompactHud(area.size / scale, layout.SideMargin);
            Assert.That(geometry.Mode, Is.EqualTo(width == 1080 ? CompactHudMode.Expanded : CompactHudMode.Scaled));
            Assert.That(content.rect.width, Is.EqualTo(722).Within(.01f));
            Assert.That(content.localScale.x, Is.EqualTo(geometry.ContentScale));
            Assert.That(layout.TopBar.rect.height, Is.EqualTo(112));
            float expectedCell = Mathf.Min(width / scale - 96, height / scale - 360)
                / BoardCameraFraming.BoardEnvelopeSize * scale;
            Vector3 low = inputCamera.WorldToScreenPoint(new Vector3(-4, -4, 0));
            Vector3 high = inputCamera.WorldToScreenPoint(new Vector3(4, 4, 0));
            Assert.That((high.x - low.x) / 8, Is.EqualTo(expectedCell).Within(.01f));
            AssertCameraFitAndPicking();

            layout.ApplyLayout(new Rect(0, 0, Screen.width, 1440f * scale), new Vector2Int(Screen.width, Screen.height), scale);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            yield return null;
            Assert.That(content.localScale, Is.EqualTo(Vector3.one));
            Assert.That(content.rect.width, Is.EqualTo(layout.TopBar.rect.width).Within(.01f));
            Assert.That(layout.TopBar.rect.height, Is.EqualTo(112));
            low = inputCamera.WorldToScreenPoint(new Vector3(-4, -4, 0));
            high = inputCamera.WorldToScreenPoint(new Vector3(4, 4, 0));
            Assert.That((high.x - low.x) / 8, Is.EqualTo(120).Within(.01f));
            AssertCameraFitAndPicking();
        }

        private static T Read<T>(object target, string name)
        {
            return (T)target.GetType().GetField(name, Fields).GetValue(target);
        }
    }
}
