using System;
using System.Collections.Generic;

namespace Dravio.Themes
{
    /// <summary>
    /// Which theme pack is active. Pure C# (no UnityEngine) so the persistence tests can prove that a theme lives only in
    /// player settings (PlayerPrefs key <see cref="PrefKey"/>), never in the Domain state or the save file.
    /// </summary>
    public static class ThemeSelection
    {
        public const string DefaultThemeId = "ancient_meadow";
        public const string PrefKey = "dravio.theme.active";

        /// <summary>The requested id when a pack with it exists, else the default theme, else the first available pack.</summary>
        public static string Resolve(string requested, IEnumerable<string> available)
        {
            var ids = new List<string>();
            if (available != null) foreach (string id in available) if (!string.IsNullOrEmpty(id)) ids.Add(id);
            if (!string.IsNullOrEmpty(requested) && ids.Contains(requested)) return requested;
            if (ids.Contains(DefaultThemeId) || ids.Count == 0) return DefaultThemeId;
            return ids[0];
        }

        /// <summary>
        /// Resolves an asset key through the theme first, then its fallback (the default theme): a partial theme only has to
        /// override what it changes. <paramref name="fromFallback"/> tells which one answered.
        /// </summary>
        public static bool TryResolve<T>(string key, IReadOnlyList<KeyValuePair<string, T>> theme, IReadOnlyList<KeyValuePair<string, T>> fallback,
            out T value, out bool fromFallback) where T : class
        {
            fromFallback = false;
            if (Find(key, theme, out value)) return true;
            if (Find(key, fallback, out value)) { fromFallback = true; return true; }
            value = null;
            return false;
        }

        static bool Find<T>(string key, IReadOnlyList<KeyValuePair<string, T>> list, out T value) where T : class
        {
            value = null;
            if (key == null || list == null) return false;
            foreach (var kv in list)
                if (string.Equals(kv.Key, key, StringComparison.Ordinal) && kv.Value != null) { value = kv.Value; return true; }
            return false;
        }
    }
}
