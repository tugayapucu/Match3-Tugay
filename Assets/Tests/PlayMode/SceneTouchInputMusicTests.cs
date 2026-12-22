using System;
using System.Collections;
using System.Linq;
using Match3.Core;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Match3.Presentation.Tests
{
    // Step 18.6.4b: background music in the production scene. Playback is recorded through GameMusic's test hook, so
    // these tests check what the game asks the music source to do without making sound.
    public partial class SceneTouchInputTests
    {
        [UnityTest]
        public IEnumerator Music_SceneOwnsOneLoopingSource_AndIsolatedLoadsLeaveTheRealKeyAlone()
        {
            var all = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<GameMusic>(true)).ToArray();
            Assert.That(all, Is.EqualTo(new[] { music }));
            Assert.That(Read<GameMusic>(flow, "music"), Is.SameAs(music));
            var sound = bootstrap.SoundEffects;
            Assert.That(music.gameObject, Is.SameAs(sound.gameObject), "Music lives on the existing audio owner.");

            var source = Read<AudioSource>(music, "musicSource");
            var sources = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<AudioSource>(true)).ToArray();
            Assert.That(sources, Is.EquivalentTo(new[]
                { Read<AudioSource>(sound, "specialSource"), Read<AudioSource>(sound, "sharedSource"), source }));
            Assert.That(sources.Where(candidate => candidate.loop), Is.EqualTo(new[] { source }), "Only the music loops.");
            Assert.That(source.clip, Is.SameAs(Read<AudioClip>(music, "music")));
            Assert.That(source.clip.name, Is.EqualTo("cosmic-cruise-loop"));
            Assert.That((source.volume, source.priority, source.spatialBlend, source.playOnAwake, source.pitch),
                Is.EqualTo((0.35f, 0, 0f, false, 1f)));

            // The fixture initialized music with fresh isolated keys before Start: Music On, one play, no real key.
            Assert.That(music.IsInitialized && !music.IsMuted, Is.True);
            Assert.That(musicCommands, Is.EqualTo(new[] { "play" }));
            Assert.That(PlayerPrefs.GetInt(progressKey + ".music", -1), Is.Zero);
            Assert.That(SnapshotPreference(RealMusicKey), Is.EqualTo(realMusicAtStart), "Real music preference");
            yield return null;
            Assert.That(musicCommands, Is.EqualTo(new[] { "play" }), "Start does not initialize or play a second time.");
        }

        [UnityTest]
        public IEnumerator Music_PlaysOnceThroughSettingsRestartOutcomeMenuAndNewLevels()
        {
            Assert.That(musicCommands, Is.EqualTo(new[] { "play" }));
            Assert.That(flow.OpenSettings() && flow.CloseSettings(), Is.True);
            Assert.That(flow.Restart() && flow.Confirm(), Is.True);
            LoseCurrentLevel();
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Outcome));
            Assert.That(flow.Retry(), Is.True);
            Assert.That(flow.ReturnToMenu() && flow.Confirm(), Is.True);
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.MainMenu));
            Assert.That(flow.OpenSettings() && flow.CloseSettings(), Is.True);
            yield return null;
            Assert.That(flow.Play(), Is.True);
            LoseCurrentLevel();
            Assert.That(flow.ReturnToMenu(), Is.True);
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.MainMenu));
            yield return null;
            Assert.That(musicCommands, Is.EqualTo(new[] { "play" }), "Navigation never pauses or restarts the music.");
            Assert.That(music.IsMuted, Is.False);
        }

        [UnityTest]
        public IEnumerator Settings_SoundAndMusicAreIndependentInGameplayAndMenu()
        {
            var sound = bootstrap.SoundEffects;
            yield return TapSettingsButton(141, Read<Button>(hud, "gameplayMenuButton"));
            Assert.That((SoundLabel, MusicLabel), Is.EqualTo(("Sound: On", "Music: On")));
            CheckSettingsPanel(fromGameplay: true);

            playbackCommands.Clear();
            musicCommands.Clear();
            yield return TapSettingsButton(142, MusicButton);
            Assert.That(music.IsMuted, Is.True);
            Assert.That(musicCommands, Is.EqualTo(new[] { "pause" }), "Music Off pauses only the music.");
            Assert.That(sound.IsMuted, Is.False);
            Assert.That(playbackCommands, Is.EqualTo(new[] { "ui-soft" }), "Effects stay available with Music Off.");
            Assert.That((SoundLabel, MusicLabel), Is.EqualTo(("Sound: On", "Music: Off")));
            Assert.That(PlayerPrefs.GetInt(progressKey + ".music", -1), Is.EqualTo(1));
            Assert.That(PlayerPrefs.HasKey(progressKey + ".sound"), Is.False, "Music never writes Sound.");

            playbackCommands.Clear();
            musicCommands.Clear();
            yield return TapSettingsButton(143, Read<Button>(SettingsPanel, "soundButton"));
            Assert.That(sound.IsMuted, Is.True);
            Assert.That(playbackCommands, Is.EqualTo(new[] { "stop-special", "stop-shared" }));
            Assert.That(musicCommands, Is.Empty, "Sound never changes Music.");
            Assert.That(music.IsMuted, Is.True);
            Assert.That(AudioListener.volume, Is.EqualTo(listenerVolume));

            playbackCommands.Clear();
            yield return TapSettingsButton(144, MusicButton);
            Assert.That(music.IsMuted, Is.False);
            Assert.That(musicCommands, Is.EqualTo(new[] { "unpause" }), "Music On resumes where it paused.");
            Assert.That(playbackCommands, Is.Empty, "With Sound Off the toggle plays no tick.");
            Assert.That((SoundLabel, MusicLabel), Is.EqualTo(("Sound: Off", "Music: On")));
            Assert.That(PlayerPrefs.GetInt(progressKey + ".music", -1), Is.Zero);
            Assert.That(PlayerPrefs.GetInt(progressKey + ".sound", -1), Is.EqualTo(1));
            yield return TapSettingsButton(145, Read<Button>(SettingsPanel, "closeButton"));
            Assert.That(flow.Mode, Is.EqualTo(GameFlowMode.Playing));

            // The Main Menu Settings card shows and changes the same two settings.
            Assert.That(flow.ReturnToMenu() && flow.Confirm(), Is.True);
            yield return null;
            yield return TapSettingsButton(146, Read<Button>(Read<MainMenuView>(flow, "mainMenu"), "settingsButton"));
            Assert.That((SoundLabel, MusicLabel), Is.EqualTo(("Sound: Off", "Music: On")));
            CheckSettingsPanel(fromGameplay: false);
            musicCommands.Clear();
            yield return TapSettingsButton(147, MusicButton);
            Assert.That((SoundLabel, MusicLabel), Is.EqualTo(("Sound: Off", "Music: Off")));
            Assert.That(musicCommands, Is.EqualTo(new[] { "pause" }));
            CheckSettingsPanel(fromGameplay: false);
        }

        // The production path: no injected music, so GameMusic.Start initializes from the real keys. A muted Sound
        // upgrade starts with Music Off and never plays; afterwards the two settings are independent and persisted.
        [UnityTest]
        public IEnumerator Settings_RealMusicPreference_MutedUpgradeStartsOffThenStaysIndependent()
        {
            hadRealSoundPreference = PlayerPrefs.HasKey(SoundPreference.DefaultKey);
            realSoundPreference = PlayerPrefs.GetInt(SoundPreference.DefaultKey);
            restoreRealSoundPreference = true;
            yield return SceneManager.UnloadSceneAsync(scene);
            PlayerPrefs.SetInt(SoundPreference.DefaultKey, 1);
            PlayerPrefs.DeleteKey(RealMusicKey);
            PlayerPrefs.Save();

            yield return LoadScene(realSoundPreference: true, realMusicPreference: true);
            Assert.That(music.IsInitialized && music.IsMuted, Is.True, "Sound Off before music existed: Music Off.");
            Assert.That(musicCommands, Is.Empty, "Muted music never starts.");
            Assert.That(PlayerPrefs.GetInt(RealMusicKey, -1), Is.EqualTo(1), "The adopted value is saved.");
            yield return TapSettingsButton(151, Read<Button>(Read<MainMenuView>(flow, "mainMenu"), "settingsButton"));
            Assert.That((SoundLabel, MusicLabel), Is.EqualTo(("Sound: Off", "Music: Off")));
            yield return TapSettingsButton(152, Read<Button>(SettingsPanel, "soundButton"));
            Assert.That(PlayerPrefs.GetInt(SoundPreference.DefaultKey, -1), Is.Zero);
            Assert.That(PlayerPrefs.GetInt(RealMusicKey, -1), Is.EqualTo(1), "Sound On does not change Music.");
            Assert.That(musicCommands, Is.Empty);

            yield return SceneManager.UnloadSceneAsync(scene);
            yield return LoadScene(realSoundPreference: true, realMusicPreference: true);
            Assert.That(bootstrap.SoundEffects.IsMuted, Is.False);
            Assert.That(music.IsMuted, Is.True, "Initialization happened once; the saved Music Off stays.");
            Assert.That(musicCommands, Is.Empty);
            yield return TapSettingsButton(153, Read<Button>(Read<MainMenuView>(flow, "mainMenu"), "settingsButton"));
            yield return TapSettingsButton(154, MusicButton);
            Assert.That(musicCommands, Is.EqualTo(new[] { "play" }), "The first unmute starts playback.");
            Assert.That(PlayerPrefs.GetInt(RealMusicKey, -1), Is.Zero);
            Assert.That(MusicLabel, Is.EqualTo("Music: On"));
        }

        private Button MusicButton => Read<Button>(SettingsPanel, "musicButton");
        private string SoundLabel => Read<TMP_Text>(SettingsPanel, "soundLabel").text;
        private string MusicLabel => Read<TMP_Text>(SettingsPanel, "musicLabel").text;
    }
}
