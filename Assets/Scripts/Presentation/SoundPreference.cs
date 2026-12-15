using System;
using UnityEngine;

namespace Match3.Presentation
{
    public sealed class SoundPreference
    {
        public const string DefaultKey = "Match3.SoundMuted.v1";

        private readonly string key;

        public SoundPreference(string key = DefaultKey)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("Assign a nonempty sound preference key.", nameof(key));

            this.key = key;
        }

        public bool LoadMuted()
        {
            return PlayerPrefs.GetInt(key, 0) == 1;
        }

        public void SaveMuted(bool muted)
        {
            if (LoadMuted() == muted)
                return;

            PlayerPrefs.SetInt(key, muted ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
