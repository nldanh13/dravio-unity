using System;
using UnityEngine;
using UnityEngine.Audio;

namespace Dravio.Audio
{
    /// <summary>
    /// SanctuaryAudioBank.asset (spec §2.2): every clip of the Living World audio by id. Built by
    /// Dravio > Công cụ > Audio > Build Living World Audio Bank, which fills it from Assets/Dravio/Audio/** by file name, so a
    /// sound designer only replaces WAV files with the same names.
    /// </summary>
    [CreateAssetMenu(menuName = "Dravio/Sanctuary Audio Bank", fileName = "SanctuaryAudioBank")]
    public sealed class SanctuaryAudioBank : ScriptableObject
    {
        public const string ResourcePath = "Dravio/SanctuaryAudioBank";

        [Serializable]
        public sealed class Entry
        {
            public string id;
            public AudioClip[] variants = Array.Empty<AudioClip>();
            [Tooltip("True while the clip is a procedural placeholder, not the sound designer's final file.")]
            public bool placeholder = true;
        }

        public AudioMixer mixer;
        [Tooltip("Stem_Meadow, Stem_AquaticAbyss, Stem_SkyAstral, Stem_RuinedPlateau (same length, same tempo).")]
        public AudioClip[] stems = new AudioClip[4];
        [Tooltip("Music/Music_Main.wav: one background track. When set, it plays alone and the stems are ignored.")]
        public AudioClip mainTheme;
        public Entry[] ambience = Array.Empty<Entry>();
        public Entry[] sfx = Array.Empty<Entry>();
        [Tooltip("Weather beds on the Ambience bus.")]
        public AudioClip rainLoop, breezeLoop;

        public Entry FindSfx(string id) => Find(sfx, id);
        public AudioClip Ambience(string id)
        {
            var e = Find(ambience, id);
            return e != null && e.variants != null && e.variants.Length > 0 ? e.variants[0] : null;
        }
        public AudioClip Stem(MusicStem s) => stems != null && (int)s < stems.Length ? stems[(int)s] : null;

        static Entry Find(Entry[] list, string id)
        {
            if (list == null || id == null) return null;
            foreach (var e in list) if (e != null && e.id == id) return e;
            return null;
        }

        public static SanctuaryAudioBank Load() => Resources.Load<SanctuaryAudioBank>(ResourcePath);
    }
}
