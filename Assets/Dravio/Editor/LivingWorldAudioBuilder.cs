using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Dravio.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Dravio.EditorTools
{
    /// <summary>
    /// Living World audio (spec §1, §2, §5):
    /// - Import rules for Assets/Dravio/Audio/LivingWorld: Music/Ambience/Weather = Streaming + Vorbis 70%,
    ///   SFX = Decompress On Load + ADPCM.
    /// - Dravio > Công cụ > Audio > Create DravioMasterMixer: Master + 5 child groups, exposed Vol_* and Duck_Music.
    /// - Dravio > Công cụ > Audio > Build Living World Audio Bank: Resources/Dravio/SanctuaryAudioBank.asset filled by file name.
    /// A sound designer replaces WAV files under the same names and runs the bank build again.
    /// </summary>
    public sealed class LivingWorldAudioImport : AssetPostprocessor
    {
        public const string Root = "Assets/Dravio/Audio/LivingWorld/";

        void OnPreprocessAudio()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith(Root, StringComparison.Ordinal)) return;
            bool shortSfx = path.StartsWith(Root + "SFX/", StringComparison.Ordinal);
            var ai = (AudioImporter)assetImporter;
            // Do not overwrite the sound designer's serialized settings on each refresh.
            if (!ai.importSettingsMissing) return;
            ai.forceToMono = shortSfx;
            ai.loadInBackground = !shortSfx;
            var s = ai.defaultSampleSettings;
            s.loadType = shortSfx ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.Streaming;
            s.compressionFormat = shortSfx ? AudioCompressionFormat.ADPCM : AudioCompressionFormat.Vorbis;
            s.quality = shortSfx ? 1f : .7f;
            s.preloadAudioData = shortSfx;
            ai.defaultSampleSettings = s;
        }
    }

    public static class LivingWorldAudioBuilder
    {
        public const string MixerPath = "Assets/Dravio/Audio/DravioMasterMixer.mixer";
        public const string BankPath = "Assets/Dravio/Resources/Dravio/SanctuaryAudioBank.asset";
        const string Root = LivingWorldAudioImport.Root;

        [MenuItem("Dravio/Công cụ/Audio/Build Living World Audio Bank")]
        public static void BuildBank()
        {
            placeholders = null;
            Directory.CreateDirectory(Path.GetDirectoryName(BankPath));
            var bank = AssetDatabase.LoadAssetAtPath<SanctuaryAudioBank>(BankPath);
            if (bank == null) { bank = ScriptableObject.CreateInstance<SanctuaryAudioBank>(); AssetDatabase.CreateAsset(bank, BankPath); }
            var missing = new List<string>();

            bank.mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (bank.mixer == null) missing.Add(MixerPath + " (run Dravio > Công cụ > Audio > Create DravioMasterMixer)");

            bank.mainTheme = Clip("Music/" + AdaptiveMusicMix.MainThemeClip);
            bank.stems = new AudioClip[4];
            foreach (var s in AdaptiveMusicMix.All)
            {
                bank.stems[(int)s] = Clip("Music/" + AdaptiveMusicMix.ClipName(s));
                // With one main track the stems are optional.
                if (bank.stems[(int)s] == null && bank.mainTheme == null) missing.Add(AdaptiveMusicMix.ClipName(s));
            }
            bank.ambience = SpatialAmbienceLayout.All.Select(a =>
            {
                var c = Clip("Ambience/" + a.Id);
                if (c == null) missing.Add(a.Id);
                return new SanctuaryAudioBank.Entry { id = a.Id, variants = c != null ? new[] { c } : Array.Empty<AudioClip>(), placeholder = IsPlaceholder(c) };
            }).ToArray();
            bank.sfx = SanctuarySfxCatalog.All.Select(spec =>
            {
                var clips = new List<AudioClip>();
                for (int i = 0; i < Math.Max(1, spec.Variants); i++) { var c = Clip("SFX/" + spec.VariantClipName(i)); if (c != null) clips.Add(c); }
                if (clips.Count == 0) { var single = Clip("SFX/" + spec.Id); if (single != null) clips.Add(single); }
                if (clips.Count == 0) missing.Add(spec.Id);
                return new SanctuaryAudioBank.Entry { id = spec.Id, variants = clips.ToArray(), placeholder = clips.Count == 0 || clips.Any(IsPlaceholder) };
            }).ToArray();
            bank.rainLoop = Clip("Weather/AMB_Weather_Sunshower");
            bank.breezeLoop = Clip("Weather/AMB_Weather_PetalBreeze");
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            Debug.Log("[Dravio] SanctuaryAudioBank built: " + bank.sfx.Count(e => e.variants.Length > 0) + "/24 SFX, " +
                bank.stems.Count(c => c != null) + "/4 stems, " + bank.ambience.Count(e => e.variants.Length > 0) + "/5 ambience." +
                (missing.Count > 0 ? " Missing: " + string.Join(", ", missing) : ""));
            Selection.activeObject = bank;
        }

        static AudioClip Clip(string relative) => AssetDatabase.LoadAssetAtPath<AudioClip>(Root + relative + ".wav");
        /// <summary>Clips listed in LivingWorld/PLACEHOLDERS.txt are procedural stand-ins. Delete a line when the real file lands.</summary>
        static HashSet<string> placeholders;
        static bool IsPlaceholder(AudioClip c)
        {
            if (c == null) return true;
            if (placeholders == null)
            {
                string list = Root + "PLACEHOLDERS.txt";
                placeholders = new HashSet<string>(File.Exists(list) ? File.ReadAllLines(list).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("#")) : Enumerable.Empty<string>(), StringComparer.Ordinal);
            }
            return placeholders.Contains(c.name);
        }

        /// <summary>
        /// Builds the mixer through Unity's internal AudioMixerController (no public API exists for groups).
        /// If a Unity version changes those internals this stops with a clear message and the manual steps.
        /// </summary>
        [MenuItem("Dravio/Công cụ/Audio/Create DravioMasterMixer")]
        public static void CreateMixer()
        {
            if (AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) != null)
            { Debug.Log("[Dravio] " + MixerPath + " already exists; left unchanged."); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(MixerPath));
            try
            {
                var editorAsm = typeof(UnityEditor.Editor).Assembly;
                var controllerType = editorAsm.GetType("UnityEditor.Audio.AudioMixerController", true);
                var create = controllerType.GetMethod("CreateMixerControllerAtPath", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                var mixer = create.Invoke(null, new object[] { MixerPath });
                var master = controllerType.GetProperty("masterGroup").GetValue(mixer);
                var newGroup = controllerType.GetMethod("CreateNewGroup", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                var addChild = controllerType.GetMethod("AddChildToParent", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                var groups = new Dictionary<AudioBus, object> { [AudioBus.Master] = master };
                foreach (var b in DravioAudioBuses.All)
                {
                    if (b == AudioBus.Master) continue;
                    var g = newGroup.Invoke(mixer, new object[] { DravioAudioBuses.GroupName(b), false });
                    addChild.Invoke(mixer, new[] { g, master });
                    groups[b] = g;
                }
                foreach (var kv in groups) Expose(controllerType, mixer, kv.Value, DravioAudioBuses.VolumeParameter(kv.Key));
                // Ducking gets its own exposed fader on Music via a child "Music_Duck" group the stems route through.
                var duck = newGroup.Invoke(mixer, new object[] { DravioAudioBuses.MusicDuckGroup, false });
                addChild.Invoke(mixer, new[] { duck, groups[AudioBus.Music] });
                Expose(controllerType, mixer, duck, DravioAudioBuses.MusicDuckParameter);
                EditorUtility.SetDirty((UnityEngine.Object)mixer);
                AssetDatabase.SaveAssets();
                Debug.Log("[Dravio] Created " + MixerPath + ". Add a Limiter (ceiling -1 dBTP) on Master by hand: Unity has no API for effects. Music stems route through Music_Duck automatically.");
            }
            catch (Exception e)
            {
                Debug.LogError("[Dravio] Could not build the mixer automatically (" + e.GetType().Name + ": " + e.Message + "). Manual steps: " +
                    "Create > Audio Mixer at " + MixerPath + "; add child groups Music, Ambience, SFX_Dragons, SFX_Gameplay, SFX_UI under Master; " +
                    "right-click each group's Volume > Expose and rename to Vol_<GroupName> (Vol_Master too); add Music_Duck under Music " +
                    "and expose its volume as Duck_Music; add a Limiter-style effect on Master with -1 dB ceiling.");
            }
        }

        static void Expose(Type controllerType, object mixer, object group, string name)
        {
            var guid = group.GetType().GetMethod("GetGUIDForVolume").Invoke(group, null);
            var pathType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.Audio.AudioGroupParameterPath", true);
            var path = Activator.CreateInstance(pathType, group, guid);
            controllerType.GetMethod("AddExposedParameter", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Invoke(mixer, new[] { path });
            // The new parameter is last in exposedParameters; rename it.
            var prop = controllerType.GetProperty("exposedParameters");
            var arr = (Array)prop.GetValue(mixer);
            var last = arr.GetValue(arr.Length - 1);
            last.GetType().GetField("name").SetValue(last, name);
            arr.SetValue(last, arr.Length - 1);
            prop.SetValue(mixer, arr);
        }
    }
}
