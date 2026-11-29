using System.Collections.Generic;
using System.Linq;
using Dravio.Themes;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Docs/DRAVIO_THEME_PACK_GUIDE.md: asset keys of a SanctuaryThemePack and their fallback to the default theme.</summary>
    public sealed class ThemePackPolicyTests
    {
        static KeyValuePair<string, string> P(string k, string v) => new KeyValuePair<string, string>(k, v);

        [Test]
        public void ThemeKeys_cover_the_manifest_the_beauty_pass_and_the_decorations()
        {
            var all = ThemeKeys.All;
            Assert.That(all.Count, Is.EqualTo(32));
            Assert.That(all.Distinct().Count(), Is.EqualTo(all.Count), "no duplicate key");
            Assert.That(ThemeKeys.Manifest, Is.EqualTo(DioramaAssetManifest.All.Select(a => a.Name).ToArray()));
            Assert.That(ThemeKeys.Manifest.Count, Is.EqualTo(20));
            Assert.That(ThemeKeys.BeautyPass.Count, Is.EqualTo(4));
            Assert.That(ThemeKeys.Decorations, Is.EqualTo(Dravio.Domain.Progression.IslandPropCatalog.All.Select(d => d.Id).ToArray()));
            Assert.That(ThemeKeys.IsDragon("SK_Emberling_Red") && ThemeKeys.IsDecoration("DEC_StoneLantern"), Is.True);
            Assert.That(ThemeKeys.Missing(all, new HashSet<string>(all.Take(30))), Is.EqualTo(all.Skip(30).ToArray()));
        }

        [Test]
        public void Partial_theme_resolves_its_own_keys_and_falls_back_to_the_default_for_the_rest()
        {
            // Default theme maps every key; the partial "winter" theme only overrides the cottage (and leaves one entry empty).
            var baseline = ThemeKeys.All.Select(k => P(k, "default/" + k)).ToList();
            var winter = new List<KeyValuePair<string, string>> { P("LM_SanctuaryCottage", "winter/cottage"), P("LM_SunArchway", null) };

            Assert.That(ThemeSelection.TryResolve("LM_SanctuaryCottage", winter, baseline, out var v, out bool fromBase), Is.True);
            Assert.That((v, fromBase), Is.EqualTo(("winter/cottage", false)));
            Assert.That(ThemeSelection.TryResolve("LM_SunArchway", winter, baseline, out v, out fromBase), Is.True, "an empty override falls back");
            Assert.That((v, fromBase), Is.EqualTo(("default/LM_SunArchway", true)));
            Assert.That(ThemeSelection.TryResolve("DEC_StoneLantern", winter, baseline, out v, out fromBase), Is.True);
            Assert.That(fromBase, Is.True);
            Assert.That(ThemeSelection.TryResolve("SM_Unknown", winter, baseline, out v, out _), Is.False);
            Assert.That(v, Is.Null);
            foreach (string key in ThemeKeys.All)
                Assert.That(ThemeSelection.TryResolve(key, winter, baseline, out _, out _), Is.True, key + " resolves through the default theme");
        }

        [Test]
        public void Active_theme_id_falls_back_to_ancient_meadow()
        {
            var ids = new[] { "ancient_meadow", "winter_festival" };
            Assert.That(ThemeSelection.Resolve("winter_festival", ids), Is.EqualTo("winter_festival"));
            Assert.That(ThemeSelection.Resolve("deleted_dlc", ids), Is.EqualTo("ancient_meadow"));
            Assert.That(ThemeSelection.Resolve(null, ids), Is.EqualTo("ancient_meadow"));
            Assert.That(ThemeSelection.Resolve("x", new[] { "only_dlc" }), Is.EqualTo("only_dlc"));
            Assert.That(ThemeSelection.Resolve("x", new string[0]), Is.EqualTo(ThemeSelection.DefaultThemeId));
        }

        [Test]
        public void Ui_tokens_can_be_themed_and_reset_to_the_ancient_meadow_colours()
        {
            var original = DravioUiTokens.ActionTealPrimary;
            try
            {
                DravioUiTokens.ActionTealPrimary = new DravioPalette.Rgb(1, 2, 3);
                DravioUiTokens.ResetDefaults();
                Assert.That((DravioUiTokens.ActionTealPrimary.R, DravioUiTokens.ActionTealPrimary.G, DravioUiTokens.ActionTealPrimary.B), Is.EqualTo((0x2E, 0xA6, 0xA2)));
            }
            finally { DravioUiTokens.ActionTealPrimary = original; }
        }
    }
}
