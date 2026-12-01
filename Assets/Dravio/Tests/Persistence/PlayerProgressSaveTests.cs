using System.Collections.Generic;
using Dravio.Domain;
using Dravio.Domain.Biology;
using Dravio.Domain.Progression;
using Dravio.Persistence.Json;
using Dravio.Persistence.Schema;
using Dravio.Persistence.Tests.Support;
using NUnit.Framework;

namespace Dravio.Persistence.Tests
{
    /// <summary>U8.1 — khối tùy chọn "playerProgress": không nâng Schema v10, save cũ không có khối vẫn nạp được (Lv 1).</summary>
    public sealed class PlayerProgressSaveTests
    {
        private static GameState Played()
        {
            GameState s = PFix.Fresh();
            string uid = s.Dragons[0].Uid;
            PlayerProgress p = s.PlayerProgress;
            p.TotalXp = 1234;
            p.Counters[ProgressCounters.Feeds] = 61;
            p.Counters[ProgressCounters.Research] = 4;
            p.AchievementStars["STAR_WARM_HANDS"] = 2;
            p.AchievementStars["STAR_EGG_KEEPER"] = 1;
            p.StoryClaimed.Add("STORY_01_FIRST_HEARTBEAT");
            p.StoryClaimed.Add("STORY_02_WARM_MEAL");
            p.Daily.Day = "2026-11-01";
            p.Daily.TaskIds.AddRange(new[] { "DAILY_FEED_4", "DAILY_PET_2", "DAILY_OBSERVE_2" });
            p.Daily.Baseline[ProgressCounters.Feeds] = 57;
            p.Daily.Claimed.Add("DAILY_FEED_4");
            p.Dragons[uid] = new DragonLevelState { Level = 9, FeedStep = 3 };
            p.HabitatTiers["origin_meadow"] = 2;
            s.Dragons[0].Bond = 85;
            return s;
        }

        [Test]
        public void SaveLoad_RoundTrip_PreservesPlayerXpQuestsAndDragonStats()
        {
            GameState s = Played();
            DragonStatsSnapshot before = DragonStatRules.Compute(s, s.Dragons[0]);
            ParseResult r = SaveFile.Parse(SaveSchema.Serialize(s, PFix.T0));
            Assert.That(r.Ok, Is.True, r.ToString());
            GameState back = r.Save.State;
            Assert.That(back.SchemaVersion, Is.EqualTo(10), "không nâng Schema");
            PlayerProgress p = back.PlayerProgress;
            Assert.That((p.TotalXp, PlayerLevels.LevelOf(back)), Is.EqualTo((1234L, 5)));
            Assert.That((p.Counter(ProgressCounters.Feeds), p.Counter(ProgressCounters.Research)), Is.EqualTo((61L, 4L)));
            Assert.That((StarAchievements.StarsOf(back, "STAR_WARM_HANDS"), StarAchievements.StarsOf(back, "STAR_EGG_KEEPER")), Is.EqualTo((2, 1)));
            Assert.That(p.StoryClaimed, Is.EqualTo(new[] { "STORY_01_FIRST_HEARTBEAT", "STORY_02_WARM_MEAL" }));
            Assert.That((p.Daily.Day, p.Daily.TaskIds.Count, p.Daily.Claimed[0], p.Daily.Baseline[ProgressCounters.Feeds], p.Daily.ChestClaimed),
                Is.EqualTo(("2026-11-01", 3, "DAILY_FEED_4", 57L, false)));
            Assert.That(p.HabitatTierOf("origin_meadow"), Is.EqualTo(2));
            Assert.That(DragonStatRules.Compute(back, back.Dragons[0]), Is.EqualTo(before));
            Assert.That(before.Level, Is.EqualTo(9));
            Assert.That(PFix.Canonical(back), Is.EqualTo(PFix.Canonical(SaveSchema.ToPersistedState(s))), "byte-for-byte");
        }

        [Test]
        public void Fresh_save_has_no_block_and_old_saves_start_at_level_1()
        {
            GameState s = PFix.Fresh();
            Assert.That(GameStateJson.ToJson(s).ContainsKey("playerProgress"), Is.False);
            ParseResult r = SaveFile.Parse(SaveSchema.Serialize(s, PFix.T0));
            Assert.That(r.Ok, Is.True, r.ToString());
            Assert.That(r.Save.State.PlayerProgress.IsEmpty, Is.True);
            Assert.That(PlayerLevels.LevelOf(r.Save.State), Is.EqualTo(1));
        }

