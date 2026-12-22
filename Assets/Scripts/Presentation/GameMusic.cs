using System;
using UnityEngine;

namespace Match3.Presentation
{
    // Background music: one looping 2D source on the scene's audio owner. It plays through Main Menu and gameplay
    // because the game is one scene; nothing in the flow restarts it. Its setting is independent of Sound.
    [DisallowMultipleComponent]
    public sealed class GameMusic : MonoBehaviour
    {
        public const string MusicKey = "Match3.MusicMuted.v1";
        private const float MusicGain = 0.35f;
        // 0 is Unity's highest priority, so the voice limit never drops the music in favour of an effect.
        private const int MusicPriority = 0;

        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioClip music;

        // Test fixtures can observe commands without an audio device: "play", "pause" or "unpause".
        private Action<string> playbackOverride = null;
        private SoundPreference preference;
        // Set only after a valid configuration while enabled; without it nothing can initialize or play.
        private bool ready;
        private bool hasPlayed;

        public bool IsInitialized { get; private set; }
        public bool IsMuted { get; private set; }

        private void OnEnable()
        {
            ValidateConfiguration();
            ConfigureSource();
            ready = true;
            if (IsInitialized && !IsMuted)
                ApplyPlayback();
        }

        // Production reads the real settings here, before any music can play. Tests call Initialize earlier
        // (from sceneLoaded, which runs before Start) with isolated preferences.
        private void Start()
        {
            if (ready && !IsInitialized)
                Initialize();
        }

        private void OnDisable()
        {
            if (!ready)
                return;

            ready = false;
            if (hasPlayed && !IsMuted)
                Command("pause");
        }

        public void Initialize(SoundPreference musicPreference = null, SoundPreference soundPreference = null)
        {
            if (IsInitialized)
                throw new InvalidOperationException("Game music is already initialized.");
            if (!ready)
                throw new InvalidOperationException("Enable a configured game music component before initializing it.");

            preference = musicPreference ?? new SoundPreference(MusicKey);
            IsMuted = preference.InitializeFrom(soundPreference ?? new SoundPreference());
            IsInitialized = true;
            ApplyPlayback();
        }

        public void SetMuted(bool muted)
        {
            if (!ready || !IsInitialized || IsMuted == muted)
                return;

            preference.SaveMuted(muted);
            IsMuted = muted;
            ApplyPlayback();
        }

        // Muting pauses only the music source; unmuting resumes where it paused, or starts the first playback.
        private void ApplyPlayback()
        {
            if (IsMuted)
            {
                if (hasPlayed)
                    Command("pause");
                return;
            }

            Command(hasPlayed ? "unpause" : "play");
            hasPlayed = true;
        }

        private void Command(string command)
        {
            if (playbackOverride != null)
            {
                playbackOverride(command);
                return;
            }

            switch (command)
            {
                case "play": musicSource.Play(); break;
                case "pause": musicSource.Pause(); break;
                // A source that Unity stopped (for example after its object was deactivated) restarts.
                case "unpause":
                    musicSource.UnPause();
                    if (!musicSource.isPlaying)
                        musicSource.Play();
                    break;
            }
        }

        private void ValidateConfiguration()
        {
            if (musicSource == null || music == null)
                throw new InvalidOperationException("Assign the music source and clip.");
            if (musicSource.clip != null && musicSource.clip != music)
                throw new InvalidOperationException("The music source must not hold another clip.");
        }

        private void ConfigureSource()
        {
            musicSource.volume = MusicGain;
            musicSource.priority = MusicPriority;
            musicSource.pitch = 1f;
            musicSource.spatialBlend = 0f;
            musicSource.spatialize = false;
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            if (musicSource.clip != music)
                musicSource.clip = music;
        }
    }
}
