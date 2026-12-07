using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dravio.Audio;
using Dravio.Themes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Dravio.EditorTools
{
    /// <summary>
    /// Docs/DRAVIO_THEME_PACK_GUIDE.md:
    /// - Dravio > Themes > Create or Refresh Ancient Meadow Theme: captures the look of the built 3D game scene as it is
    ///   (sun, ambient light, global Volume, the shared water / ruins / grass materials, UI tokens, music, the prefab of every
    ///   asset key) into Assets/Dravio/Art/Themes/Theme_AncientMeadow.asset, registers it in the theme catalog and puts a
    ///   SanctuaryThemeController on 00_Systems. Applying the captured theme therefore changes nothing on screen.
    /// - Dravio > Themes > Validate Active Theme Pack: logs every missing asset key and null reference.
    /// </summary>
    public static class SanctuaryThemePackBuilder
    {
        public const string ThemeFolder = "Assets/Dravio/Art/Themes";
        public const string DefaultThemePath = ThemeFolder + "/Theme_AncientMeadow.asset";
        public const string CatalogPath = "Assets/Dravio/Resources/" + SanctuaryThemeCatalog.ResourcePath + ".asset";
        const string Music = "Assets/Dravio/Audio/LivingWorld/Music/";

        /// <summary>Shared material (by name) → theme slot. Only the first material found per slot is bound.</summary>
        static readonly (string material, ThemeSurfaceSlot slot, string property)[] SurfaceMaterials =
        {
            ("Greybox_WaterOpaque", ThemeSurfaceSlot.WaterShallow, "_BaseColor"),
            ("Greybox_Abyss", ThemeSurfaceSlot.WaterDeep, "_BaseColor"),
            ("Greybox_Slate", ThemeSurfaceSlot.RuinsBase, "_BaseColor"),
            ("Greybox_CliffWarm", ThemeSurfaceSlot.RuinsTop, "_BaseColor"),
            ("Greybox_Grass", ThemeSurfaceSlot.MeadowShadowTint, "_ShadowColor"),
            ("Greybox_Grass", ThemeSurfaceSlot.GrassAlbedo, "_BaseMap"),
        };

        [MenuItem("Dravio/Themes/Create or Refresh Ancient Meadow Theme", priority = 50)]
        public static void CreateOrRefreshDefault()
        {
            if (!EnsureGameScene()) return;
            Directory.CreateDirectory(ThemeFolder);
            var pack = AssetDatabase.LoadAssetAtPath<SanctuaryThemePack>(DefaultThemePath);
            bool created = pack == null;
            if (created) { pack = ScriptableObject.CreateInstance<SanctuaryThemePack>(); AssetDatabase.CreateAsset(pack, DefaultThemePath); }
            Undo.RecordObject(pack, "Refresh theme");
            var log = new List<string>();
            pack.ThemeId = ThemeSelection.DefaultThemeId;
            pack.DisplayNameKey = "theme.ancient_meadow";
            pack.BaseTheme = null;
            pack.OverrideSurfaceColors = pack.OverrideLighting = pack.OverrideUiPalette = true;
            CaptureLighting(pack, log);
            CaptureSurfaces(pack, log);
            CaptureUi(pack);
            pack.ThemeMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(Music + AdaptiveMusicMix.MainThemeClip + ".wav")
                ?? AssetDatabase.LoadAssetAtPath<AudioClip>(Music + "Stem_Meadow.wav");
            log.Add("music: " + (pack.ThemeMusic != null ? pack.ThemeMusic.name : "none"));
            CapturePrefabs(pack, log);
            EditorUtility.SetDirty(pack);
            Register(pack);
            AttachController();
            AssetDatabase.SaveAssets();
            Debug.Log("[Dravio] " + (created ? "Created " : "Refreshed ") + DefaultThemePath + "\n" + string.Join("\n", log));
            Selection.activeObject = pack;
        }

        [MenuItem("Dravio/Themes/Validate Active Theme Pack", priority = 51)]
        public static void ValidateActive()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SanctuaryThemeCatalog>(CatalogPath);
            if (catalog == null) { Debug.LogError("[Dravio] No theme catalog at " + CatalogPath + ". Run Dravio > Themes > Create or Refresh Ancient Meadow Theme."); return; }
            string id = ThemeSelection.Resolve(EditorPrefsActiveId(), catalog.Ids);
            var pack = catalog.Find(id);
            if (pack == null) { Debug.LogError("[Dravio] Theme catalog has no pack for '" + id + "'."); return; }
            var problems = Validate(pack);
            if (problems.Count == 0) Debug.Log("[Dravio] Theme '" + pack.ThemeId + "' is complete: " + ThemeKeys.All.Count + " asset keys resolved, no null reference.");
            else Debug.LogWarning("[Dravio] Theme '" + pack.ThemeId + "': " + problems.Count + " issue(s)\n- " + string.Join("\n- ", problems), pack);
        }

        /// <summary>Missing keys and null references of a pack (base theme included). Decorations without a model use the built-in one.</summary>
        public static List<string> Validate(SanctuaryThemePack pack)
        {
            var problems = new List<string>();
            foreach (string key in pack.MissingKeys())
                problems.Add(ThemeKeys.IsDecoration(key) ? "no model for " + key + " (the built-in primitive model is used)" : "missing AssetKey " + key);
            if (pack.Prefabs != null)
                foreach (var e in pack.Prefabs)
                {
                    if (e == null || string.IsNullOrEmpty(e.AssetKey)) problems.Add("prefab entry without AssetKey");
                    else if (e.Prefab == null) problems.Add("null prefab for " + e.AssetKey);
                    else if (!ThemeKeys.All.Contains(e.AssetKey)) problems.Add("unknown AssetKey " + e.AssetKey + " (not in ThemeKeys)");
                }
            foreach (var b in pack.MaterialBindings ?? new List<ThemeMaterialBinding>())
                if (b == null || b.Material == null) problems.Add("material binding with a null material");
                else if (!b.Material.HasProperty(b.Property)) problems.Add(b.Material.name + " has no property " + b.Property);
            if (pack.ResolvedMusic == null) problems.Add("ThemeMusic is null (the audio bank's music plays)");
            if (pack.ResolvedVolume == null) problems.Add("GlobalVolumeProfile is null (the scene's Volume profile stays)");
            if (pack.UiPalette == null) problems.Add("UiPalette is null");
            if (pack.BaseTheme == null && pack.ThemeId != ThemeSelection.DefaultThemeId) problems.Add("BaseTheme is empty: a partial theme should fall back to Theme_AncientMeadow");
            return problems;
        }

        static string EditorPrefsActiveId()
        {
            try { return PlayerPrefs.GetString(ThemeSelection.PrefKey, ""); } catch { return ""; }
        }

        // ---------------- capture ----------------

        static bool EnsureGameScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path == DioramaGameplayBuilder.Target) return true;
            if (!File.Exists(DioramaGameplayBuilder.Target))
            {
                EditorUtility.DisplayDialog("Dravio", "Build the 3D game first (Dravio > Open Game), then run this again.", "OK");
                return false;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            EditorSceneManager.OpenScene(DioramaGameplayBuilder.Target, OpenSceneMode.Single);
            return true;
        }

        static void CaptureLighting(SanctuaryThemePack pack, List<string> log)
        {
            var sun = RenderSettings.sun;
            if (sun == null) sun = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
            if (sun != null) { pack.SunColor = sun.color; pack.SunIntensity = sun.intensity; }
            log.Add("sun: " + (sun != null ? sun.name + " " + sun.color + " x" + sun.intensity : "none found"));
            pack.AmbientSky = RenderSettings.ambientSkyColor;
            pack.AmbientEquator = RenderSettings.ambientEquatorColor;
            pack.AmbientGround = RenderSettings.ambientGroundColor;
            var volume = Object.FindObjectsByType<Volume>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(v => v.isGlobal && v.sharedProfile != null);
            pack.GlobalVolumeProfile = volume != null ? volume.sharedProfile : null;
            log.Add("volume: " + (pack.GlobalVolumeProfile != null ? AssetDatabase.GetAssetPath(pack.GlobalVolumeProfile) : "none"));
        }

        static void CaptureSurfaces(SanctuaryThemePack pack, List<string> log)
        {
            var byName = new Dictionary<string, Material>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (var m in r.sharedMaterials)
                    if (m != null && !byName.ContainsKey(m.name)) byName[m.name] = m;
            pack.MaterialBindings = new List<ThemeMaterialBinding>();
            var bound = new HashSet<ThemeSurfaceSlot>();
            foreach (var (name, slot, property) in SurfaceMaterials)
            {
                if (bound.Contains(slot) || !byName.TryGetValue(name, out var m) || !m.HasProperty(property)) continue;
                bound.Add(slot);
                pack.MaterialBindings.Add(new ThemeMaterialBinding { Material = m, Property = property, Slot = slot });
                switch (slot)
                {
                    case ThemeSurfaceSlot.WaterShallow: pack.WaterShallowColor = m.GetColor(property); break;
                    case ThemeSurfaceSlot.WaterDeep: pack.WaterDeepColor = m.GetColor(property); break;
                    case ThemeSurfaceSlot.RuinsBase: pack.RuinsBaseColor = m.GetColor(property); break;
                    case ThemeSurfaceSlot.RuinsTop: pack.RuinsTopColor = m.GetColor(property); break;
                    case ThemeSurfaceSlot.MeadowShadowTint: pack.MeadowShadowTint = m.GetColor(property); break;
                    case ThemeSurfaceSlot.GrassAlbedo: pack.GrassSeamlessAlbedo = m.GetTexture(property) as Texture2D; break;
                }
                log.Add("surface " + slot + ": " + m.name + "." + property);
            }
            pack.ScenicBackdrop = null; // the current scene has no painted backdrop; a theme can add one with a ScenicBackdrop binding
        }

        static void CaptureUi(SanctuaryThemePack pack)
        {
            DravioUiTokens.ResetDefaults();
            static Color C(DravioPalette.Rgb c) => new Color32(c.R, c.G, c.B, 255);
            pack.UiPalette = new ThemeUiPalette
            {
                SurfaceParchment = C(DravioUiTokens.SurfaceParchment), SurfaceParchmentAlt = C(DravioUiTokens.SurfaceParchmentAlt),
                SurfaceLocked = C(DravioUiTokens.SurfaceLocked), BorderWoodDark = C(DravioUiTokens.BorderWoodDark),
                BorderWoodLight = C(DravioUiTokens.BorderWoodLight), AccentAntiqueGold = C(DravioUiTokens.AccentAntiqueGold),
                ActionTealPrimary = C(DravioUiTokens.ActionTealPrimary), ActionTealHover = C(DravioUiTokens.ActionTealHover),
                ActionUnlockGold = C(DravioUiTokens.ActionUnlockGold), ActionWarmDanger = C(DravioUiTokens.ActionWarmDanger),
                TextInkPrimary = C(DravioUiTokens.TextInkPrimary), TextInkSecondary = C(DravioUiTokens.TextInkSecondary),
                StatusSuccess = C(DravioUiTokens.StatusSuccess), StatusAstral = C(DravioUiTokens.StatusAstral),
                BackdropDim = C(DravioUiTokens.BackdropDim),
            };
        }

        /// <summary>Normalized prefab first, then any prefab, then any model asset with exactly the key as its name.</summary>
        static GameObject FindPrefab(string key)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(DioramaAssetManifest.NormalizedFolder + "/" + key + ".prefab");
            if (p != null) return p;
            foreach (string filter in new[] { " t:Prefab", " t:Model" })
                foreach (string guid in AssetDatabase.FindAssets(key + filter))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetFileNameWithoutExtension(path) != key) continue;
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (go != null) return go;
                }
            return null;
        }

        static void CapturePrefabs(SanctuaryThemePack pack, List<string> log)
        {
            pack.Prefabs = new List<ThemePrefabEntry>();
            var missing = new List<string>();
            foreach (string key in ThemeKeys.All)
            {
                var go = FindPrefab(key);
                if (go != null) pack.Prefabs.Add(new ThemePrefabEntry { AssetKey = key, Prefab = go });
                else missing.Add(key);
            }
            log.Add("prefabs: " + pack.Prefabs.Count + "/" + ThemeKeys.All.Count + (missing.Count > 0 ? " (no asset yet: " + string.Join(", ", missing) + ")" : ""));
        }

        static void Register(SanctuaryThemePack pack)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));
            var catalog = AssetDatabase.LoadAssetAtPath<SanctuaryThemeCatalog>(CatalogPath);
            if (catalog == null) { catalog = ScriptableObject.CreateInstance<SanctuaryThemeCatalog>(); AssetDatabase.CreateAsset(catalog, CatalogPath); }
            catalog.Packs.RemoveAll(p => p == null);
            if (!catalog.Packs.Contains(pack)) catalog.Packs.Insert(0, pack);
            EditorUtility.SetDirty(catalog);
        }

        static void AttachController()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != DioramaGameplayBuilder.Target) return;
            var systems = scene.GetRootGameObjects().FirstOrDefault(r => r.name == SanctuaryThemeController.SystemsRoot);
            if (systems == null) { systems = new GameObject(SanctuaryThemeController.SystemsRoot); Undo.RegisterCreatedObjectUndo(systems, "00_Systems"); }
            var c = systems.GetComponent<SanctuaryThemeController>();
            if (c == null) c = Undo.AddComponent<SanctuaryThemeController>(systems);
            c.Catalog = AssetDatabase.LoadAssetAtPath<SanctuaryThemeCatalog>(CatalogPath);
            EditorUtility.SetDirty(c);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