        /// <summary>Đọc trạng thái đã chỉnh qua bộ đọc khối (bỏ qua checksum của lớp save, vốn đã chặn mọi sửa tay).</summary>
        private static (GameState state, List<string> errors) Read(string from, string to)
        {
            string json = JsonWriter.Stringify(GameStateJson.ToJson(Played()));
            Assert.That(json, Does.Contain(from));
            var errors = new List<string>();
            GameState st = GameStateJson.FromJson((JsonObject)JsonParser.Parse(json.Replace(from, to)), errors);
            return (st, errors);
        }

        [Test]
        public void Corrupt_block_is_rejected_and_unknown_ids_are_dropped()
        {
            Assert.That(Read("\"STAR_WARM_HANDS\":2", "\"STAR_WARM_HANDS\":7").errors, Has.Some.StartsWith("playerProgress"));
            Assert.That(Read("\"level\":9", "\"level\":31").errors, Has.Some.StartsWith("playerProgress"));
            Assert.That(Read("\"feedStep\":3", "\"feedStep\":4").errors, Has.Some.StartsWith("playerProgress"));
            Assert.That(Read("\"xp\":1234", "\"xp\":-1").errors, Has.Some.StartsWith("playerProgress"));
            var (renamed, errs) = Read("\"STAR_EGG_KEEPER\":1", "\"STAR_GONE\":1");
            Assert.That(errs, Is.Empty);
            Assert.That(renamed.PlayerProgress.AchievementStars.ContainsKey("STAR_GONE"), Is.False);
            var (skipped, errs2) = Read("\"STORY_01_FIRST_HEARTBEAT\",", "\"STORY_99\",");
            Assert.That(errs2, Is.Empty);
            Assert.That(skipped.PlayerProgress.StoryClaimed, Is.Empty, "nhiệm vụ chương phải là tiền tố của catalog");
        }

        [Test]
        public void Pending_reward_choices_round_trip_and_are_absent_by_default()
        {
            GameState s = Played();
            Assert.That(((JsonObject)GameStateJson.ToJson(s).Get("playerProgress")).Get("rewardChoices"), Is.Null, "not written when empty");
            s.PlayerProgress.RewardChoices.Add(RewardChoiceRules.DailyKey("2026-12-01"));
            s.PlayerProgress.RewardChoices.Add(RewardChoiceRules.StoryKey("STORY_02_WARM_MEAL"));
            string text = JsonWriter.Stringify(GameStateJson.ToJson(s));
            Assert.That(text, Does.Contain("\"rewardChoices\":[\"daily:2026-12-01\",\"story:STORY_02_WARM_MEAL\"]"));
            var errors = new List<string>();
            GameState back = GameStateJson.FromJson((JsonObject)JsonParser.Parse(text), errors);
            Assert.That(errors, Is.Empty);
            Assert.That(back.PlayerProgress.RewardChoices, Is.EqualTo(s.PlayerProgress.RewardChoices));
            Assert.That(Read("\"xp\":1234", "\"xp\":1234,\"rewardChoices\":[\"gift:x\"]").errors, Has.Some.StartsWith("playerProgress.rewardChoices"));
            Assert.That(Read("\"xp\":1234", "\"xp\":1234,\"rewardChoices\":[\"daily:a\",\"daily:a\"]").errors, Has.Some.StartsWith("playerProgress.rewardChoices"));
        }

        [Test]
        public void Food_and_bond_rules_round_trip_and_default_when_absent()
        {
            GameState s = Played();
            s.PlayerProgress.Food = 7;
            s.PlayerProgress.BondRules = BondRuleSet.TypeScript;
            JsonObject json = GameStateJson.ToJson(s);
            string text = JsonWriter.Stringify(json);
            Assert.That(text, Does.Contain("\"food\":7").And.Contain("\"bondRules\":\"ts\""));
            var errors = new List<string>();
            GameState back = GameStateJson.FromJson((JsonObject)JsonParser.Parse(text), errors);
            Assert.That(errors, Is.Empty);
            Assert.That((back.PlayerProgress.Food, back.PlayerProgress.BondRules), Is.EqualTo((7L, BondRuleSet.TypeScript)));

            // Save U8.1 (không có hai trường): nhận gói khởi đầu 60 và luật Cozy.
            string old = JsonWriter.Stringify(GameStateJson.ToJson(Played()));
            var oldBlock = (JsonObject)GameStateJson.ToJson(Played()).Get("playerProgress");
            Assert.That(oldBlock.Get("food") == null && oldBlock.Get("bondRules") == null, Is.True, "mặc định không ghi");
            GameState oldBack = GameStateJson.FromJson((JsonObject)JsonParser.Parse(old), errors);
            Assert.That(errors, Is.Empty);
            Assert.That((oldBack.PlayerProgress.Food, oldBack.PlayerProgress.BondRules), Is.EqualTo((FoodRules.StarterFood, BondRuleSet.Cozy)));

            Assert.That(Read("\"xp\":1234", "\"xp\":1234,\"food\":-3").errors, Has.Some.StartsWith("playerProgress.food"));
            Assert.That(Read("\"xp\":1234", "\"xp\":1234,\"bondRules\":\"x\"").errors, Has.Some.StartsWith("playerProgress.bondRules"));
        }

