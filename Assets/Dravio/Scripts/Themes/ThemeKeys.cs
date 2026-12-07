using System.Collections.Generic;
using Dravio.Domain.Progression;

namespace Dravio.Themes
{
    /// <summary>
    /// Every <c>AssetKey</c> a <see cref="SanctuaryThemePack"/> maps to a prefab: the 20 models of
    /// <see cref="DioramaAssetManifest"/>, 4 beauty-pass terrain / grass / lotus models and the 8 island decorations of
    /// <see cref="IslandPropCatalog"/>. Pure data, checked by the integration tests.
    /// </summary>
    public static class ThemeKeys
    {
        /// <summary>Beauty-pass terrain and dressing models (names of the generated world scene objects).</summary>
        public static readonly IReadOnlyList<string> BeautyPass = new[] { "SM_ISLAND_Origin", "SM_ENV_Grass", "LM_LotusPond", "SM_ENV_Flower" };

        public static IReadOnlyList<string> Manifest
        {
            get { var l = new List<string>(); foreach (var a in DioramaAssetManifest.All) l.Add(a.Name); return l; }
        }

        public static IReadOnlyList<string> Decorations
        {
            get { var l = new List<string>(); foreach (var d in IslandPropCatalog.All) l.Add(d.Id); return l; }
        }

        /// <summary>All 32 keys, manifest first.</summary>
        public static IReadOnlyList<string> All
        {
            get { var l = new List<string>(Manifest); l.AddRange(BeautyPass); l.AddRange(Decorations); return l; }
        }

        /// <summary>Rigged dragons are swapped through the dragon visual catalog at spawn, never on a living dragon.</summary>
        public static bool IsDragon(string key) => key != null && key.StartsWith("SK_", System.StringComparison.Ordinal);
        public static bool IsDecoration(string key) => key != null && key.StartsWith("DEC_", System.StringComparison.Ordinal);

        /// <summary>Keys of <paramref name="required"/> with no prefab in <paramref name="provided"/>.</summary>
        public static List<string> Missing(IEnumerable<string> required, ICollection<string> provided)
        {
            var miss = new List<string>();
            foreach (string k in required) if (provided == null || !provided.Contains(k)) miss.Add(k);
            return miss;
        }
    }
}
