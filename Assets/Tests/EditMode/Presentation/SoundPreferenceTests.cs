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
    }
}
