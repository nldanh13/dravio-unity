using Dravio.Persistence.Storage;
using Dravio.Persistence.Tests.Support;
using Dravio.Platform;
using NUnit.Framework;

namespace Dravio.Persistence.Tests
{
    /// <summary>The title screen never leaves a player on a blank screen: every session state has a mode and a message.</summary>
    public sealed class TitleScreenPolicyTests
    {
        [Test]
        public void Every_session_status_maps_to_a_title_mode_with_text()
        {
            foreach (SessionStatus st in System.Enum.GetValues(typeof(SessionStatus)))
            {
                var mode = TitleScreenPolicy.ModeOf(st);
                if (mode != TitleMode.Menu) Assert.That(TitleScreenPolicy.Message(mode, true), Is.Not.Empty, st.ToString());
            }
            Assert.That(TitleScreenPolicy.ModeOf(SessionStatus.Unrecoverable), Is.EqualTo(TitleMode.Recover));
            Assert.That(TitleScreenPolicy.ModeOf(SessionStatus.NewerVersion), Is.EqualTo(TitleMode.NeedsUpdate));
            Assert.That(TitleScreenPolicy.ModeOf(SessionStatus.Conflict), Is.EqualTo(TitleMode.Conflict));
        }

        [Test]
        public void First_launch_says_Start_and_hides_New_game_then_Continue_once_there_is_progress()
        {
            var store = new MemorySaveStore();
            using (GameSession first = new SessionRig(store, PFix.T0).NewSession())
            {
                Assert.That(first.LoadedFrom, Is.EqualTo("new"));
                Assert.That(TitleScreenPolicy.PlayLabel(first.LoadedFrom, true), Is.EqualTo("Bắt đầu"));
                Assert.That(TitleScreenPolicy.ShowNewGame(TitleMode.Menu, first.LoadedFrom), Is.False);
            }
            using (GameSession again = new SessionRig(store, PFix.T0 + 60_000).NewSession())
            {
                Assert.That(again.LoadedFrom, Is.EqualTo("main"));
                Assert.That(TitleScreenPolicy.PlayLabel(again.LoadedFrom, false), Is.EqualTo("Continue"));
                Assert.That(TitleScreenPolicy.ShowNewGame(TitleMode.Menu, again.LoadedFrom), Is.True);
            }
            Assert.That(TitleScreenPolicy.ShowQuit(mobile: true, web: false), Is.False);
            Assert.That(TitleScreenPolicy.ShowQuit(mobile: false, web: false), Is.True);
            Assert.That(TitleScreenPolicy.VolumeLabel("Nhạc", .704f), Is.EqualTo("Nhạc 70%"));
        }
    }
}
