using System.Collections.Generic;
using Dravio.Domain.Core;
using Dravio.Platform;
using Dravio.Platform.Unity;
using UnityEngine;

namespace Dravio.Audio
{
    /// <summary>
    /// Plays the 24 sanctuary SFX (spec §2.2). Listens to the accepted Domain events of the running session
    /// (read only) and exposes <see cref="Play(string)"/> for UI actions that have no Domain event (plot tap,
    /// harvest, skills, buttons). A small voice pool keeps the total under the 16 real voices of AudioManager.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SanctuaryAudio : MonoBehaviour
    {
        public const int OneShotVoices = 6;
        public SanctuaryAudioBank bank;
        [Tooltip("Optional: dragon positions for 3D dragon sounds.")]
        public LivingSanctuaryPresentation sanctuary;
        [Range(0f, 1f)] public float dragonSpatialBlend = .6f;

        public static SanctuaryAudio Instance { get; private set; }

        readonly List<AudioSource> voices = new List<AudioSource>();
        readonly SfxVariationPicker picker = new SfxVariationPicker();
        readonly List<AudioCue> cues = new List<AudioCue>();
        readonly List<KeyValuePair<string, Vector3>> anchors = new List<KeyValuePair<string, Vector3>>();
        readonly HashSet<string> missingWarned = new HashSet<string>();
        GameSession session;
        DravioSessionHost host;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            if (bank == null) bank = SanctuaryAudioBank.Load();
            for (int i = 0; i < OneShotVoices; i++)
            {
                var go = new GameObject("SFX voice " + i) { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false; s.loop = false; s.priority = 96; s.dopplerLevel = 0f;
                s.rolloffMode = AudioRolloffMode.Logarithmic; s.minDistance = 6f; s.maxDistance = 40f;
                voices.Add(s);
            }
        }

        void OnDestroy()
        {
            if (session != null) session.DomainEvents -= OnEvents;
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (session != null) return;
            if (host == null) host = FindAnyObjectByType<DravioSessionHost>();
            if (host != null && host.Session != null) { session = host.Session; session.DomainEvents += OnEvents; }
            if (sanctuary == null) sanctuary = FindAnyObjectByType<LivingSanctuaryPresentation>();
        }

        void OnEvents(IReadOnlyList<DomainEvent> events)
        {
            LivingWorldAudioCues.FromEvents(events, cues);
            foreach (var c in cues)
            {
                if (c.DragonUid != null && TryDragonPosition(c.DragonUid, out var p)) PlayAt(c.SfxId, p);
                else Play(c.SfxId);
            }
        }

        public bool TryDragonPosition(string uid, out Vector3 position)
        {
            position = default;
            if (sanctuary == null || uid == null) return false;
            sanctuary.ResidentAnchors(anchors);
            foreach (var a in anchors) if (a.Key == uid) { position = a.Value; return true; }
            return false;
        }

        /// <summary>2D sound (UI, world-wide moments).</summary>
        public bool Play(string sfxId) => Emit(sfxId, null);

        /// <summary>Sound placed at a world position (dragon, plot).</summary>
        public bool PlayAt(string sfxId, Vector3 world) => Emit(sfxId, world);

        public static bool Fire(string sfxId) => Instance != null && Instance.Play(sfxId);
        public static bool FireAt(string sfxId, Vector3 world) => Instance != null && Instance.PlayAt(sfxId, world);

        bool Emit(string sfxId, Vector3? world)
        {
            var spec = SanctuarySfxCatalog.Find(sfxId);
            if (spec == null) return false;
            if (spec.Ducks) DravioAudioMixerBridge.Instance?.Duck();
            var entry = bank != null ? bank.FindSfx(sfxId) : null;
            int count = 0;
            if (entry?.variants != null) foreach (var v in entry.variants) if (v != null) count++;
            if (count == 0)
            {
                if (missingWarned.Add(sfxId)) Debug.LogWarning("[Dravio] No clip for " + sfxId + " in SanctuaryAudioBank.");
                return false;
            }
            if (!picker.TryPick(spec, count, Time.unscaledTimeAsDouble, out int variant, out float pitch)) return false;
            AudioClip clip = null;
            foreach (var v in entry.variants) { if (v == null) continue; if (variant-- == 0) { clip = v; break; } }
            AudioSource free = null;
            foreach (var s in voices) if (s != null && !s.isPlaying) { free = s; break; }
            if (free == null) return false; // budget reached: drop rather than cut a sound
            free.outputAudioMixerGroup = DravioAudioMixerBridge.GroupOf(spec.Bus);
            free.spatialBlend = world.HasValue && spec.Bus != AudioBus.SfxUi ? dragonSpatialBlend : 0f;
            if (world.HasValue) free.transform.position = world.Value;
            free.clip = clip;
            free.pitch = pitch;
            free.volume = DravioAudioMixerBridge.GainOf(spec.Bus);
            free.Play();
            return true;
        }
    }
}
