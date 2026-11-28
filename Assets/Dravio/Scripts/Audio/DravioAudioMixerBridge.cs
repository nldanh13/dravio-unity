using UnityEngine;
using UnityEngine.Audio;

namespace Dravio.Audio
{
    /// <summary>
    /// Connects DravioMasterMixer.mixer to the game (spec §1.1). Player volumes are kept per bus in PlayerPrefs
    /// and written to the exposed "Vol_*" parameters; music ducking writes "Duck_Music".
    ///
    /// Without a mixer asset (or when a parameter is not exposed yet) every bus still works: sources ask
    /// <see cref="Gain"/> and scale their own volume, so the game is never silent because of a missing asset.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DravioAudioMixerBridge : MonoBehaviour
    {
        public AudioMixer mixer;
        readonly float[] volume = { 1f, .8f, .8f, 1f, 1f, .9f };
        readonly AudioMixerGroup[] groups = new AudioMixerGroup[6];
        readonly bool[] exposed = new bool[6];
        bool duckExposed, bound;
        readonly MusicDucker ducker = new MusicDucker();

        public static DravioAudioMixerBridge Instance { get; private set; }

        static string PrefKey(AudioBus b) => "dravio.audio." + DravioAudioBuses.GroupName(b);

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            foreach (var b in DravioAudioBuses.All) volume[(int)b] = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKey(b), volume[(int)b]));
        }

        /// <summary>Assign the mixer after AddComponent (bootstrap) and bind its groups.</summary>
        public void SetMixer(AudioMixer m) { mixer = m; bound = false; EnsureBound(); }

        void EnsureBound() { if (!bound) { bound = true; Bind(); } }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Bind()
        {
            if (mixer == null) return;
            foreach (var b in DravioAudioBuses.All)
            {
                var found = mixer.FindMatchingGroups(DravioAudioBuses.GroupName(b));
                AudioMixerGroup exact = null;
                if (found != null) foreach (var g in found) if (g != null && g.name == DravioAudioBuses.GroupName(b)) exact = g;
                groups[(int)b] = exact;
                exposed[(int)b] = mixer.GetFloat(DravioAudioBuses.VolumeParameter(b), out _);
                Apply(b);
            }
            // Stems route through the Music_Duck child (it carries Duck_Music) so ducking and the player's Music fader stack.
            var duck = mixer.FindMatchingGroups("Music/" + DravioAudioBuses.MusicDuckGroup);
            if (duck != null) foreach (var g in duck) if (g != null && g.name == DravioAudioBuses.MusicDuckGroup) groups[(int)AudioBus.Music] = g;
            duckExposed = mixer.GetFloat(DravioAudioBuses.MusicDuckParameter, out _);
            if (!duckExposed) Debug.LogWarning("[Dravio] Mixer parameter Duck_Music is not exposed; music ducking uses source volume instead.");
        }

        public AudioMixerGroup Group(AudioBus b) { EnsureBound(); return groups[(int)b]; }

        public float Volume(AudioBus b) => volume[(int)b];

        public void SetVolume(AudioBus b, float linear)
        {
            volume[(int)b] = Mathf.Clamp01(linear);
            PlayerPrefs.SetFloat(PrefKey(b), volume[(int)b]);
            Apply(b);
        }

        void Apply(AudioBus b)
        {
            if (mixer != null && exposed[(int)b]) mixer.SetFloat(DravioAudioBuses.VolumeParameter(b), DravioAudioBuses.LinearToDb(volume[(int)b]));
        }

        /// <summary>Linear gain a source on this bus must apply itself (1 when the mixer already does it).</summary>
        public float Gain(AudioBus b)
        {
            EnsureBound();
            float g = 1f;
            if (!(mixer != null && exposed[(int)AudioBus.Master] && groups[(int)b] != null)) g *= volume[(int)AudioBus.Master];
            if (b != AudioBus.Master && !(mixer != null && exposed[(int)b] && groups[(int)b] != null)) g *= volume[(int)b];
            if (b == AudioBus.Music && !(duckExposed && groups[(int)b] != null)) g *= DravioAudioBuses.DbToLinear(ducker.CurrentDb);
            return g;
        }

        /// <summary>Big moment (hatch, veil, level up): music −3 dB for 1.5 s.</summary>
        public void Duck(float holdSeconds = MusicDucker.HoldSeconds) => ducker.Trigger(holdSeconds);

        void Update()
        {
            EnsureBound();
            float db = ducker.Step(Time.unscaledDeltaTime);
            if (mixer != null && duckExposed) mixer.SetFloat(DravioAudioBuses.MusicDuckParameter, db);
        }

        public static float GainOf(AudioBus b) => Instance != null ? Instance.Gain(b) : 1f;
        public static AudioMixerGroup GroupOf(AudioBus b) => Instance != null ? Instance.Group(b) : null;
    }
}
