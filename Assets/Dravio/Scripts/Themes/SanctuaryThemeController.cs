using System;
using System.Collections.Generic;
using Dravio.Audio;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Dravio.Themes
{
    /// <summary>
    /// Applies a <see cref="SanctuaryThemePack"/> to the running diorama: shared material colours and textures, sun,
    /// ambient light and the global Volume, the UI colour tokens, the background music (1 s fade when switched while
    /// playing) and ambience, and the 3D models by asset key. Presentation only: it never touches the Domain or the save;
    /// the chosen theme is a player setting (PlayerPrefs <see cref="ThemeSelection.PrefKey"/>, default "ancient_meadow").
    /// Model swaps hide the original renderers and add the theme model as a child, so positions, habitat plots, colliders,
    /// the navigation data and the living dragons stay as they are (dragon models change through the dragon visual catalog,
    /// never on a living dragon). Lives on the 00_Systems root of OriginDioramaGameplay; added at run time when missing.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class SanctuaryThemeController : MonoBehaviour
    {
        public SanctuaryThemeCatalog Catalog;
        [Tooltip("Empty: the player's saved choice, else ancient_meadow.")]
        public string StartThemeId;

        public static SanctuaryThemeController Instance { get; private set; }
        /// <summary>Raised after every apply (decorations rebuild their models).</summary>
        public static event Action<SanctuaryThemePack> ThemeApplied;

        public SanctuaryThemePack Active { get; private set; }
        public SanctuaryThemePack Default { get; private set; }
        public string ActiveThemeId => Active != null ? Active.ThemeId : ThemeSelection.DefaultThemeId;

        sealed class Swap { public GameObject Prefab, Visual; public readonly List<Renderer> Hidden = new List<Renderer>(); }
        readonly Dictionary<Transform, Swap> swaps = new Dictionary<Transform, Swap>();
        // Editor: material assets edited in Play mode stay edited, so the originals are put back on exit.
        readonly Dictionary<(Material, string), (bool isTex, Color c, Texture t)> originalMaterials = new Dictionary<(Material, string), (bool, Color, Texture)>();

        public const string SystemsRoot = "00_Systems";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (FindAnyObjectByType<SanctuaryThemeController>() != null) return;
            var catalog = SanctuaryThemeCatalog.Load();
            if (catalog == null || catalog.Packs.Count == 0) return; // no theme asset yet: the game runs exactly as before
            var scene = SceneManager.GetActiveScene();
            GameObject systems = null;
            foreach (var root in scene.GetRootGameObjects()) if (root.name == SystemsRoot) { systems = root; break; }
            if (systems == null) systems = new GameObject(SystemsRoot);
            var c = systems.AddComponent<SanctuaryThemeController>();
            c.Catalog = catalog;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            if (Catalog == null) Catalog = SanctuaryThemeCatalog.Load();
            if (Catalog == null) return;
            Default = Catalog.Find(ThemeSelection.DefaultThemeId);
            string saved = null;
            try { saved = PlayerPrefs.GetString(ThemeSelection.PrefKey, ""); } catch { }
            string id = ThemeSelection.Resolve(string.IsNullOrEmpty(StartThemeId) ? saved : StartThemeId, Catalog.Ids);
            ApplyTheme(Catalog.Find(id) ?? Default, persist: false);
        }

        /// <summary>Music and ambience are created by other AfterSceneLoad installers: give them the theme once they exist.</summary>
        void Start()
        {
            if (Active != null) ApplyAudio(Active, false);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (Application.isEditor) RestoreMaterials();
            SanctuarySpatialAmbience.ClipOverride = null;
        }

        /// <summary>Applies the pack with this id (see <see cref="SanctuaryThemeCatalog"/>). False if there is none.</summary>
        public bool ApplyTheme(string themeId)
        {
            var pack = Catalog != null ? Catalog.Find(themeId) : null;
            if (pack == null) return false;
            ApplyTheme(pack);
            return true;
        }

        public void ApplyTheme(SanctuaryThemePack pack) => ApplyTheme(pack, persist: true);

        void ApplyTheme(SanctuaryThemePack pack, bool persist)
        {
            if (pack == null) return;
            bool switching = Active != null && Active != pack;
            // The default theme on start: the scene stays exactly as it was built (its values are only written when the
            // player comes back to it from another theme, and serve as the fallback of partial themes).
            bool untouched = Active == null && pack == Default;
            Active = pack;
            if (!untouched)
            {
                ApplySurfaces(pack);
                ApplyLighting(Pick(pack, p => p.OverrideLighting));
                ApplyUi(Pick(pack, p => p.OverrideUiPalette));
                ApplyModels(pack);
            }
            ApplyAudio(pack, switching);
            if (persist) { try { PlayerPrefs.SetString(ThemeSelection.PrefKey, pack.ThemeId); PlayerPrefs.Save(); } catch { } }
            ThemeApplied?.Invoke(pack);
        }

        /// <summary>The pack (or base) that owns a group of values: a partial pack with the override off defers to its base.</summary>
        static SanctuaryThemePack Pick(SanctuaryThemePack pack, Func<SanctuaryThemePack, bool> overrides)
        {
            var p = pack;
            for (int guard = 0; p != null && guard < 8; guard++, p = p.BaseTheme)
                if (overrides(p) || p.BaseTheme == null || p.BaseTheme == p) return p;
            return pack;
        }

        static List<ThemeMaterialBinding> Bindings(SanctuaryThemePack pack)
        {
            for (var p = pack; p != null; p = p.BaseTheme == p ? null : p.BaseTheme)
                if (p.MaterialBindings != null && p.MaterialBindings.Count > 0) return p.MaterialBindings;
            return new List<ThemeMaterialBinding>();
        }

        // ---------------- a) backdrop, grass, water, rock and ruins on the shared materials ----------------

        void ApplySurfaces(SanctuaryThemePack pack)
        {
            var colours = Pick(pack, p => p.OverrideSurfaceColors);
            foreach (var b in Bindings(pack))
            {
                if (b == null || b.Material == null || string.IsNullOrEmpty(b.Property) || !b.Material.HasProperty(b.Property)) continue;
                if (b.Slot == ThemeSurfaceSlot.GrassAlbedo || b.Slot == ThemeSurfaceSlot.ScenicBackdrop)
                {
                    var tex = b.Slot == ThemeSurfaceSlot.GrassAlbedo ? pack.ResolvedGrass : pack.ResolvedBackdrop;
                    if (tex == null) continue; // the material keeps the texture it has
                    Remember(b.Material, b.Property, true);
                    b.Material.SetTexture(b.Property, tex);
                }
                else
                {
                    Remember(b.Material, b.Property, false);
                    b.Material.SetColor(b.Property, colours.SurfaceColor(b.Slot));
                }
            }
        }

        void Remember(Material m, string prop, bool isTex)
        {
            if (!Application.isEditor || originalMaterials.ContainsKey((m, prop))) return;
            originalMaterials[(m, prop)] = isTex ? (true, default, m.GetTexture(prop)) : (false, m.GetColor(prop), null);
        }

        void RestoreMaterials()
        {
            foreach (var kv in originalMaterials)
            {
                var (m, prop) = kv.Key;
                if (m == null) continue;
                if (kv.Value.isTex) m.SetTexture(prop, kv.Value.t); else m.SetColor(prop, kv.Value.c);
            }
            originalMaterials.Clear();
        }

        // ---------------- b) sun, ambient light, post-processing ----------------

        static void ApplyLighting(SanctuaryThemePack pack)
        {
            var sun = RenderSettings.sun;
            if (sun == null)
                foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                    if (l.type == LightType.Directional) { sun = l; break; }
            if (sun != null) { sun.color = pack.SunColor; sun.intensity = pack.SunIntensity; }
            RenderSettings.ambientSkyColor = pack.AmbientSky;
            RenderSettings.ambientEquatorColor = pack.AmbientEquator;
            RenderSettings.ambientGroundColor = pack.AmbientGround;
            var profile = pack.ResolvedVolume;
            if (profile == null) return;
            foreach (var v in FindObjectsByType<Volume>(FindObjectsInactive.Exclude))
                if (v.isGlobal) { v.sharedProfile = profile; break; }
        }

        // ---------------- c) UI colours, music, ambience ----------------

        static DravioPalette.Rgb Rgb(Color c) { Color32 k = c; return new DravioPalette.Rgb(k.r, k.g, k.b); }

        /// <summary>Sets the UI tokens. The corner HUD reads them when it builds, so a switch shows fully after a scene reload.</summary>
        static void ApplyUi(SanctuaryThemePack pack)
        {
            var u = pack.UiPalette;
            if (u == null) return;
            DravioUiTokens.SurfaceParchment = Rgb(u.SurfaceParchment); DravioUiTokens.SurfaceParchmentAlt = Rgb(u.SurfaceParchmentAlt);
            DravioUiTokens.SurfaceLocked = Rgb(u.SurfaceLocked); DravioUiTokens.BorderWoodDark = Rgb(u.BorderWoodDark);
            DravioUiTokens.BorderWoodLight = Rgb(u.BorderWoodLight); DravioUiTokens.AccentAntiqueGold = Rgb(u.AccentAntiqueGold);
            DravioUiTokens.ActionTealPrimary = Rgb(u.ActionTealPrimary); DravioUiTokens.ActionTealHover = Rgb(u.ActionTealHover);
            DravioUiTokens.ActionUnlockGold = Rgb(u.ActionUnlockGold); DravioUiTokens.ActionWarmDanger = Rgb(u.ActionWarmDanger);
            DravioUiTokens.TextInkPrimary = Rgb(u.TextInkPrimary); DravioUiTokens.TextInkSecondary = Rgb(u.TextInkSecondary);
            DravioUiTokens.StatusSuccess = Rgb(u.StatusSuccess); DravioUiTokens.StatusAstral = Rgb(u.StatusAstral);
            DravioUiTokens.BackdropDim = Rgb(u.BackdropDim);
        }

        void ApplyAudio(SanctuaryThemePack pack, bool switching)
        {
            // The default theme leaves the music as the audio bank has it (Music_Main or the four stems).
            var clip = pack.ResolvedMusic;
            bool isDefault = pack == Default;
            var music = FindAnyObjectByType<AdaptiveSanctuaryMusic>();
            if (music != null && clip != null && (!isDefault || switching)) music.SetMainTheme(clip, 1f);
            SanctuarySpatialAmbience.ClipOverride = id => pack.AmbienceFor(id);
            var amb = FindAnyObjectByType<SanctuarySpatialAmbience>();
            if (amb != null) amb.RefreshClips();
        }

        // ---------------- d) 3D models by asset key ----------------

        /// <summary>Decorations and other run-time builders: the active theme's model for a key, when it differs from the default.</summary>
        public static bool TryPrefab(string assetKey, out GameObject prefab)
        {
            prefab = null;
            var c = Instance;
            return c != null && c.Active != null && c.Active.TryGetPrefab(assetKey, out prefab) && prefab != null;
        }

        void ApplyModels(SanctuaryThemePack pack)
        {
            bool isDefault = pack == Default;
            var targets = new Dictionary<string, List<Transform>>(StringComparer.Ordinal);
            foreach (string key in ThemeKeys.All)
            {
                if (ThemeKeys.IsDragon(key) || ThemeKeys.IsDecoration(key)) continue;
                GameObject wanted = null;
                if (!isDefault && pack.TryGetPrefab(key, out var pf))
                {
                    GameObject current = null;
                    if (Default != null) Default.TryGetPrefab(key, out current);
                    if (pf != current) wanted = pf; // same model as the default theme: keep the scene as built
                }
                if (wanted == null && swaps.Count == 0) continue;
                if (targets.Count == 0) CollectTargets(targets);
                if (!targets.TryGetValue(key, out var list)) continue;
                foreach (var t in list) { if (wanted != null) SwapIn(t, wanted, key); else SwapOut(t); }
            }
        }

        static void CollectTargets(Dictionary<string, List<Transform>> into)
        {
            var keys = new HashSet<string>(ThemeKeys.All, StringComparer.Ordinal);
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name;
                    int cut = n.IndexOf(" (", StringComparison.Ordinal);
                    if (cut > 0) n = n.Substring(0, cut);
                    if (!keys.Contains(n) || t.name.StartsWith("ThemeVisual_", StringComparison.Ordinal)) continue;
                    // The outermost object with the key owns the visual (skip nested copies of the same key).
                    bool nested = false;
                    for (var p = t.parent; p != null; p = p.parent) if (p.name == n || p.name.StartsWith(n + " (", StringComparison.Ordinal)) { nested = true; break; }
                    if (nested) continue;
                    if (!into.TryGetValue(n, out var l)) into[n] = l = new List<Transform>();
                    l.Add(t);
                }
        }

        void SwapIn(Transform target, GameObject prefab, string key)
        {
            if (swaps.TryGetValue(target, out var s) && s.Prefab == prefab && s.Visual != null) return;
            SwapOut(target);
            s = new Swap { Prefab = prefab };
            foreach (var r in target.GetComponentsInChildren<Renderer>(false))
                if (r.enabled) { r.enabled = false; s.Hidden.Add(r); }
            var visual = Instantiate(prefab, target, false);
            visual.name = "ThemeVisual_" + key;
            // Only the look changes: colliders, obstacles and scripts of the original object stay in charge.
            foreach (var col in visual.GetComponentsInChildren<Collider>(true)) Destroy(col);
            foreach (var mb in visual.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(mb);
            foreach (var t in visual.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = target.gameObject.layer;
            s.Visual = visual;
            swaps[target] = s;
        }

        void SwapOut(Transform target)
        {
            if (target == null || !swaps.TryGetValue(target, out var s)) return;
            if (s.Visual != null) Destroy(s.Visual);
            foreach (var r in s.Hidden) if (r != null) r.enabled = true;
            swaps.Remove(target);
        }
    }
}
