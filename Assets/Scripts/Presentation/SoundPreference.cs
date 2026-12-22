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

        // One-time adoption for a newer setting (Music from Sound). A valid saved choice (0 or 1) is kept. A missing or
        // invalid value takes the source's current state, read with its normal rules, and that state is saved, so later
        // changes to the source cannot affect this setting. The source preference is never written.
        public bool InitializeFrom(SoundPreference source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            if (PlayerPrefs.HasKey(key))
            {
                int saved = PlayerPrefs.GetInt(key, -1);
                if (saved == 0 || saved == 1)
                    return saved == 1;
            }

            bool muted = source.LoadMuted();
            PlayerPrefs.SetInt(key, muted ? 1 : 0);
            PlayerPrefs.Save();
            return muted;
        }
    }
}
