using Dravio.Audio;
using Dravio.Platform.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio.LivingWorld
{
    /// <summary>
    /// Adds the Living World layer (mixer bridge, adaptive music, 3D ambience, SFX, weather, dragon cues) to any
    /// scene that runs a Dravio session, so no existing scene file has to be edited. A scene that already has a
    /// <see cref="SanctuaryAudio"/> keeps its own authored setup. Turn off with the "dravio.livingworld.off" PlayerPref.
    /// </summary>
    public static class LivingWorldBootstrap
    {
        public const string OffPref = "dravio.livingworld.off";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
            if (Ensure() == null && PlayerPrefs.GetInt(OffPref, 0) != 1)
                new GameObject("Living World probe") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Probe>();
        }

        static void OnLoaded(Scene s, LoadSceneMode m) => Ensure();

        /// <summary>The session host is often created by a scene builder after load: look again for a while.</summary>
        sealed class Probe : MonoBehaviour
        {
            float until, next;
            void Start() { until = Time.unscaledTime + 30f; }
            void Update()
            {
                if (Time.unscaledTime < next) return;
                next = Time.unscaledTime + 1f;
                if (Object.FindAnyObjectByType<SanctuaryAudio>() != null || Ensure() != null || Time.unscaledTime > until) Destroy(gameObject);
            }
        }

        public static GameObject Ensure()
        {
            if (PlayerPrefs.GetInt(OffPref, 0) == 1) return null;
            if (Object.FindAnyObjectByType<SanctuaryAudio>() != null) return null;
            if (Object.FindAnyObjectByType<DravioSessionHost>() == null) return null;
            var bank = SanctuaryAudioBank.Load();
            var go = new GameObject("Dravio Living World");
            go.AddComponent<DravioAudioMixerBridge>().SetMixer(bank != null ? bank.mixer : null);
            var sfx = go.AddComponent<SanctuaryAudio>(); sfx.bank = bank;
            go.AddComponent<AdaptiveSanctuaryMusic>().bank = bank;
            go.AddComponent<SanctuarySpatialAmbience>().bank = bank;
            if (Object.FindAnyObjectByType<IslandCamera>() != null) go.AddComponent<DioramaAudioListener>();
            go.AddComponent<SanctuaryWeatherController>().bank = bank;
            go.AddComponent<DragonLifeCues>();
            if (bank == null) Debug.LogWarning("[Dravio] Living World: Resources/" + SanctuaryAudioBank.ResourcePath +
                " not found. Run Dravio > Công cụ > Audio > Build Living World Audio Bank. Weather and dragon cues still run.");
            return go;
        }
    }
}
