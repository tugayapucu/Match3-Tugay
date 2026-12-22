using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Match3.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using SharedCue = Match3.Presentation.GameSoundEffects.SharedCue;
using Object = UnityEngine.Object;

namespace Match3.Presentation.Tests
{
    public class GameSoundEffectsTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private const float InitialVolume = 0.61f;

        private readonly Dictionary<string, AudioClip> clips = new();
        private readonly List<(AudioSource source, AudioClip clip)> commands = new();
        private readonly Dictionary<AudioSource, AudioClip> slots = new();
        private GameObject root;
        private GameSoundEffects effects;
        private AudioSource specialSource;
        private AudioSource sharedSource;
        private SoundPreference preference;
        private float initialListenerVolume;
        private string key;

        [SetUp]
        public void SetUp()
        {
            initialListenerVolume = AudioListener.volume;
            AudioListener.volume = InitialVolume;
            key = "Match3.Tests.GameSoundEffects." + Guid.NewGuid().ToString("N");
            preference = new SoundPreference(key);
            root = new GameObject("GameSoundEffects fixture");
            root.SetActive(false);
            specialSource = root.AddComponent<AudioSource>();
            sharedSource = root.AddComponent<AudioSource>();
            effects = root.AddComponent<GameSoundEffects>();
            Assign("specialSource", specialSource);
            Assign("sharedSource", sharedSource);
            Assign("preference", preference);
            Assign("playbackOverride", (Action<AudioSource, AudioClip>)Record);

            foreach (string field in new[]
            {
                "beam", "wisp", "nova", "spectrumCore", "select", "swap", "rollback", "clear",
                "cascade1", "cascade2", "cascade3", "cascade4", "create", "button", "victory", "defeat"
            })
            {
                AudioClip clip = AudioClip.Create(field, 480, 1, 48000, false);
                clips.Add(field, clip);
                Assign(field, clip);
            }
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (root != null)
                    Object.DestroyImmediate(root);
            }
            finally
            {
                foreach (AudioClip clip in clips.Values)
                    Object.DestroyImmediate(clip);
                clips.Clear();
                slots.Clear();
                commands.Clear();
                AudioListener.volume = initialListenerVolume;
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [TestCase(TileType.HorizontalRocket, "beam")]
        [TestCase(TileType.VerticalRocket, "beam")]
        [TestCase(TileType.Propeller, "wisp")]
        [TestCase(TileType.TNT, "nova")]
        [TestCase(TileType.LightBall, "spectrumCore")]
        public void SpecialRequest_UsesApprovedMapping(TileType type, string clip)
        {
            root.SetActive(true);
            effects.RequestSpecial(type);
            AssertCommands((specialSource, clips[clip]));
        }

        [Test]
        public void SequentialSpecials_ReplaceEarlierAndRepeatedCuesInOneSlot()
        {
            root.SetActive(true);
            effects.Request(SharedCue.Clear);
            effects.RequestSpecial(TileType.LightBall);
            effects.RequestSpecial(TileType.TNT);
            effects.RequestSpecial(TileType.TNT);

            AssertCommands((sharedSource, clips["clear"]), (specialSource, clips["spectrumCore"]),
                (specialSource, clips["nova"]), (specialSource, clips["nova"]));
            Assert.That(slots.Count, Is.EqualTo(2));
            Assert.That(slots[specialSource], Is.SameAs(clips["nova"]));
            Assert.That(slots[sharedSource], Is.SameAs(clips["clear"]));
        }

        [Test]
        public void SharedCues_ReplaceEachOtherWithoutStoppingTheSpecial()
        {
            root.SetActive(true);
            effects.RequestSpecial(TileType.Propeller);
            commands.Clear();

            var expected = new (SharedCue cue, string clip)[]
            {
                (SharedCue.Select, "select"), (SharedCue.Swap, "swap"), (SharedCue.Rollback, "rollback"),
                (SharedCue.Clear, "clear"), (SharedCue.Cascade1, "cascade1"), (SharedCue.Cascade2, "cascade2"),
                (SharedCue.Cascade3, "cascade3"), (SharedCue.Cascade4, "cascade4"), (SharedCue.Create, "create"),
                (SharedCue.Button, "button")
            };
            foreach (var (cue, clip) in expected)
            {
                effects.Request(cue);
                AssertCommands((sharedSource, clips[clip]));
                Assert.That(slots[specialSource], Is.SameAs(clips["wisp"]));
                commands.Clear();
            }
        }

        [Test]
        public void OutcomeAndAcceptedNavigation_StopBothBeforeReplacingShared()
        {
            root.SetActive(true);
            effects.RequestSpecial(TileType.LightBall);
            effects.Request(SharedCue.Cascade4);
            commands.Clear();

            effects.PresentOutcome(true);
            AssertStopsThenShared("victory");
            commands.Clear();
            effects.PlayAcceptedNavigation();
            AssertStopsThenShared("button");
            commands.Clear();
            effects.PresentOutcome(false);
            AssertStopsThenShared("defeat");
        }

        [Test]
        public void Mute_ClearsBothSlotsAndSuppressesAllRequestsUntilUnmuted()
        {
            root.SetActive(true);
            effects.RequestSpecial(TileType.LightBall);
            effects.Request(SharedCue.Clear);
            commands.Clear();

            effects.SetMuted(true);
            Assert.That(AudioListener.volume, Is.EqualTo(InitialVolume), "Sound Off never mutes the listener.");
            Assert.That(preference.LoadMuted(), Is.True);
            AssertCommands((specialSource, null), (sharedSource, null));
            Assert.That(slots, Is.Empty);
            commands.Clear();
            effects.SetMuted(true);
            effects.RequestSpecial(TileType.TNT);
            effects.Request(SharedCue.Button);
            effects.PresentOutcome(false);
            effects.PlayAcceptedNavigation();
            Assert.That(commands, Is.Empty);

            effects.SetMuted(false);
            Assert.That(AudioListener.volume, Is.EqualTo(InitialVolume));
            Assert.That(preference.LoadMuted(), Is.False);
            Assert.That(commands, Is.Empty);
            Assert.That(slots, Is.Empty);
            effects.Request(SharedCue.Button);
            AssertCommands((sharedSource, clips["button"]));
        }

        // Step 18.6.3c: a skipped celebration silences playback temporarily; nothing about the saved mute changes.
        [Test]
        public void Suppression_StopsBothSlots_DropsEveryRequest_AndNeverTouchesTheSavedMute()
        {
            root.SetActive(true);
            effects.RequestSpecial(TileType.Propeller);
            effects.Request(SharedCue.Create);
            commands.Clear();

            effects.SetSuppressed(true);
            Assert.That(effects.IsSuppressed, Is.True);
            AssertCommands((specialSource, null), (sharedSource, null));
            commands.Clear();
            effects.SetSuppressed(true);
            effects.RequestSpecial(TileType.HorizontalRocket);
            effects.Request(SharedCue.Cascade2);
            effects.PresentOutcome(true);
            effects.PlayAcceptedNavigation();
            Assert.That(commands, Is.Empty, "A repeated suppression and every request are silent.");
            Assert.That(effects.IsMuted, Is.False);
            Assert.That(AudioListener.volume, Is.EqualTo(InitialVolume));
            Assert.That(PlayerPrefs.HasKey(key), Is.False, "Suppression is never saved.");

            effects.SetSuppressed(false);
            Assert.That(effects.IsSuppressed, Is.False);
            Assert.That(commands, Is.Empty, "Releasing plays nothing by itself.");
            effects.PresentOutcome(true);
            AssertStopsThenShared("victory");

            // Muted and suppressed are independent: releasing suppression leaves the saved mute in force.
            effects.SetMuted(true);
            effects.SetSuppressed(true);
            effects.SetSuppressed(false);
            commands.Clear();
            effects.PresentOutcome(true);
            Assert.That(commands, Is.Empty);
            Assert.That(effects.IsMuted, Is.True);
            Assert.That(preference.LoadMuted(), Is.True);
            Assert.That(AudioListener.volume, Is.EqualTo(InitialVolume));
        }

        // Step 18.6.4b: Sound Off is SFX-only, so the listener (and with it the music) is never muted or restored.
        [Test]
        public void InitialPreferenceAndReenable_ApplyMuteWithoutTouchingTheListener()
        {
            preference.SaveMuted(true);
            root.SetActive(true);
            Assert.That(effects.IsMuted, Is.True);
            Assert.That(AudioListener.volume, Is.EqualTo(InitialVolume));
            effects.RequestSpecial(TileType.TNT);
            Assert.That(commands, Is.Empty);

            effects.enabled = false;
            Assert.That(AudioListener.volume, Is.EqualTo(InitialVolume));
            AssertCommands((specialSource, null), (sharedSource, null));
            commands.Clear();
            effects.Request(SharedCue.Clear);
            effects.SetMuted(false);
            Assert.That(commands, Is.Empty, "A disabled owner neither plays nor changes the saved mute.");
            Assert.That(preference.LoadMuted(), Is.True);

            const float volumeBeforeReenable = 0.73f;
            AudioListener.volume = volumeBeforeReenable;
            effects.enabled = true;
            Assert.That(effects.IsMuted, Is.True);
            Assert.That(AudioListener.volume, Is.EqualTo(volumeBeforeReenable));
            Assert.That(commands, Is.Empty);
            effects.SetMuted(false);
            Assert.That(AudioListener.volume, Is.EqualTo(volumeBeforeReenable));
            effects.RequestSpecial(TileType.TNT);
            AssertCommands((specialSource, clips["nova"]));
            commands.Clear();
            effects.SetMuted(true);
            Assert.That(AudioListener.volume, Is.EqualTo(volumeBeforeReenable));
            Object.DestroyImmediate(root);
            Assert.That(AudioListener.volume, Is.EqualTo(volumeBeforeReenable));
        }

        [Test]
        public void RealSources_UseFixedSettingsAndClearTheirClipsOnMuteAndDisable()
        {
            Assign("playbackOverride", null);
            // The source routing, replacement and stop path run normally with silent clips.
            specialSource.mute = sharedSource.mute = true;
            root.SetActive(true);
            Assert.That(root.GetComponents<AudioSource>(), Has.Length.EqualTo(2));
            AssertSource(specialSource, 0.78f);
            AssertSource(sharedSource, 0.65f);
            effects.Request(SharedCue.Select);
            effects.RequestSpecial(TileType.HorizontalRocket);
            effects.RequestSpecial(TileType.TNT);
            Assert.That(specialSource.clip, Is.SameAs(clips["nova"]));
            Assert.That(sharedSource.clip, Is.SameAs(clips["select"]));
            effects.PresentOutcome(false);
            Assert.That(specialSource.clip, Is.Null);
            Assert.That(sharedSource.clip, Is.SameAs(clips["defeat"]));

            effects.RequestSpecial(TileType.Propeller);
            effects.SetMuted(true);
            Assert.That(specialSource.clip, Is.Null);
            Assert.That(sharedSource.clip, Is.Null);
            effects.SetMuted(false);
            Assert.That(specialSource.clip, Is.Null);
            Assert.That(sharedSource.clip, Is.Null);
            effects.RequestSpecial(TileType.LightBall);
            effects.Request(SharedCue.Clear);
            effects.enabled = false;
            Assert.That(specialSource.clip, Is.Null);
            Assert.That(sharedSource.clip, Is.Null);
        }

        [TestCase("sharedSource", "Assign distinct Special and Shared audio sources.")]
        [TestCase("victory", "Assign all sixteen sound effect clips.")]
        public void InvalidConfiguration_IsRejectedBeforePlaybackIsAllowed(string field, string message)
        {
            Assign(field, field == "sharedSource" ? specialSource : null);
            preference.SaveMuted(true);
            LogAssert.Expect(LogType.Exception, new Regex(Regex.Escape(message)));
            root.SetActive(true);
            Assert.That(AudioListener.volume, Is.EqualTo(InitialVolume));
            effects.Request(SharedCue.Button);
            Assert.That(commands, Is.Empty);
        }

        private void Assign(string field, object value)
        {
            typeof(GameSoundEffects).GetField(field, Fields).SetValue(effects, value);
        }

        private void Record(AudioSource source, AudioClip clip)
        {
            commands.Add((source, clip));
            if (clip == null)
                slots.Remove(source);
            else
                slots[source] = clip;
        }

        private void AssertCommands(params (AudioSource source, AudioClip clip)[] expected)
        {
            Assert.That(commands, Is.EqualTo(expected));
        }

        private void AssertStopsThenShared(string clip)
        {
            AssertCommands((specialSource, null), (sharedSource, null), (sharedSource, clips[clip]));
            Assert.That(slots.Count, Is.EqualTo(1));
            Assert.That(slots[sharedSource], Is.SameAs(clips[clip]));
        }

        private static void AssertSource(AudioSource source, float volume)
        {
            Assert.That(source.volume, Is.EqualTo(volume));
            Assert.That(source.pitch, Is.EqualTo(1f));
            Assert.That(source.spatialBlend, Is.Zero);
            Assert.That(source.spatialize, Is.False);
            Assert.That(source.playOnAwake, Is.False);
            Assert.That(source.loop, Is.False);
            Assert.That(source.clip, Is.Null);
        }
    }
}
