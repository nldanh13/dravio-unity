using UnityEngine;

namespace Dravio.Audio
{
    /// <summary>
    /// Spec §1.2: four phase-locked stems started together with AudioSource.PlayScheduled on the DSP clock, then
    /// only their volumes move (1.8 s crossfade) with the diorama camera's look-at target, plus 4–6 s breaths
    /// after each phrase. Stems never restart, so a pan can never knock them off the beat.
    /// One-track mode: when the bank has Music/Music_Main.wav, only that track plays at a steady level, with a 3 s rest between play-throughs.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AdaptiveSanctuaryMusic : MonoBehaviour
    {
        public SanctuaryAudioBank bank;
        public IslandCamera islandCamera;
        [Tooltip("Fallback look-at when the diorama camera is not active: main camera ray onto y = 0.")]
        public Camera viewCamera;
        [Range(0f, 1f)] public float musicLevel = .7f;
        public bool breaths = true;

        readonly AudioSource[] sources = new AudioSource[4];
        readonly StemCrossfader fader = new StemCrossfader();
        readonly MusicBreathSchedule breath = new MusicBreathSchedule();
        AudioSource main;
        AudioClip pending, startClip;
        float switchAt, switchSeconds = 1f, fadeInSeconds = 2f;
        bool stemsStopped;
        double firstDsp = -1;
        double startDsp = -1;
        bool started, snapped;

        public MusicStem Dominant { get; private set; }
        public float StemVolume(MusicStem s) => fader[s];

        void Start()
        {
            if (bank == null) bank = SanctuaryAudioBank.Load();
            if (bank == null) { Debug.LogWarning("[Dravio] AdaptiveSanctuaryMusic: no SanctuaryAudioBank."); enabled = false; return; }
            var theme = startClip != null ? startClip : bank.mainTheme;
            if (theme != null)
            {
                // One-track mode: a single theme at a steady level (a theme pack's ThemeMusic wins over the bank's).
                EnsureMain();
                main.clip = theme;
                startDsp = firstDsp = AudioSettings.dspTime + .5;
                main.PlayScheduled(startDsp);
                stemsStopped = true;
                started = true;
                return;
            }
            int ready = 0;
            foreach (var s in AdaptiveMusicMix.All)
            {
                var clip = bank.Stem(s);
                var go = new GameObject(AdaptiveMusicMix.ClipName(s)) { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false; src.loop = true; src.spatialBlend = 0f; src.priority = 0; src.volume = 0f;
                src.clip = clip;
                src.outputAudioMixerGroup = DravioAudioMixerBridge.GroupOf(AudioBus.Music);
                sources[(int)s] = src;
                if (clip != null) ready++;
            }
            if (ready == 0) { Debug.LogWarning("[Dravio] AdaptiveSanctuaryMusic: stems missing in the bank."); return; }
            // Streaming stems need a moment to buffer; schedule all four on the same DSP sample.
            startDsp = AudioSettings.dspTime + .5;
            foreach (var src in sources) if (src != null && src.clip != null) src.PlayScheduled(startDsp);
            started = true;
        }

        void EnsureMain()
        {
            if (main != null) return;
            var go = new GameObject(AdaptiveMusicMix.MainThemeClip) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            main = go.AddComponent<AudioSource>();
            main.playOnAwake = false; main.loop = false; main.spatialBlend = 0f; main.priority = 0; main.volume = 0f;
            main.outputAudioMixerGroup = DravioAudioMixerBridge.GroupOf(AudioBus.Music);
        }

        /// <summary>The one-track theme playing now (null in four-stem mode).</summary>
        public AudioClip CurrentTheme => main != null ? (pending != null ? pending : main.clip) : startClip;

        /// <summary>
        /// Theme packs: switch to <paramref name="clip"/> as the one background track. Before Start it simply becomes the
        /// first track; while playing, the old music (track or stems) fades out over <paramref name="fadeSeconds"/>,
        /// then the new track fades in over the same time.
        /// </summary>
        public void SetMainTheme(AudioClip clip, float fadeSeconds = 1f)
        {
            if (clip == null || clip == CurrentTheme) return;
            if (!started) { startClip = clip; return; }
            EnsureMain();
            pending = clip;
            switchSeconds = Mathf.Max(.05f, fadeSeconds);
            switchAt = Time.unscaledTime;
        }

        /// <summary>1 → 0 while a switch fades the old music out; swaps the clip when it reaches 0.</summary>
        float SwitchGain()
        {
            if (pending == null) return 1f;
            float k = 1f - (Time.unscaledTime - switchAt) / switchSeconds;
            if (k > 0f) return k;
            if (!stemsStopped) { foreach (var src in sources) if (src != null) src.Stop(); stemsStopped = true; }
            main.Stop();
            main.clip = pending; pending = null;
            fadeInSeconds = switchSeconds;
            startDsp = firstDsp = AudioSettings.dspTime + .1;
            main.PlayScheduled(startDsp);
            return 0f;
        }

        bool TryLookAt(out float x, out float z)
        {
            x = z = 0f;
            if (islandCamera == null) islandCamera = FindAnyObjectByType<IslandCamera>();
            if (islandCamera != null && islandCamera.TryLookTarget(out var t)) { x = t.x; z = t.z; return true; }
            var cam = viewCamera != null ? viewCamera : Camera.main;
            if (cam == null) return false;
            var ray = cam.ViewportPointToRay(new Vector3(.5f, .5f, 0f));
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float d)) return false;
            var p = ray.GetPoint(d); x = p.x; z = p.z; return true;
        }

        void Update()
        {
            if (!started) return;
            float switchGain = SwitchGain();
            if (main != null && stemsStopped)
            {
                // Short fade-in on start (2 s, or the switch time after a theme change), then a steady level on the Music bus.
                double now = AudioSettings.dspTime;
                float fadeIn = Mathf.Clamp01((float)(now - firstDsp) / fadeInSeconds);
                main.volume = switchGain * fadeIn * musicLevel * DravioAudioMixerBridge.GainOf(AudioBus.Music);
                if (main.clip == null) return;
                // Play-through, 3 s rest, play again: scheduled on the DSP clock half a second ahead.
                double next = AdaptiveMusicMix.NextMainThemeStart(startDsp, main.clip.samples / (double)main.clip.frequency);
                if (now >= next - .5) { startDsp = next; main.PlayScheduled(next); }
                return;
            }
            TryLookAt(out float x, out float z);
            if (!snapped) { fader.Snap(x, z); snapped = true; }
            else fader.Step(x, z, Time.unscaledDeltaTime);
            Dominant = AdaptiveMusicMix.Dominant(x, z);
            double since = AudioSettings.dspTime - startDsp;
            float b = breaths ? breath.Level(since) : 1f;
            float gain = musicLevel * DravioAudioMixerBridge.GainOf(AudioBus.Music);
            foreach (var s in AdaptiveMusicMix.All)
            {
                var src = sources[(int)s];
                if (src == null) continue;
                src.volume = fader[s] * b * gain * switchGain;
            }
        }
    }
}
