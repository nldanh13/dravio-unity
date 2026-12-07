using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dravio.Themes
{
    /// <summary>One 3D model of the theme, by <see cref="ThemeKeys"/> asset key.</summary>
    [Serializable]
    public sealed class ThemePrefabEntry
    {
        public string AssetKey;
        public GameObject Prefab;
    }

    /// <summary>Optional ambience override for one spatial ambience id (AMB_LotusWaterfall, ...).</summary>
    [Serializable]
    public sealed class ThemeAmbienceOverride
    {
        public string AmbienceId;
        public AudioClip Clip;
    }

    /// <summary>Which theme colour or texture a shared material property follows.</summary>
    public enum ThemeSurfaceSlot
    {
        MeadowShadowTint, WaterShallow, WaterDeep, RuinsBase, RuinsTop, GrassAlbedo, ScenicBackdrop,
    }

    /// <summary>
    /// A shared material property driven by the theme (for example the water material's _BaseColor). The default pack is
    /// filled from the materials as they are, so applying it changes nothing.
    /// </summary>
    [Serializable]
    public sealed class ThemeMaterialBinding
    {
        public Material Material;
        public string Property = "_BaseColor";
        public ThemeSurfaceSlot Slot;
    }

    /// <summary>The UI colour tokens of Docs/DRAVIO_UI_UX_DESIGN_SPEC.md 1.1 (defaults = <see cref="DravioUiTokens"/>).</summary>
    [Serializable]
    public sealed class ThemeUiPalette
    {
        public Color SurfaceParchment = Hex(0xF7, 0xEB, 0xD2), SurfaceParchmentAlt = Hex(0xED, 0xE0, 0xC2), SurfaceLocked = Hex(0xD8, 0xC7, 0xA4);
        public Color BorderWoodDark = Hex(0x6E, 0x47, 0x2B), BorderWoodLight = Hex(0x9C, 0x6B, 0x43), AccentAntiqueGold = Hex(0xD9, 0xA7, 0x4A);
        public Color ActionTealPrimary = Hex(0x2E, 0xA6, 0xA2), ActionTealHover = Hex(0x3B, 0xC2, 0xBD), ActionUnlockGold = Hex(0xE8, 0xB2, 0x3B);
        public Color ActionWarmDanger = Hex(0xC7, 0x5B, 0x3E), TextInkPrimary = Hex(0x3B, 0x28, 0x1B), TextInkSecondary = Hex(0x75, 0x5A, 0x44);
        public Color StatusSuccess = Hex(0x4C, 0x9A, 0x3F), StatusAstral = Hex(0x64, 0x58, 0xC8), BackdropDim = Hex(0x14, 0x22, 0x38);

        static Color Hex(byte r, byte g, byte b) => new Color32(r, g, b, 255);
    }

    /// <summary>
    /// Everything that makes a concept look and sound the way it does (models, textures, backdrop, light, post-processing,
    /// UI colours, music), separate from gameplay code: a new concept or a theme DLC is one asset. A pack with
    /// <see cref="BaseTheme"/> set only overrides what it changes; everything else (null, empty, or
    /// <c>Override…</c> off) comes from the base. Applied by <see cref="SanctuaryThemeController"/>.
    /// The default pack (Theme_AncientMeadow) is captured from the current scene by
    /// Dravio > Themes > Create or Refresh Ancient Meadow Theme, so applying it leaves the game exactly as it was.
    /// </summary>
    [CreateAssetMenu(menuName = "Dravio/Sanctuary Theme Pack", fileName = "Theme_New")]
    public sealed class SanctuaryThemePack : ScriptableObject
    {
        [Header("Identity")]
        public string ThemeId = ThemeSelection.DefaultThemeId;
        public string DisplayNameKey = "theme.ancient_meadow";
        [Tooltip("Partial themes fall back to this pack for every key or value they leave empty (normally Theme_AncientMeadow).")]
        public SanctuaryThemePack BaseTheme;

        [Header("Backdrop & terrain")]
        public Texture2D ScenicBackdrop;
        public Texture2D GrassSeamlessAlbedo;
        public bool OverrideSurfaceColors = true;
        public Color MeadowShadowTint = Color.white, WaterShallowColor = Color.white, WaterDeepColor = Color.white,
            RuinsBaseColor = Color.white, RuinsTopColor = Color.white;
        [Tooltip("Shared materials whose colour / texture follow the slots above.")]
        public List<ThemeMaterialBinding> MaterialBindings = new List<ThemeMaterialBinding>();

        [Header("Light & post-processing")]
        public bool OverrideLighting = true;
        public Color SunColor = Color.white;
        public float SunIntensity = 1f;
        public Color AmbientSky = Color.gray, AmbientEquator = Color.gray, AmbientGround = Color.gray;
        public VolumeProfile GlobalVolumeProfile;

        [Header("UI & audio")]
        public bool OverrideUiPalette = true;
        public ThemeUiPalette UiPalette = new ThemeUiPalette();
        [Tooltip("Background music (one breathing loop, see Docs/DRAVIO_AI_AUDIO_PROMPTS.md 1A).")]
        public AudioClip ThemeMusic;
        public List<ThemeAmbienceOverride> Ambience = new List<ThemeAmbienceOverride>();

        [Header("3D models by asset key")]
        public List<ThemePrefabEntry> Prefabs = new List<ThemePrefabEntry>();

        IReadOnlyList<KeyValuePair<string, GameObject>> PrefabPairs()
        {
            var l = new List<KeyValuePair<string, GameObject>>();
            if (Prefabs != null) foreach (var e in Prefabs) if (e != null) l.Add(new KeyValuePair<string, GameObject>(e.AssetKey, e.Prefab));
            return l;
        }

        /// <summary>The prefab for a key: this pack first, then <see cref="BaseTheme"/>.</summary>
        public bool TryGetPrefab(string assetKey, out GameObject prefab) => TryGetPrefab(assetKey, out prefab, out _);

        public bool TryGetPrefab(string assetKey, out GameObject prefab, out bool fromBase)
        {
            var baseline = BaseTheme != null && BaseTheme != this ? BaseTheme.PrefabPairs() : null;
            return ThemeSelection.TryResolve(assetKey, PrefabPairs(), baseline, out prefab, out fromBase);
        }

        public AudioClip ResolvedMusic => ThemeMusic != null ? ThemeMusic : BaseTheme != null && BaseTheme != this ? BaseTheme.ResolvedMusic : null;
        public VolumeProfile ResolvedVolume => GlobalVolumeProfile != null ? GlobalVolumeProfile : BaseTheme != null && BaseTheme != this ? BaseTheme.ResolvedVolume : null;
        public Texture2D ResolvedGrass => GrassSeamlessAlbedo != null ? GrassSeamlessAlbedo : BaseTheme != null && BaseTheme != this ? BaseTheme.ResolvedGrass : null;
        public Texture2D ResolvedBackdrop => ScenicBackdrop != null ? ScenicBackdrop : BaseTheme != null && BaseTheme != this ? BaseTheme.ResolvedBackdrop : null;

        public AudioClip AmbienceFor(string id)
        {
            if (Ambience != null) foreach (var a in Ambience) if (a != null && a.AmbienceId == id && a.Clip != null) return a.Clip;
            return BaseTheme != null && BaseTheme != this ? BaseTheme.AmbienceFor(id) : null;
        }

        public Color SurfaceColor(ThemeSurfaceSlot slot) => slot switch
        {
            ThemeSurfaceSlot.MeadowShadowTint => MeadowShadowTint,
            ThemeSurfaceSlot.WaterShallow => WaterShallowColor,
            ThemeSurfaceSlot.WaterDeep => WaterDeepColor,
            ThemeSurfaceSlot.RuinsBase => RuinsBaseColor,
            _ => RuinsTopColor,
        };

        /// <summary>Keys without a prefab here or in the base theme.</summary>
        public List<string> MissingKeys()
        {
            var have = new HashSet<string>(StringComparer.Ordinal);
            foreach (string k in ThemeKeys.All) if (TryGetPrefab(k, out _)) have.Add(k);
            return ThemeKeys.Missing(ThemeKeys.All, have);
        }
    }
}
