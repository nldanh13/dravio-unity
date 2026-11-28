using System;
using System.Collections.Generic;
using Dravio.Domain.Catalog;

namespace Dravio.Domain.Battle
{
    /// <summary>Một rồng đối thủ PvE (bất biến). Không phải rồng trong kho: dựng từ catalog loài.</summary>
    public sealed class BattleOpponentDef
    {
        internal BattleOpponentDef(string speciesId, GrowthStage stage, int powerPercent, Personality personality = Personality.Calm)
        {
            SpeciesId = speciesId; Stage = stage; PowerPercent = powerPercent; Personality = personality;
        }
        public string SpeciesId { get; }
        public GrowthStage Stage { get; }
        /// <summary>% sức mạnh so với rồng cùng loài của người chơi (Normal, gắn bó 0).</summary>
        public int PowerPercent { get; }
        public Personality Personality { get; }

        public BattleUnitSpec ToSpec() =>
            new BattleUnitSpec(SpeciesId, null, BattleStatRules.Compute(SpeciesCatalog.Get(SpeciesId), Stage, MutationType.Normal, 0, Personality, PowerPercent),
                BattleLevels.FromStage(Stage));
    }

    /// <summary>Một màn PvE. ID ổn định (lưu trong save).</summary>
    public sealed class BattleStageDef
    {
        internal BattleStageDef(string id, string chapterId, int index, BattleAiLevel ai, long firstClearG, BattleOpponentDef[] opponents, bool boss = false)
        {
            Id = id; ChapterId = chapterId; Index = index; Ai = ai; FirstClearG = firstClearG; Opponents = Array.AsReadOnly(opponents); Boss = boss;
        }
        public string Id { get; }
        /// <summary>"meadow" / "ocean" / "sky".</summary>
        public string ChapterId { get; }
        /// <summary>Vị trí 0..14 trong chiến dịch.</summary>
        public int Index { get; }
        public BattleAiLevel Ai { get; }
        /// <summary>Vàng (G nguyên) khi thắng lần đầu. Đánh lại: <see cref="BattleRewardRules.ReplayPercent"/> %.</summary>
        public long FirstClearG { get; }
        public IReadOnlyList<BattleOpponentDef> Opponents { get; }
        public bool Boss { get; }
        public string NameKey => "battle.stage." + Id;

        public IReadOnlyList<BattleUnitSpec> OpponentSpecs()
        {
            var o = new BattleUnitSpec[Opponents.Count];
            for (int i = 0; i < o.Length; i++) o[i] = Opponents[i].ToSpec();
            return o;
        }
    }

    /// <summary>
    /// Chiến dịch PvE "Thi đấu giao hữu": 15 màn, 3 chặng (Đồng cỏ, Biển, Bầu trời), mở lần lượt. Đối thủ là các loài có sẵn trong catalog;
    /// màn cuối mỗi chặng là đối thủ Epic / Legendary. Không thưởng trứng hay loài mới.
    /// </summary>
    public static class BattleCampaign
    {
        private static BattleOpponentDef J(string id, int p, Personality pe = Personality.Calm) => new BattleOpponentDef(id, GrowthStage.Juvenile, p, pe);
        private static BattleOpponentDef A(string id, int p, Personality pe = Personality.Calm) => new BattleOpponentDef(id, GrowthStage.Adult, p, pe);

        private static readonly BattleStageDef[] Stages =
        {
            // Đồng cỏ — học khắc hệ với rồng thường.
            new BattleStageDef("meadow_1", "meadow", 0, BattleAiLevel.Rookie, 40, new[] { J("sprout", 70) }),
            new BattleStageDef("meadow_2", "meadow", 1, BattleAiLevel.Rookie, 60, new[] { J("sprout", 75), J("emberling", 75, Personality.Playful) }),
            new BattleStageDef("meadow_3", "meadow", 2, BattleAiLevel.Rookie, 90, new[] { A("emberling", 80), A("zephyr", 80, Personality.Playful), A("sprout", 80) }),
            new BattleStageDef("meadow_4", "meadow", 3, BattleAiLevel.Adept, 130, new[] { A("magma", 85), A("blossom", 85, Personality.Curious), A("sprout", 90, Personality.Shy) }),
            new BattleStageDef("meadow_5", "meadow", 4, BattleAiLevel.Adept, 220, new[] { A("amberhorn", 85), A("magma", 90, Personality.Curious), A("sparkwing", 90, Personality.Playful) }, boss: true),
            // Biển — đối thủ Nước / Thiên nhiên.
            new BattleStageDef("ocean_1", "ocean", 5, BattleAiLevel.Adept, 160, new[] { A("droplet", 95), A("droplet", 95, Personality.Playful), A("mossback", 90) }),
            new BattleStageDef("ocean_2", "ocean", 6, BattleAiLevel.Adept, 200, new[] { A("steamdrake", 95), A("frostfin", 95, Personality.Playful), A("droplet", 100, Personality.Shy) }),
            new BattleStageDef("ocean_3", "ocean", 7, BattleAiLevel.Adept, 250, new[] { A("mossback", 90, Personality.Shy), A("frostfin", 90), A("steamdrake", 90, Personality.Curious) }),
            new BattleStageDef("ocean_4", "ocean", 8, BattleAiLevel.Master, 320, new[] { A("leviathan", 85), A("mossback", 95), A("frostfin", 95, Personality.Playful) }),
            new BattleStageDef("ocean_5", "ocean", 9, BattleAiLevel.Master, 500, new[] { A("gaia", 95), A("leviathan", 100, Personality.Curious), A("steamdrake", 105) }, boss: true),
            // Bầu trời — rồng có cánh, nhanh.
            new BattleStageDef("sky_1", "sky", 10, BattleAiLevel.Adept, 350, new[] { A("zephyr", 110, Personality.Playful), A("sparkwing", 105), A("blossom", 105) }),
            new BattleStageDef("sky_2", "sky", 11, BattleAiLevel.Master, 420, new[] { A("blossom", 110, Personality.Shy), A("sparkwing", 110, Personality.Curious), A("frostfin", 110) }),
            new BattleStageDef("sky_3", "sky", 12, BattleAiLevel.Master, 500, new[] { A("solaris", 105), A("zephyr", 115, Personality.Playful), A("blossom", 110) }),
            new BattleStageDef("sky_4", "sky", 13, BattleAiLevel.Master, 650, new[] { A("aurorawing", 105), A("solaris", 110, Personality.Curious), A("sparkwing", 115) }),
            new BattleStageDef("sky_5", "sky", 14, BattleAiLevel.Master, 1000, new[] { A("celestia", 104), A("aurorawing", 108), A("solaris", 108, Personality.Playful) }, boss: true),
        };

        public static IReadOnlyList<BattleStageDef> All => Stages;

        public static IReadOnlyList<string> ChapterIds { get; } = Array.AsReadOnly(new[] { "meadow", "ocean", "sky" });

        public static bool TryGet(string id, out BattleStageDef stage)
        {
            foreach (BattleStageDef s in Stages) if (s.Id == id) { stage = s; return true; }
            stage = null;
            return false;
        }

        public static bool IsStageId(string id) => TryGet(id, out _);

        /// <summary>Màn liền trước (null với màn đầu).</summary>
        public static BattleStageDef Previous(BattleStageDef s) => s.Index == 0 ? null : Stages[s.Index - 1];
    }
}
