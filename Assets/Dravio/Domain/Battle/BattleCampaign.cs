using System;
using System.Collections.Generic;
using Dravio.Domain.Catalog;

namespace Dravio.Domain.Battle
{
    /// <summary>Một rồng đối thủ PvE (bất biến). Không phải rồng trong kho: dựng từ catalog loài.</summary>
    public sealed class BattleOpponentDef
    {
        internal BattleOpponentDef(string speciesId, int level, int powerPercent, Personality personality = Personality.Calm)
        {
            SpeciesId = speciesId; Level = level; PowerPercent = powerPercent; Personality = personality;
        }
        public string SpeciesId { get; }
        /// <summary>Cấp rồng 5–30 (U8.2), quyết định chỉ số và ô kỹ năng.</summary>
        public int Level { get; }
        /// <summary>% sức mạnh so với rồng cùng loài của người chơi (Normal, gắn bó 0).</summary>
        public int PowerPercent { get; }
        public Personality Personality { get; }

        public BattleUnitSpec ToSpec() =>
            new BattleUnitSpec(SpeciesId, null, BattleStatRules.Compute(SpeciesCatalog.Get(SpeciesId), Level, MutationType.Normal, Personality, PowerPercent), Level);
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
        // U8.2: đối thủ có cấp rồng theo màn (meadow Lv 5–10, ocean 11–16, sky 17–22), khớp trần cấp rồng theo cấp người chơi.
        // Ở cùng cấp, độ hiếm chỉ nhân phần tăng theo cấp, nên sức mạnh trùm được nâng ×1,1 (so với U7.1) để đội cùng cấp nhưng độ hiếm thấp hơn vẫn thua.
        private static readonly int[] StageLevels = { 5, 6, 7, 8, 10, 11, 12, 13, 14, 16, 17, 18, 19, 20, 22 };
        public static int OpponentLevel(int stageIndex) => StageLevels[stageIndex];
        private static BattleOpponentDef O(int stageIndex, string id, int p, Personality pe = Personality.Calm) => new BattleOpponentDef(id, StageLevels[stageIndex], p, pe);

        private static readonly BattleStageDef[] Stages =
        {
            // Đồng cỏ — học khắc hệ với rồng thường.
            new BattleStageDef("meadow_1", "meadow", 0, BattleAiLevel.Rookie, 40, new[] { O(0, "sprout", 70) }),
            new BattleStageDef("meadow_2", "meadow", 1, BattleAiLevel.Rookie, 60, new[] { O(1, "sprout", 75), O(1, "emberling", 75, Personality.Playful) }),
            new BattleStageDef("meadow_3", "meadow", 2, BattleAiLevel.Rookie, 90, new[] { O(2, "emberling", 80), O(2, "zephyr", 80, Personality.Playful), O(2, "sprout", 80) }),
            new BattleStageDef("meadow_4", "meadow", 3, BattleAiLevel.Adept, 130, new[] { O(3, "magma", 85), O(3, "blossom", 85, Personality.Curious), O(3, "sprout", 90, Personality.Shy) }),
            new BattleStageDef("meadow_5", "meadow", 4, BattleAiLevel.Adept, 220, new[] { O(4, "amberhorn", 94), O(4, "magma", 99, Personality.Curious), O(4, "sparkwing", 99, Personality.Playful) }, boss: true),
            // Biển — đối thủ Nước / Thiên nhiên.
            new BattleStageDef("ocean_1", "ocean", 5, BattleAiLevel.Adept, 160, new[] { O(5, "droplet", 95), O(5, "droplet", 95, Personality.Playful), O(5, "mossback", 90) }),
            new BattleStageDef("ocean_2", "ocean", 6, BattleAiLevel.Adept, 200, new[] { O(6, "steamdrake", 95), O(6, "frostfin", 95, Personality.Playful), O(6, "droplet", 100, Personality.Shy) }),
            new BattleStageDef("ocean_3", "ocean", 7, BattleAiLevel.Adept, 250, new[] { O(7, "mossback", 90, Personality.Shy), O(7, "frostfin", 90), O(7, "steamdrake", 90, Personality.Curious) }),
            new BattleStageDef("ocean_4", "ocean", 8, BattleAiLevel.Master, 320, new[] { O(8, "leviathan", 85), O(8, "mossback", 95), O(8, "frostfin", 95, Personality.Playful) }),
            new BattleStageDef("ocean_5", "ocean", 9, BattleAiLevel.Master, 500, new[] { O(9, "gaia", 94), O(9, "leviathan", 99, Personality.Curious), O(9, "steamdrake", 105) }, boss: true),
            // Bầu trời — rồng có cánh, nhanh.
            new BattleStageDef("sky_1", "sky", 10, BattleAiLevel.Adept, 350, new[] { O(10, "zephyr", 120, Personality.Playful), O(10, "sparkwing", 115), O(10, "blossom", 115) }),
            new BattleStageDef("sky_2", "sky", 11, BattleAiLevel.Master, 420, new[] { O(11, "blossom", 110, Personality.Shy), O(11, "sparkwing", 110, Personality.Curious), O(11, "frostfin", 110) }),
            new BattleStageDef("sky_3", "sky", 12, BattleAiLevel.Master, 500, new[] { O(12, "solaris", 105), O(12, "zephyr", 115, Personality.Playful), O(12, "blossom", 110) }),
            new BattleStageDef("sky_4", "sky", 13, BattleAiLevel.Master, 650, new[] { O(13, "aurorawing", 106), O(13, "solaris", 110, Personality.Curious), O(13, "sparkwing", 115) }),
            new BattleStageDef("sky_5", "sky", 14, BattleAiLevel.Master, 1000, new[] { O(14, "celestia", 108), O(14, "aurorawing", 112), O(14, "solaris", 112, Personality.Playful) }, boss: true),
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
