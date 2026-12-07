using System;
using System.Collections.Generic;
using Dravio.Domain.Catalog;

namespace Dravio.Domain.Battle
{
    /// <summary>Bốn ô kỹ năng (DRAVIO_DRAGON_SKILLS_SPEC §1). Giá trị số là chỉ số ô trong <see cref="DragonSkillState.Ranks"/>.</summary>
    public enum DragonSkillSlot { Basic = 0, Elemental = 1, Signature = 2, SanctuaryPassive = 3 }

    /// <summary>Mục tiêu người chơi chọn (SingleEnemy / SingleAlly) hoặc tự động.</summary>
    public enum SkillTargetMode { SingleEnemy, AllEnemies, SingleAlly, AllAllies, Self }

    /// <summary>Sáu hiệu ứng trạng thái chuẩn (spec §2.2).</summary>
    public enum StatusEffectType { WarmBurn, CrystalShield, Tailwind, Undertow, EmberFocus, Cleanse, SteamWeakness }

    /// <summary>
    /// Một kỹ năng (bất biến). Kỹ năng chủ động mô tả bằng các trường tác dụng ghép lại; ô nội tại chỉ dùng
    /// <see cref="PassiveBonusPercent"/> / <see cref="PassiveElderBonusPercent"/>. ID ổn định: ghi trong save (kỹ năng thừa kế) và replay.
    /// Khóa i18n: <c>battle.skill.&lt;id&gt;</c>.
    /// </summary>
    public sealed class DragonSkillDefinition
    {
        internal DragonSkillDefinition(string id, ElementType element, DragonSkillSlot slot, SkillTargetMode target, int cooldown, int power = 0)
        {
            SkillId = id; Element = element; Slot = slot; TargetMode = target; CooldownTurns = cooldown; PowerPercent = power;
            UnlockLevel = DragonSkillCatalog.UnlockLevel(slot);
        }

        public string SkillId { get; }
        /// <summary>Hệ của đòn và của bộ kỹ năng chứa nó.</summary>
        public ElementType Element { get; }
        public DragonSkillSlot Slot { get; }
        public SkillTargetMode TargetMode { get; }
        /// <summary>Cấp rồng mở ô: 1 / 5 / 10 / 15.</summary>
        public int UnlockLevel { get; }
        /// <summary>Sau khi dùng, khóa đúng N lượt kế tiếp của chính rồng đó.</summary>
        public int CooldownTurns { get; }
        /// <summary>% Công lên mọi địch trúng đòn (0 = không gây sát thương).</summary>
        public int PowerPercent { get; }
        /// <summary>Chỉ Ô 1: sát thương dao động 95–105 %.</summary>
        public bool Varies => Slot == DragonSkillSlot.Basic;
        /// <summary>% Thủ của mục tiêu bị bỏ qua.</summary>
        public int DefenseIgnorePercent { get; internal set; }
        /// <summary>Cộng thêm % sát thương khi Tốc bản thân cao hơn mục tiêu.</summary>
        public int FasterBonusPercent { get; internal set; }
        /// <summary>Gắn lên mọi địch trúng đòn.</summary>
        public StatusEffectType? EnemyStatus { get; internal set; }
        public StatusEffectType? SelfStatus { get; internal set; }
        public StatusEffectType? AllAlliesStatus { get; internal set; }
        /// <summary>Hồi % sức bền tối đa cho mọi đồng đội còn đứng (kể cả bản thân).</summary>
        public int AllAlliesHealPercent { get; internal set; }
        /// <summary>SingleAlly: hồi % sức bền tối đa của mục tiêu.</summary>
        public int TargetHealPercent { get; internal set; }
        /// <summary>SingleAlly: xóa 1 debuff gần nhất (trước khi hồi).</summary>
        public bool TargetCleanse { get; internal set; }
        /// <summary>SingleAlly: khiên bằng % sức bền tối đa của người tạo khiên.</summary>
        public int TargetShieldPercent { get; internal set; }
        /// <summary>Giảm số lượt hồi chiêu đang đếm của mọi đồng đội khác.</summary>
        public int AlliesCooldownReduce { get; internal set; }
        /// <summary>Ô 4: % lợi ích từ cấp 15 / từ cấp 20 (Elder).</summary>
        public int PassiveBonusPercent { get; internal set; }
        public int PassiveElderBonusPercent { get; internal set; }
        /// <summary>Ô 4: hệ thống được hưởng (khóa ổn định: "nest-steps", "expedition-time", "harvest", "breeding-rare").</summary>
        public string PassiveTarget { get; internal set; }

