using System;
using Match3.Core;
using UnityEngine;

namespace Match3.Presentation
{
    [DisallowMultipleComponent]
    public sealed class GameSoundEffects : MonoBehaviour
    {
        public enum SharedCue
        {
            Select, Swap, Rollback, Clear, Cascade1, Cascade2, Cascade3, Cascade4, Create, Button
        }

        private const float SpecialGain = 0.78f;
        private const float SharedGain = 0.65f;

        [SerializeField] private AudioSource specialSource;
        [SerializeField] private AudioSource sharedSource;

        [SerializeField] private AudioClip beam;
        [SerializeField] private AudioClip wisp;
        [SerializeField] private AudioClip nova;
        [SerializeField] private AudioClip spectrumCore;

        [SerializeField] private AudioClip select;
        [SerializeField] private AudioClip swap;
        [SerializeField] private AudioClip rollback;
        [SerializeField] private AudioClip clear;
        [SerializeField] private AudioClip cascade1;
        [SerializeField] private AudioClip cascade2;
        [SerializeField] private AudioClip cascade3;
        [SerializeField] private AudioClip cascade4;
        [SerializeField] private AudioClip create;
        [SerializeField] private AudioClip button;
        [SerializeField] private AudioClip victory;
        [SerializeField] private AudioClip defeat;

        private SoundPreference preference;
        // Test fixtures can observe commands without an audio device. A null clip means stop.
        private Action<AudioSource, AudioClip> playbackOverride = null;
        private bool ownsListener;
        private float previousListenerVolume;

        public bool IsMuted { get; private set; }
        // Temporary and never saved: set while a skipped Victory Celebration finishes, so its sounds stop and later
        // requests are dropped. The saved mute, IsMuted and the AudioListener volume are untouched.
        public bool IsSuppressed { get; private set; }

        private void OnEnable()
        {
            ValidateConfiguration();
            ConfigureSource(specialSource, SpecialGain);
            ConfigureSource(sharedSource, SharedGain);
            preference ??= new SoundPreference();

            previousListenerVolume = AudioListener.volume;
            IsMuted = preference.LoadMuted();
            if (IsMuted)
                AudioListener.volume = 0f;

            ownsListener = true;
        }

        private void OnDisable()
        {
            if (!ownsListener)
                return;

            ownsListener = false;
            try
            {
                StopBoth();
            }
            finally
            {
                AudioListener.volume = previousListenerVolume;
            }
        }

        public void RequestSpecial(TileType type)
        {
            if (!ownsListener || IsMuted || IsSuppressed)
                return;

            AudioClip clip = type switch
            {
                TileType.HorizontalRocket or TileType.VerticalRocket => beam,
                TileType.Propeller => wisp,
                TileType.TNT => nova,
                TileType.LightBall => spectrumCore,
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Expected a special tile.")
            };
            ApplyPlayback(specialSource, clip);
        }

        public void Request(SharedCue cue)
        {
            if (!ownsListener || IsMuted || IsSuppressed)
                return;

            AudioClip clip = cue switch
            {
                SharedCue.Select => select,
                SharedCue.Swap => swap,
                SharedCue.Rollback => rollback,
                SharedCue.Clear => clear,
                SharedCue.Cascade1 => cascade1,
                SharedCue.Cascade2 => cascade2,
                SharedCue.Cascade3 => cascade3,
                SharedCue.Cascade4 => cascade4,
                SharedCue.Create => create,
                SharedCue.Button => button,
                _ => throw new ArgumentOutOfRangeException(nameof(cue), cue, "Unknown shared sound cue.")
            };
            ApplyPlayback(sharedSource, clip);
        }

        public void PresentOutcome(bool won)
        {
            ReplaceSessionPlayback(won ? victory : defeat);
        }

        // Called by the flow only after it accepts a navigation or session replacement.
        public void PlayAcceptedNavigation()
        {
            ReplaceSessionPlayback(button);
        }

        public void SetMuted(bool muted)
        {
            if (!ownsListener || IsMuted == muted)
                return;

            preference.SaveMuted(muted);
            IsMuted = muted;
            AudioListener.volume = muted ? 0f : previousListenerVolume;
            if (muted)
                StopBoth();
        }

        public void SetSuppressed(bool suppressed)
        {
            if (IsSuppressed == suppressed)
                return;

            IsSuppressed = suppressed;
            if (suppressed && ownsListener)
                StopBoth();
        }

        private void ReplaceSessionPlayback(AudioClip clip)
        {
            if (!ownsListener || IsMuted || IsSuppressed)
                return;

            StopBoth();
            ApplyPlayback(sharedSource, clip);
        }

        private void StopBoth()
        {
            ApplyPlayback(specialSource, null);
            ApplyPlayback(sharedSource, null);
        }

        private void ApplyPlayback(AudioSource source, AudioClip clip)
        {
            if (source == null)
                return;

            if (playbackOverride != null)
            {
                playbackOverride(source, clip);
                return;
            }

            source.Stop();
            source.clip = clip;
            if (clip != null)
                source.Play();
        }

        private void ValidateConfiguration()
        {
            if (specialSource == null || sharedSource == null || specialSource == sharedSource)
                throw new InvalidOperationException("Assign distinct Special and Shared audio sources.");

            if (specialSource.clip != null || sharedSource.clip != null)
                throw new InvalidOperationException("Sound effect sources must start with empty clips.");

            if (beam == null || wisp == null || nova == null || spectrumCore == null ||
                select == null || swap == null || rollback == null || clear == null ||
                cascade1 == null || cascade2 == null || cascade3 == null || cascade4 == null ||
                create == null || button == null || victory == null || defeat == null)
                throw new InvalidOperationException("Assign all sixteen sound effect clips.");
        }

        private static void ConfigureSource(AudioSource source, float volume)
        {
            source.volume = volume;
            source.pitch = 1f;
            source.spatialBlend = 0f;
            source.spatialize = false;
            source.playOnAwake = false;
            source.loop = false;
        }
    }
}
