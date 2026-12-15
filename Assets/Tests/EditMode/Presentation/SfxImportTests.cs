using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Match3.Presentation.Tests
{
    public class SfxImportTests
    {
        private const string SfxFolder = "Assets/Audio/Sfx";
        private const int SampleRate = 48000;
        private const float PeakTolerance = 0.01f;
        private const float SpecialGain = 0.78f;
        private const float SharedGain = 0.65f;
        private const float PeakBudget = 0.80f;

        private static readonly string[] SpecialCueNames =
        {
            "beam-a", "wisp-a", "nova-a", "spectrum-a"
        };

        [TestCase("select.wav", 5136, 4489,
            "43f6e4be7a925ad42e8c58d11ecccd612034fbec2cec34fa73f0f2fa184b4cfd")]
        [TestCase("swap.wav", 8016, 6062,
            "bb60be0e1ea8225f1da806f871efe1e6b76621c6ff13990e6abb438b82898955")]
        [TestCase("rollback.wav", 8688, 6324,
            "0074c93d235346897815b55a11c2eb769119f0a65b69f7e2417499c20a624ae1")]
        [TestCase("clear.wav", 10992, 9502,
            "03db6a1d30fdec62ca008ee772828434461492195baea4bb858f4c11bea0e806")]
        [TestCase("cascade-1.wav", 10992, 9502,
            "8369aed86770901fcf496136b0ece1f6e4f30ccd5b34a100413cd1322ce8de3a")]
        [TestCase("cascade-2.wav", 10992, 9502,
            "07f299d44dc3eeb3c4d64a3c9eee9ac4828e1b61e0fc361a5628cffbd85e3a7b")]
        [TestCase("cascade-3.wav", 10992, 9502,
            "7a9fedc4906cc6701e703974fd5235d874ad3f21444461ac245cbe9bbc480c35")]
        [TestCase("cascade-4.wav", 10992, 9502,
            "f62e50e1fefdc7ec4493eef1a0b8e8e7e0ce0b31acc392cd7058538c9f552fba")]
        [TestCase("create.wav", 19872, 10485,
            "fda042977b4105f52e739bf2041e61a97e57b81d8c9435181f5910db1728b6d2")]
        [TestCase("beam-a.wav", 21888, 13500,
            "6d7e65f01030a21b4be272abbd1dd1e75280a02bca5d0e31ce8a229e1bd0b8e7")]
        [TestCase("wisp-a.wav", 27264, 11665,
            "cff73387e870f18350be251f0fdbd3bfebc3dcfb21ef4ddc875adf74e665a3c0")]
        [TestCase("nova-a.wav", 33216, 14909,
            "9acdde2bd82289721addc8da399dfcf6ecf18205fcd6aa44781390db80835277")]
        [TestCase("spectrum-a.wav", 50208, 14516,
            "8f937ad2806568c77ae7760211521e196debcba232a7f1bc681fe716efb0f312")]
        [TestCase("victory.wav", 103584, 11960,
            "8eb68e85f304e462ee0300d82ae64094419ca96875064bc846ba061e66287aaa")]
        [TestCase("defeat.wav", 76512, 8552,
            "52c1884586aa74e5def2aab061ada5562c034de3d8754a5632b721ac27960e54")]
        [TestCase("ui-soft.wav", 4080, 3113,
            "a664f64da4e4cd644912303149a4bed6f104277fa6b41a7934060d16f096c27f")]
        public void ApprovedCue_ImportsAsPinnedPcm(string file, int sampleCount, int sourcePeak, string sha256)
        {
            string path = $"{SfxFolder}/{file}";
            using (var hash = SHA256.Create())
            using (var stream = File.OpenRead(path))
            {
                string actual = BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
                Assert.That(actual, Is.EqualTo(sha256));
            }

            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.forceToMono, Is.False);
            Assert.That(importer.loadInBackground, Is.False);
            Assert.That(importer.ContainsSampleSettingsOverride("Android"), Is.False);

            // Android inherits these settings.
            var settings = importer.defaultSampleSettings;
            Assert.That(settings.compressionFormat, Is.EqualTo(AudioCompressionFormat.PCM));
            Assert.That(settings.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad));
            Assert.That(settings.sampleRateSetting, Is.EqualTo(AudioSampleRateSetting.PreserveSampleRate));
            Assert.That(settings.preloadAudioData, Is.True);

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            Assert.That(clip, Is.Not.Null);
            Assert.That(clip.frequency, Is.EqualTo(SampleRate));
            Assert.That(clip.channels, Is.EqualTo(1));
            Assert.That(clip.samples, Is.EqualTo(sampleCount));
            Assert.That(clip.length, Is.EqualTo(sampleCount / (float)SampleRate).Within(0.00001f));
            Assert.That(clip.preloadAudioData, Is.True);
            Assert.That(clip.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad));
            Assert.That(ReadPeak(clip), Is.EqualTo(sourcePeak / 32768f).Within(PeakTolerance));
        }

        [Test]
        public void ImportedPeakBound_UsesFixedSourceGains()
        {
            AudioClip[] clips = AssetDatabase.FindAssets("t:AudioClip", new[] { SfxFolder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid)))
                .ToArray();
            Assert.That(clips, Has.Length.EqualTo(16));
            Assert.That(clips.Select(clip => clip.name).Intersect(SpecialCueNames),
                Is.EquivalentTo(SpecialCueNames));

            float specialPeak = clips.Where(clip => SpecialCueNames.Contains(clip.name)).Max(ReadPeak);
            float sharedPeak = clips.Where(clip => !SpecialCueNames.Contains(clip.name)).Max(ReadPeak);
            float bound = SpecialGain * specialPeak + SharedGain * sharedPeak;
            Assert.That(bound, Is.LessThanOrEqualTo(PeakBudget));
        }

        private static float ReadPeak(AudioClip clip)
        {
            Assert.That(clip.loadState, Is.EqualTo(AudioDataLoadState.Loaded), clip.name);
            var samples = new float[clip.samples * clip.channels];
            Assert.That(clip.GetData(samples, 0), Is.True, clip.name);
            return samples.Max(Mathf.Abs);
        }
    }
}