        public bool IsActive => Slot != DragonSkillSlot.SanctuaryPassive;
        public string NameKey => "battle.skill." + SkillId;
    }

    /// <summary>Kỹ năng một rồng đang mang ở một ô.</summary>
    public readonly struct DragonSkillInstance
    {
        public DragonSkillInstance(DragonSkillDefinition def, int rank, bool inherited)
        {
            Definition = def ?? throw new ArgumentNullException(nameof(def));
            Rank = Math.Max(DragonSkillCatalog.MinRank, Math.Min(DragonSkillCatalog.MaxRank, rank));
            IsInherited = inherited;
        }
        public DragonSkillDefinition Definition { get; }
        public string SkillId => Definition.SkillId;
        public DragonSkillSlot Slot => Definition.Slot;
        /// <summary>1..5.</summary>
        public int Rank { get; }
        public bool IsInherited { get; }
        /// <summary>RankMult = 100 + (Rank − 1) × 12.</summary>
        public int RankMultPercent => DragonSkillCatalog.RankMultPercent(Rank);
    }

    /// <summary>
    /// Catalog kỹ năng theo HỆ CHIẾN ĐẤU (U7.2). Spec mô tả 4 "dòng rồng", mỗi dòng gắn với một hệ:
    /// Lửa = Emberling_Red, Trời (Gió) = Azure_Baby, Nước = Water_Abyss, Tinh Tú = Sky_Astral; Thiên nhiên có bộ riêng (chờ duyệt).
    /// Ô 1, Ô 3, Ô 4 theo hệ đầu; Ô 2 theo hệ cuối (rồng hai hệ) hoặc kỹ năng thừa kế khi lai. Loài thiên thể (Tinh Tú) mang trọn bộ Tinh Tú.
    /// </summary>
    public static class DragonSkillCatalog
    {
        public const int MinRank = 1, MaxRank = 5;

        public static int UnlockLevel(DragonSkillSlot slot)
        {
            switch (slot)
            {
                case DragonSkillSlot.Basic: return 1;
                case DragonSkillSlot.Elemental: return 5;
                case DragonSkillSlot.Signature: return 10;
                default: return 15;
            }
        }

        /// <summary>Cấp rồng tối thiểu để có bậc <paramref name="rank"/> (spec §4.1).</summary>
        public static int RankRequiredLevel(int rank)
        {
            switch (rank)
            {
                case 1: return 1;
                case 2: return 8;
                case 3: return 14;
                case 4: return 20;
                case 5: return 26;
                default: throw new ArgumentOutOfRangeException(nameof(rank));
            }
        }

        public static int RankMultPercent(int rank) => 100 + (rank - 1) * 12;

        /// <summary>Cấp mà nội tại mạnh lên (Elder).</summary>
        public const int ElderLevel = 20;

        private static DragonSkillDefinition D(string id, ElementType e, DragonSkillSlot s, SkillTargetMode t, int cd, int power = 0) => new DragonSkillDefinition(id, e, s, t, cd, power);

        private static readonly ElementType Fire = ElementType.Fire, Water = ElementType.Water, Nature = ElementType.Nature, Sky = ElementType.Sky, Astral = ElementType.Astral;
        private const DragonSkillSlot B = DragonSkillSlot.Basic, E = DragonSkillSlot.Elemental, S = DragonSkillSlot.Signature, P = DragonSkillSlot.SanctuaryPassive;

