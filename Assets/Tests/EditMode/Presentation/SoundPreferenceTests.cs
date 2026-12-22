using System;
using NUnit.Framework;
using UnityEngine;

namespace Match3.Presentation.Tests
{
    public class SoundPreferenceTests
    {
        private string key;
        private SoundPreference preference;

        [SetUp]
        public void SetUp()
        {
            key = "Match3.Tests.SoundPreference." + Guid.NewGuid().ToString("N");
            preference = new SoundPreference(key);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.DeleteKey(key + ".music");
            PlayerPrefs.DeleteKey(key + ".progression");
            PlayerPrefs.DeleteKey(key + ".unrelated");
            PlayerPrefs.Save();
        }

        [Test]
        public void MissingValue_DefaultsOnWithoutWriting()
        {
            Assert.That(SoundPreference.DefaultKey, Is.EqualTo("Match3.SoundMuted.v1"));
            Assert.That(preference.LoadMuted(), Is.False);
            Assert.That(PlayerPrefs.HasKey(key), Is.False);
        }

        [Test]
        public void InvalidValue_DefaultsOnWithoutNormalizing()
        {
            PlayerPrefs.SetInt(key, 42);
            Assert.That(preference.LoadMuted(), Is.False);
            preference.SaveMuted(false);
            Assert.That(PlayerPrefs.GetInt(key), Is.EqualTo(42));
        }

        [Test]
        public void ChangedValue_PersistsAcrossInstancesAndPreservesOtherPreferences()
        {
            var progression = new ProgressionStore(5, key + ".progression");
            progression.Save(3);
            int normalProgression = PlayerPrefs.GetInt(ProgressionStore.DefaultKey, -1);
            PlayerPrefs.SetString(key + ".unrelated", "unchanged");

            preference.SaveMuted(true);
            Assert.That(PlayerPrefs.GetInt(key), Is.EqualTo(1));
            var reopened = new SoundPreference(key);
            Assert.That(reopened.LoadMuted(), Is.True);
            reopened.SaveMuted(false);
            Assert.That(PlayerPrefs.GetInt(key, -1), Is.Zero);
            Assert.That(preference.LoadMuted(), Is.False);
            Assert.That(progression.Load(), Is.EqualTo(3));
            Assert.That(PlayerPrefs.GetInt(ProgressionStore.DefaultKey, -1), Is.EqualTo(normalProgression));
            Assert.That(PlayerPrefs.GetString(key + ".unrelated"), Is.EqualTo("unchanged"));
        }

        [Test]
        public void SameValue_DoesNotCreatePreference()
        {
            preference.SaveMuted(false);
            Assert.That(PlayerPrefs.HasKey(key), Is.False);
        }

        // Step 18.6.4b: Music adopts Sound once. Here `preference` plays the Sound role and `music` the Music role.
        [Test]
        public void MusicKey_IsSeparateFromSound()
        {
            Assert.That(GameMusic.MusicKey, Is.EqualTo("Match3.MusicMuted.v1"));
            Assert.That(GameMusic.MusicKey, Is.Not.EqualTo(SoundPreference.DefaultKey));
        }

        [TestCase(null, false, TestName = "InitializeFrom_FreshInstallation_SavesMusicOn")]
        [TestCase(0, false, TestName = "InitializeFrom_SoundOnUpgrade_SavesMusicOn")]
        [TestCase(1, true, TestName = "InitializeFrom_SoundOffUpgrade_SavesMusicOff")]
        [TestCase(42, false, TestName = "InitializeFrom_InvalidSound_ReadsAsOnAndIsNotRewritten")]
        public void InitializeFrom_AdoptsTheSoundStateOnceAndSavesIt(int? sound, bool expectedMuted)
        {
            if (sound.HasValue) PlayerPrefs.SetInt(key, sound.Value);
            var music = new SoundPreference(key + ".music");

            Assert.That(music.InitializeFrom(preference), Is.EqualTo(expectedMuted));
            Assert.That(PlayerPrefs.GetInt(key + ".music", -1), Is.EqualTo(expectedMuted ? 1 : 0));
            Assert.That(PlayerPrefs.HasKey(key), Is.EqualTo(sound.HasValue), "Sound is never created.");
            if (sound.HasValue) Assert.That(PlayerPrefs.GetInt(key), Is.EqualTo(sound.Value), "Sound is never rewritten.");
        }

        [TestCase(0, 1)]
        [TestCase(1, 0)]
        public void InitializeFrom_KeepsAValidSavedMusicChoice(int savedMusic, int sound)
        {
            PlayerPrefs.SetInt(key, sound);
            PlayerPrefs.SetInt(key + ".music", savedMusic);
            var music = new SoundPreference(key + ".music");

            Assert.That(music.InitializeFrom(preference), Is.EqualTo(savedMusic == 1));
            Assert.That(PlayerPrefs.GetInt(key + ".music"), Is.EqualTo(savedMusic));
            Assert.That(PlayerPrefs.GetInt(key), Is.EqualTo(sound));
        }

        [Test]
        public void InitializeFrom_InvalidMusic_IsTreatedAsMissingAndCorrected()
        {
            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.SetInt(key + ".music", 42);
            var music = new SoundPreference(key + ".music");
            Assert.That(music.InitializeFrom(preference), Is.True);
            Assert.That(PlayerPrefs.GetInt(key + ".music"), Is.EqualTo(1));

            PlayerPrefs.SetString(key + ".music", "on");
            PlayerPrefs.SetInt(key, 0);
            Assert.That(music.InitializeFrom(preference), Is.False, "A non-integer value is not a valid choice either.");
            Assert.That(PlayerPrefs.GetInt(key + ".music", -1), Is.Zero);
        }

        [Test]
        public void InitializeFrom_RunsOnce_ThenBothSettingsAreIndependent()
        {
            var progression = new ProgressionStore(5, key + ".progression");
            progression.Save(2);
            PlayerPrefs.SetString(key + ".unrelated", "unchanged");
            var music = new SoundPreference(key + ".music");
            Assert.That(music.InitializeFrom(preference), Is.False);

            preference.SaveMuted(true);
            Assert.That(music.InitializeFrom(preference), Is.False, "A later Sound change cannot reach Music.");
            Assert.That(music.LoadMuted(), Is.False);
            music.SaveMuted(true);
            Assert.That(preference.LoadMuted(), Is.True);
            preference.SaveMuted(false);
            Assert.That(new SoundPreference(key + ".music").InitializeFrom(preference), Is.True);
            Assert.That(progression.Load(), Is.EqualTo(2));
            Assert.That(PlayerPrefs.GetString(key + ".unrelated"), Is.EqualTo("unchanged"));
        }

        [Test]
        public void InitializeFrom_RequiresASource()
        {
            Assert.That(() => preference.InitializeFrom(null), Throws.ArgumentNullException);
            Assert.That(PlayerPrefs.HasKey(key), Is.False);
        }
    }
}
