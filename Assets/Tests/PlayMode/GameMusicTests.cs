using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Match3.Presentation.Tests
{
    // Step 18.6.4b. Each test initializes with isolated keys in the same frame it enables the component, so Start (which
    // would read the real keys) never runs; TearDown also checks that the real Music key was not touched.
    public class GameMusicTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject root;
        private GameMusic music;
        private AudioSource source;
        private AudioClip clip;
        private SoundPreference musicPreference;
        private SoundPreference soundPreference;
        private List<string> commands;
        private string key;
        private float listenerVolume;
        private (bool has, int value) realMusic;

        [SetUp]
        public void SetUp()
        {
            realMusic = (PlayerPrefs.HasKey(GameMusic.MusicKey), PlayerPrefs.GetInt(GameMusic.MusicKey));
            listenerVolume = AudioListener.volume;
            key = "Match3.Tests.GameMusic." + Guid.NewGuid().ToString("N");
            musicPreference = new SoundPreference(key + ".music");
            soundPreference = new SoundPreference(key + ".sound");
            commands = new List<string>();
            root = new GameObject("GameMusic fixture");
            root.SetActive(false);
            source = root.AddComponent<AudioSource>();
            music = root.AddComponent<GameMusic>();
            clip = AudioClip.Create("silent loop", 48000, 2, 48000, false);
            Assign("musicSource", source);
            Assign("music", clip);
            Assign("playbackOverride", (Action<string>)commands.Add);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (root != null) Object.DestroyImmediate(root);
                Object.DestroyImmediate(clip);
            }
            finally
            {
                PlayerPrefs.DeleteKey(key + ".music");
                PlayerPrefs.DeleteKey(key + ".sound");
                PlayerPrefs.Save();
            }
            Assert.That((PlayerPrefs.HasKey(GameMusic.MusicKey), PlayerPrefs.GetInt(GameMusic.MusicKey)),
                Is.EqualTo(realMusic), "The real Music key must be untouched.");
            Assert.That(AudioListener.volume, Is.EqualTo(listenerVolume));
        }

        [Test]
        public void EnableConfiguresTheSource_ButOnlyInitializePlays()
        {
            root.SetActive(true);
            Assert.That((source.volume, source.priority, source.loop, source.playOnAwake, source.spatialBlend, source.pitch),
                Is.EqualTo((0.35f, 0, true, false, 0f, 1f)));
            Assert.That(source.spatialize, Is.False);
            Assert.That(source.clip, Is.SameAs(clip));
            Assert.That(music.IsInitialized, Is.False);
            music.SetMuted(true);
            Assert.That(commands, Is.Empty, "Nothing plays or saves before initialization.");
            Assert.That(PlayerPrefs.HasKey(key + ".music"), Is.False);

            music.Initialize(musicPreference, soundPreference);
            Assert.That(music.IsInitialized && !music.IsMuted, Is.True, "Fresh installation: Music On.");
            Assert.That(commands, Is.EqualTo(new[] { "play" }));
            Assert.That(PlayerPrefs.GetInt(key + ".music", -1), Is.Zero);
            Assert.That(() => music.Initialize(musicPreference, soundPreference), Throws.InvalidOperationException);
            Assert.That(commands, Has.Count.EqualTo(1));
        }

        [Test]
        public void MutedUpgrade_StartsMutedAndNeverPlaysUntilUnmuted()
        {
            soundPreference.SaveMuted(true);
            root.SetActive(true);
            music.Initialize(musicPreference, soundPreference);
            Assert.That(music.IsMuted, Is.True);
            Assert.That(commands, Is.Empty);
            Assert.That(PlayerPrefs.GetInt(key + ".music", -1), Is.EqualTo(1));

            music.SetMuted(false);
            Assert.That(commands, Is.EqualTo(new[] { "play" }), "The first unmute starts playback.");
            Assert.That(soundPreference.LoadMuted(), Is.True, "Sound is unchanged.");
        }

        [Test]
        public void MuteUnmuteAndDisable_PauseAndResumeOnlyTheMusic()
        {
            root.SetActive(true);
            music.Initialize(musicPreference, soundPreference);
            music.SetMuted(true);
            music.SetMuted(true);
            music.SetMuted(false);
            Assert.That(commands, Is.EqualTo(new[] { "play", "pause", "unpause" }));
            Assert.That(musicPreference.LoadMuted(), Is.False);
            Assert.That(PlayerPrefs.HasKey(key + ".sound"), Is.False, "Music never writes Sound.");

            commands.Clear();
            music.enabled = false;
            music.SetMuted(true);
            Assert.That(commands, Is.EqualTo(new[] { "pause" }), "Disabling pauses; a disabled component ignores mute.");
            Assert.That(music.IsMuted || musicPreference.LoadMuted(), Is.False);
            music.enabled = true;
            Assert.That(commands, Is.EqualTo(new[] { "pause", "unpause" }));

            commands.Clear();
            music.SetMuted(true);
            music.enabled = false;
            music.enabled = true;
            Assert.That(commands, Is.EqualTo(new[] { "pause" }), "Muted music stays paused across re-enable.");
        }

        [Test]
        public void InvalidConfiguration_CannotInitializeOrPlay()
        {
            Assign("music", null);
            LogAssert.Expect(LogType.Exception, new Regex(Regex.Escape("Assign the music source and clip.")));
            root.SetActive(true);
            Assert.That(() => music.Initialize(musicPreference, soundPreference), Throws.InvalidOperationException);
            music.SetMuted(true);
            Assert.That(commands, Is.Empty);
            Assert.That(PlayerPrefs.HasKey(key + ".music"), Is.False);
        }

        [Test]
        public void RealSource_PausesAndResumesWithoutRestarting()
        {
            Assign("playbackOverride", null);
            root.SetActive(true);
            music.Initialize(musicPreference, soundPreference);
            Assert.That(source.isPlaying, Is.True);
            music.SetMuted(true);
            Assert.That(source.isPlaying, Is.False);
            source.timeSamples = 24000;
            music.SetMuted(false);
            Assert.That(source.isPlaying, Is.True);
            Assert.That(source.timeSamples, Is.GreaterThanOrEqualTo(24000), "Resumed where it paused, not restarted.");
            Assert.That(AudioListener.volume, Is.EqualTo(listenerVolume));
        }

        private void Assign(string field, object value)
        {
            typeof(GameMusic).GetField(field, Fields).SetValue(music, value);
        }
    }
}