        [Test]
        public void Research_done_round_trips_in_catalog_order_and_drops_unknown_ids()
        {
            GameState s = Played();
            s.PlayerProgress.ResearchDone.Add("R_ANCIENT_STREAM");
            string text = JsonWriter.Stringify(GameStateJson.ToJson(s));
            Assert.That(text, Does.Contain("\"researchDone\":[\"R_ANCIENT_STREAM\"]"));
            var errors = new List<string>();
            GameState back = GameStateJson.FromJson((JsonObject)JsonParser.Parse(text.Replace("[\"R_ANCIENT_STREAM\"]", "[\"R_GONE\",\"R_ANCIENT_STREAM\"]")), errors);
            Assert.That(errors, Is.Empty);
            Assert.That(back.PlayerProgress.ResearchDone, Is.EqualTo(new[] { "R_ANCIENT_STREAM" }));
            Assert.That(JsonWriter.Stringify(GameStateJson.ToJson(Played())), Does.Not.Contain("researchDone"));
        }

        [Test]
        public void CozyExtras_RadiantPropsAndFocus_RoundTripInsidePlayerProgress()
        {
            GameState s = Played();
            string uid = s.Dragons[0].Uid;
            PlayerProgress p = s.PlayerProgress;
            p.Radiant.Add(uid);
            p.IslandProps.Add(new IslandPropPlacement("DEC_StoneLantern", 1500, 250, -2000, 45));
            p.IslandProps.Add(new IslandPropPlacement("DEC_AbyssLamp", -500, 0, 3000, 315));
            p.Focus.StartedAtMs = PFix.T0 - 60000;
            p.Focus.Day = "2026-11-01";
            p.Focus.RewardedToday = 2;
            p.Focus.Completed = 7;
            p.ClearedVeils.Add("gate_Act2A_CoastalMangrove");
            ParseResult r = SaveFile.Parse(SaveSchema.Serialize(s, PFix.T0));
            Assert.That(r.Ok, Is.True, r.ToString());
            GameState back = r.Save.State;
            Assert.That(back.SchemaVersion, Is.EqualTo(10), "không nâng Schema");
            PlayerProgress q = back.PlayerProgress;
            Assert.That(q.IsRadiant(uid), Is.True);
            Assert.That(q.ClearedVeils, Is.EqualTo(new[] { "gate_Act2A_CoastalMangrove" }), "cleared cloud veils survive a restart");
            Assert.That(q.IslandProps, Is.EqualTo(p.IslandProps));
            Assert.That((q.Focus.StartedAtMs, q.Focus.Day, q.Focus.RewardedToday, q.Focus.Completed), Is.EqualTo((PFix.T0 - 60000, "2026-11-01", 2, 7L)));
            Assert.That(DragonStatRules.Compute(back, back.Dragons[0]).HarvestPerCycle, Is.EqualTo(DragonStatRules.Compute(s, s.Dragons[0]).HarvestPerCycle));

            // Save không có ba khối vẫn đọc ra mặc định; uid / prop lạ bị bỏ qua.
            string json = JsonWriter.Stringify(GameStateJson.ToJson(s)).Replace("\"DEC_AbyssLamp\"", "\"DEC_Removed\"").Replace("\"radiant\":[\"" + uid, "\"radiant\":[\"drg-gone\",\"" + uid);
            var errors = new List<string>();
            GameState again = GameStateJson.FromJson((JsonObject)JsonParser.Parse(json), errors);
            Assert.That(errors, Is.Empty);
            Assert.That(again.PlayerProgress.IslandProps.Count, Is.EqualTo(1));
            Assert.That(again.PlayerProgress.Radiant, Is.EqualTo(new[] { uid }));
            Assert.That(JsonWriter.Stringify(GameStateJson.ToJson(Played()).Get("playerProgress")), Does.Not.Contain("islandProps").And.Not.Contain("radiant").And.Not.Contain("focus").And.Not.Contain("clearedVeils"));
        }
    }
}