        private static readonly DragonSkillDefinition[] Skills =
        {
            // Lửa — Emberling_Red: tấn công ổn định & ủ trứng.
            D("ember_spark", Fire, B, SkillTargetMode.SingleEnemy, 0, 100),
            new DragonSkillDefinition("ember_breath", Fire, E, SkillTargetMode.SingleEnemy, 2, 150) { EnemyStatus = StatusEffectType.WarmBurn },
            new DragonSkillDefinition("flame_dance", Fire, S, SkillTargetMode.AllEnemies, 4, 135) { SelfStatus = StatusEffectType.EmberFocus },
            new DragonSkillDefinition("nest_warmth", Fire, P, SkillTargetMode.Self, 0) { PassiveBonusPercent = 15, PassiveElderBonusPercent = 25, PassiveTarget = "nest-steps" },
            // Trời (Gió) — Azure_Baby: hỗ trợ tốc độ & thám hiểm.
            D("wing_flap", Sky, B, SkillTargetMode.SingleEnemy, 0, 95),
            new DragonSkillDefinition("gentle_breeze", Sky, E, SkillTargetMode.SingleAlly, 2) { TargetCleanse = true, TargetHealPercent = 30 },
            new DragonSkillDefinition("petal_storm", Sky, S, SkillTargetMode.AllEnemies, 4, 110) { AllAlliesStatus = StatusEffectType.Tailwind },
            new DragonSkillDefinition("wind_friend", Sky, P, SkillTargetMode.Self, 0) { PassiveBonusPercent = 15, PassiveElderBonusPercent = 25, PassiveTarget = "expedition-time" },
            // Nước — Water_Abyss: phòng thủ, kiểm soát & sản lượng.
            D("jade_wave", Water, B, SkillTargetMode.SingleEnemy, 0, 100),
            new DragonSkillDefinition("crystal_shield", Water, E, SkillTargetMode.SingleAlly, 3) { TargetShieldPercent = 35 },
            new DragonSkillDefinition("glow_tide", Water, S, SkillTargetMode.AllEnemies, 4, 125) { EnemyStatus = StatusEffectType.Undertow, AllAlliesHealPercent = 15 },
            new DragonSkillDefinition("abundant_spring", Water, P, SkillTargetMode.Self, 0) { PassiveBonusPercent = 15, PassiveElderBonusPercent = 25, PassiveTarget = "harvest" },
            // Tinh Tú — Sky_Astral: sát thương bùng nổ & lai tạo hiếm.
            new DragonSkillDefinition("meteor_ray", Astral, B, SkillTargetMode.SingleEnemy, 0, 105) { DefenseIgnorePercent = 15 },
            new DragonSkillDefinition("astral_vortex", Astral, E, SkillTargetMode.SingleEnemy, 3, 165) { FasterBonusPercent = 20 },
            new DragonSkillDefinition("star_rain", Astral, S, SkillTargetMode.AllEnemies, 4, 160) { AlliesCooldownReduce = 1 },
            new DragonSkillDefinition("astral_blessing", Astral, P, SkillTargetMode.Self, 0) { PassiveBonusPercent = 10, PassiveElderBonusPercent = 18, PassiveTarget = "breeding-rare" },
            // Thiên nhiên — Đồng Cỏ (spec chưa có dòng này; thiết kế U7.2, chờ duyệt): trói chậm, hồi đội & thức ăn.
            D("vine_lash", Nature, B, SkillTargetMode.SingleEnemy, 0, 100),
            new DragonSkillDefinition("thorn_bind", Nature, E, SkillTargetMode.SingleEnemy, 2, 140) { EnemyStatus = StatusEffectType.Undertow },
            new DragonSkillDefinition("verdant_bloom", Nature, S, SkillTargetMode.AllEnemies, 4, 110) { AllAlliesHealPercent = 20 },
            new DragonSkillDefinition("fertile_meadow", Nature, P, SkillTargetMode.Self, 0) { PassiveBonusPercent = 15, PassiveElderBonusPercent = 25, PassiveTarget = "food-spawn" },
        };

        public static IReadOnlyList<DragonSkillDefinition> All { get; } = Array.AsReadOnly(Skills);

        public static bool TryGet(string id, out DragonSkillDefinition def)
        {
            foreach (DragonSkillDefinition d in Skills) if (d.SkillId == id) { def = d; return true; }
            def = null;
            return false;
        }

