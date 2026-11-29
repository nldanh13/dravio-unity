using System.Linq;
using Dravio.Domain;
using Dravio.Persistence.Json;
using Dravio.Persistence.Schema;
using Dravio.Persistence.Tests.Support;
using Dravio.Themes;
using NUnit.Framework;

namespace Dravio.Persistence.Tests
{
    /// <summary>A theme pack is presentation only: choosing or switching one never touches the Domain state or the save.</summary>
    public sealed class ThemeIsolationTests
    {
        [Test]
        public void Switching_theme_changes_neither_domain_state_nor_save_data()
        {
            GameState s = PFix.Fresh();
            string before = JsonWriter.Stringify(GameStateJson.ToJson(s));
            string saveBefore = SaveSchema.Serialize(s, PFix.T0);

            // What SanctuaryThemeController does with the data layer when the player picks a theme: resolve an id from the
            // player setting. Nothing reaches the GameState or the save.
            var available = new[] { ThemeSelection.DefaultThemeId, "winter_festival" };
            string chosen = ThemeSelection.Resolve("winter_festival", available);
            string back = ThemeSelection.Resolve(ThemeSelection.DefaultThemeId, available);

            Assert.That((chosen, back), Is.EqualTo(("winter_festival", ThemeSelection.DefaultThemeId)));
            Assert.That(JsonWriter.Stringify(GameStateJson.ToJson(s)), Is.EqualTo(before));
            Assert.That(SaveSchema.Serialize(s, PFix.T0), Is.EqualTo(saveBefore));
            Assert.That(before.ToLowerInvariant(), Does.Not.Contain("theme"), "the save holds no theme field");
            // The Domain model has no theme member to change.
            Assert.That(typeof(GameState).Assembly.GetTypes().SelectMany(t => t.GetProperties()).Any(p => p.Name.Contains("Theme")), Is.False);
            // The theme selection code does not depend on the Domain or Persistence assemblies.
            Assert.That(typeof(ThemeSelection).GetMethods().SelectMany(m => m.GetParameters()).Any(p => p.ParameterType.Namespace?.StartsWith("Dravio.Domain") == true), Is.False);
        }
    }
}
