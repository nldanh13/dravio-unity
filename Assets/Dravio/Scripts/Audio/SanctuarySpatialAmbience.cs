using UnityEngine;

namespace Dravio.Audio
{
    /// <summary>
    /// Spec §2.1: five looping 3D ambience sources on diorama landmarks (Spatial Blend 0.85, logarithmic roll-off,
    /// 6–32 m). Landmarks are found by name; the diorama may be built after this starts, so it keeps looking
    /// every two seconds until all five are placed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SanctuarySpatialAmbience : MonoBehaviour
    {
        public SanctuaryAudioBank bank;
        [Range(0f, 1f)] public float level = .75f;
        readonly AudioSource[] sources = new AudioSource[SpatialAmbienceLayout.All.Length];
        float nextSearch;
        int placed;

        void Start() { if (bank == null) bank = SanctuaryAudioBank.Load(); }

        void Update()
        {
            if (bank == null) return;
            if (placed < sources.Length && Time.unscaledTime >= nextSearch)
            {
                nextSearch = Time.unscaledTime + 2f;
                for (int i = 0; i < sources.Length; i++) if (sources[i] == null) TryPlace(i);
            }
            float gain = level * DravioAudioMixerBridge.GainOf(AudioBus.Ambience);
            foreach (var s in sources) if (s != null) s.volume = gain;
        }

        /// <summary>Theme packs: per-ambience clip override (null = the bank's clip). Set by SanctuaryThemeController.</summary>
        public static System.Func<string, AudioClip> ClipOverride;

        /// <summary>Re-reads the clip of every placed ambience (after a theme change), keeping its position and volume.</summary>
        public void RefreshClips()
        {
            if (bank == null) return;
            for (int i = 0; i < sources.Length; i++)
            {
                var src = sources[i];
                if (src == null) continue;
                var id = SpatialAmbienceLayout.All[i].Id;
                var clip = ClipOverride?.Invoke(id) ?? bank.Ambience(id);
                if (clip == null || clip == src.clip) continue;
                src.clip = clip; src.Play();
            }
        }

        void TryPlace(int i)
        {
            var spec = SpatialAmbienceLayout.All[i];
            var clip = ClipOverride?.Invoke(spec.Id) ?? bank.Ambience(spec.Id);
            var landmark = GameObject.Find(spec.Landmark);
            if (clip == null || landmark == null) return;
            var go = new GameObject(spec.Id) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(landmark.transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip; src.loop = true; src.playOnAwake = false;
            src.spatialBlend = SpatialAmbienceLayout.SpatialBlend;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = SpatialAmbienceLayout.MinDistance; src.maxDistance = SpatialAmbienceLayout.MaxDistance;
            src.dopplerLevel = 0f; src.priority = 128; src.volume = 0f;
            src.outputAudioMixerGroup = DravioAudioMixerBridge.GroupOf(AudioBus.Ambience);
            src.Play();
            if (clip.samples > 0) src.timeSamples = (int)((uint)spec.Id.GetHashCode() % (uint)clip.samples);
            sources[i] = src;
            placed++;
        }

        void OnDisable()
        {
            for (int i = 0; i < sources.Length; i++) { if (sources[i] != null) Destroy(sources[i].gameObject); sources[i] = null; }
            placed = 0;
        }
    }
}