        public static DragonSkillDefinition Get(string id) =>
            TryGet(id, out DragonSkillDefinition d) ? d : throw new Core.DomainInvariantException("Unknown skill id: " + id);

        /// <summary>Kỹ năng của hệ <paramref name="element"/> ở ô <paramref name="slot"/>.</summary>
        public static DragonSkillDefinition Of(ElementType element, DragonSkillSlot slot)
        {
            foreach (DragonSkillDefinition d in Skills) if (d.Element == element && d.Slot == slot) return d;
            throw new Core.DomainInvariantException("No skill for " + element + "/" + slot);
        }

        /// <summary>Kỹ năng gốc của loài ở một ô (chưa tính thừa kế). Ô 2 theo hệ cuối (rồng một hệ: hệ chính).</summary>
        public static DragonSkillDefinition NativeSkill(DragonSpecies species, DragonSkillSlot slot)
        {
            IReadOnlyList<ElementType> els = BattleElements.Of(species);
            // Loài thiên thể mang trọn bộ Tinh Tú (dòng Sky_Astral của spec).
            foreach (ElementType x in els) if (x == ElementType.Astral) return Of(ElementType.Astral, slot);
            ElementType e = slot == DragonSkillSlot.Elemental ? els[els.Count - 1] : els[0];
            return Of(e, slot);
        }

        /// <summary>
        /// Bốn ô của một rồng ở cấp <paramref name="level"/>: ô chưa mở là null. <paramref name="inheritedElementalId"/> (nếu có) thay Ô 2.
        /// </summary>
        public static DragonSkillInstance?[] Loadout(DragonSpecies species, int level, DragonSkillState state)
        {
            var o = new DragonSkillInstance?[4];
            for (int i = 0; i < 4; i++)
            {
                var slot = (DragonSkillSlot)i;
                if (level < UnlockLevel(slot)) continue;
                DragonSkillDefinition def = NativeSkill(species, slot);
                bool inherited = false;
                if (slot == DragonSkillSlot.Elemental && state?.InheritedElemental != null && TryGet(state.InheritedElemental, out DragonSkillDefinition inh))
                {
                    def = inh; inherited = true;
                }
                o[i] = new DragonSkillInstance(def, state?.RankOf(slot) ?? MinRank, inherited);
            }
            return o;
        }

        /// <summary>Ô 4: % lợi ích ở cấp <paramref name="level"/> (0 khi chưa mở).</summary>
        public static int PassiveBonusAt(DragonSkillDefinition passive, int level) =>
            passive.Slot != DragonSkillSlot.SanctuaryPassive || level < UnlockLevel(DragonSkillSlot.SanctuaryPassive) ? 0
            : level >= ElderLevel ? passive.PassiveElderBonusPercent : passive.PassiveBonusPercent;
    }

    /// <summary>
    /// (dragonSkills[uid]) Dữ liệu kỹ năng lưu theo rồng: bậc từng ô và kỹ năng Ô 2 thừa kế. Chỉ có mục khi khác mặc định
    /// (bậc 1, không thừa kế); khối JSON tùy chọn, không nâng Schema.
    /// </summary>
    public sealed class DragonSkillState
    {
        /// <summary>(ranks) Bậc 1..5 cho 4 ô theo thứ tự <see cref="DragonSkillSlot"/>.</summary>
        public int[] Ranks { get; set; } = { 1, 1, 1, 1 };
        /// <summary>(inheritedElemental) ID kỹ năng Ô 2 thừa kế từ bố hoặc mẹ; null = kỹ năng gốc.</summary>
        public string InheritedElemental { get; set; }

        public int RankOf(DragonSkillSlot slot) => Ranks != null && (int)slot < Ranks.Length ? Ranks[(int)slot] : DragonSkillCatalog.MinRank;

        public bool IsDefault
        {
            get
            {
                if (InheritedElemental != null) return false;
                foreach (int r in Ranks) if (r != DragonSkillCatalog.MinRank) return false;
                return true;
            }
        }

        public DragonSkillState Clone() => new DragonSkillState { Ranks = (int[])Ranks.Clone(), InheritedElemental = InheritedElemental };
    }
}
