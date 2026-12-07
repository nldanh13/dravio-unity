using Dravio.Domain;
using Dravio.Domain.Battle;
using Dravio.Persistence.Schema;
using Dravio.Persistence.Tests.Support;
using NUnit.Framework;

namespace Dravio.Persistence.Tests
{
    /// <summary>U7.1 — khối tùy chọn "battle" (tiến trình thi đấu PvE): không nâng Schema v10, save cũ không có khối vẫn nạp được.</summary>
    public sealed class BattleSaveTests
    {
        [Test]
        public void Fresh_save_has_no_battle_block_and_loads_with_empty_progress()
        {
            GameState s = PFix.Fresh();
            Assert.That(GameStateJson.ToJson(s).ContainsKey("battle"), Is.False);
            ParseResult r = SaveFile.Parse(SaveSchema.Serialize(s, PFix.T0));
            Assert.That(r.Ok, Is.True, r.ToString());
            Assert.That(r.Save.State.BattleProgress.IsEmpty, Is.True);
            Assert.That(r.Save.State.SchemaVersion, Is.EqualTo(10));
        }

        [Test]
        public void Battle_progress_round_trips_byte_for_byte()
        {
            GameState s = PFix.Fresh();
            s.BattleProgress.Stars["meadow_1"] = 3;
            s.BattleProgress.Stars["meadow_2"] = 2;
            s.BattleProgress.Wins = 4;
            s.BattleProgress.ReplayDay = "2026-11-01";
            s.BattleProgress.ReplayRewards = 2;
            string text = SaveSchema.Serialize(s, PFix.T0);
            ParseResult r = SaveFile.Parse(text);
            Assert.That(r.Ok, Is.True, r.ToString());
            BattleProgress back = r.Save.State.BattleProgress;
            Assert.That((back.StarsOf("meadow_1"), back.StarsOf("meadow_2"), back.Wins, back.ReplayDay, back.ReplayRewards), Is.EqualTo((3, 2, 4, "2026-11-01", 2)));
            Assert.That(PFix.Canonical(r.Save.State), Is.EqualTo(PFix.Canonical(SaveSchema.ToPersistedState(s))));
        }

        [Test]
        public void Corrupt_battle_block_is_rejected()
        {
            GameState s = PFix.Fresh();
            s.BattleProgress.Stars["meadow_1"] = 3;
            s.BattleProgress.Wins = 1;
            string text = SaveSchema.Serialize(s, PFix.T0);
            Assert.That(SaveFile.Parse(text.Replace("\"meadow_1\":3", "\"meadow_1\":9")).Ok, Is.False);
            Assert.That(SaveFile.Parse(text.Replace("\"meadow_1\":3", "\"nowhere\":3")).Ok, Is.False);
        }

        [Test]
        public void Dragon_skill_data_round_trips_and_absent_block_means_defaults()
        {
            GameState s = PFix.Fresh();
            string uid = s.Dragons[0].Uid;
            Assert.That(GameStateJson.ToJson(s).ContainsKey("dragonSkills"), Is.False);
            s.DragonSkills[uid] = new DragonSkillState { Ranks = new[] { 1, 2, 1, 1 }, InheritedElemental = "crystal_shield" };
            string text = SaveSchema.Serialize(s, PFix.T0);
            ParseResult r = SaveFile.Parse(text);
            Assert.That(r.Ok, Is.True, r.ToString());
            DragonSkillState back = r.Save.State.DragonSkills[uid];
            Assert.That((back.RankOf(DragonSkillSlot.Elemental), back.InheritedElemental), Is.EqualTo((2, "crystal_shield")));
            Assert.That(BattleElements.Affinities(r.Save.State,r.Save.State.Dragons[0]),Is.EqualTo(BattleElements.Affinities(s,s.Dragons[0])));
            Assert.That(PFix.Canonical(r.Save.State), Is.EqualTo(PFix.Canonical(SaveSchema.ToPersistedState(s))));
            Assert.That(SaveFile.Parse(text.Replace("\"crystal_shield\"", "\"no_such_skill\"")).Ok, Is.False);
        }
    }
}
