using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Match3.Presentation.Tests
{
    // Step 18.6.4b: source and import validation for the Cosmic Cruise loop. These checks read the source WAV and the
    // importer only. A Streaming clip's decoded samples are not read here; the decoded playback peak and the loop
    // boundary were measured separately during real playback (Step 18.6.4b evidence).
    public class MusicImportTests
    {
        private const string MusicFolder = "Assets/Audio/Music";
        private const string MusicPath = MusicFolder + "/cosmic-cruise-loop.wav";
        private const string SourceSha256 = "3d82d3e728b7882ac518f2dcb32ea3eaa5efe3e35f73d3111a1a8e6ef2fc69be";
        private const int SampleRate = 48000;
        private const int Channels = 2;
        private const int Frames = 3921702;
        private const float VorbisQuality = 0.5f;

        [Test]
        public void SourceWav_IsTheApprovedLoop()
        {
            byte[] bytes = File.ReadAllBytes(MusicPath);
            using (var hash = SHA256.Create())
            {
                string actual = BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
                Assert.That(actual, Is.EqualTo(SourceSha256));
            }

            var (format, channels, rate, bits, dataBytes) = ReadWavHeader(bytes);
            Assert.That((format, channels, rate, bits), Is.EqualTo((1, Channels, SampleRate, 16)), "16-bit stereo PCM");
            Assert.That(dataBytes, Is.EqualTo(Frames * Channels * 2));
        }

        [Test]
        public void Importer_StreamsVorbisOnEveryPlatform()
        {
            var importer = AssetImporter.GetAtPath(MusicPath) as AudioImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.forceToMono, Is.False);
            Assert.That(importer.loadInBackground, Is.False);
            Assert.That(importer.ambisonic, Is.False);
            Assert.That(importer.ContainsSampleSettingsOverride("Android"), Is.False);

            // Android inherits these settings.
            var settings = importer.defaultSampleSettings;
            Assert.That(settings.loadType, Is.EqualTo(AudioClipLoadType.Streaming));
            Assert.That(settings.compressionFormat, Is.EqualTo(AudioCompressionFormat.Vorbis));
            Assert.That(settings.quality, Is.EqualTo(VorbisQuality));
            Assert.That(settings.sampleRateSetting, Is.EqualTo(AudioSampleRateSetting.PreserveSampleRate));
            Assert.That(settings.preloadAudioData, Is.False);
            var android = importer.GetOverrideSampleSettings("Android");
            Assert.That((android.loadType, android.compressionFormat, android.quality),
                Is.EqualTo((AudioClipLoadType.Streaming, AudioCompressionFormat.Vorbis, VorbisQuality)));

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
            Assert.That(clip, Is.Not.Null);
            Assert.That(clip.loadType, Is.EqualTo(AudioClipLoadType.Streaming));
            Assert.That(clip.preloadAudioData, Is.False);
            Assert.That((clip.frequency, clip.channels, clip.samples), Is.EqualTo((SampleRate, Channels, Frames)));
            Assert.That(clip.length, Is.EqualTo(Frames / (float)SampleRate).Within(0.0001f));
        }

        [Test]
        public void MusicFolder_HoldsOnlyTheProductionLoop()
        {
            string[] clips = AssetDatabase.FindAssets("t:AudioClip", new[] { MusicFolder })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.That(clips, Is.EqualTo(new[] { MusicPath }), "The audition candidates stay in Docs/Audio/Music.");
        }

        private static (int format, int channels, int rate, int bits, int dataBytes) ReadWavHeader(byte[] bytes)
        {
            Assert.That(System.Text.Encoding.ASCII.GetString(bytes, 0, 4), Is.EqualTo("RIFF"));
            Assert.That(System.Text.Encoding.ASCII.GetString(bytes, 8, 4), Is.EqualTo("WAVE"));
            int format = 0, channels = 0, rate = 0, bits = 0, dataBytes = -1;
            for (int offset = 12; offset + 8 <= bytes.Length;)
            {
                string id = System.Text.Encoding.ASCII.GetString(bytes, offset, 4);
                int size = BitConverter.ToInt32(bytes, offset + 4);
                if (id == "fmt ")
                {
                    format = BitConverter.ToInt16(bytes, offset + 8);
                    channels = BitConverter.ToInt16(bytes, offset + 10);
                    rate = BitConverter.ToInt32(bytes, offset + 12);
                    bits = BitConverter.ToInt16(bytes, offset + 22);
                }
                else if (id == "data")
                {
                    dataBytes = size;
                    break;
                }
                offset += 8 + size + (size & 1);
            }
            return (format, channels, rate, bits, dataBytes);
        }
    }
}
