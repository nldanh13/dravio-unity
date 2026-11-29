using System.Collections.Generic;
using UnityEngine;

namespace Dravio.Themes
{
    /// <summary>
    /// The theme packs a build ships (Resources/Dravio/SanctuaryThemeCatalog.asset, written by
    /// Dravio > Themes > Create or Refresh Ancient Meadow Theme). A DLC theme is one more entry.
    /// </summary>
    public sealed class SanctuaryThemeCatalog : ScriptableObject
    {
        public const string ResourcePath = "Dravio/SanctuaryThemeCatalog";
        public List<SanctuaryThemePack> Packs = new List<SanctuaryThemePack>();

        public static SanctuaryThemeCatalog Load() => Resources.Load<SanctuaryThemeCatalog>(ResourcePath);

        public IEnumerable<string> Ids { get { foreach (var p in Packs) if (p != null) yield return p.ThemeId; } }

        public SanctuaryThemePack Find(string themeId)
        {
            foreach (var p in Packs) if (p != null && p.ThemeId == themeId) return p;
            return null;
        }
    }
}
