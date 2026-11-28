using System;
using System.Collections.Generic;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;
using Dravio.Domain.Economy;

namespace Dravio.Domain.Battle
{
    /// <summary>
    /// Thi đấu giao hữu theo lượt (U7.1 — IMPLEMENTATION MỚI, không có ở TS). Chỉ số chiến đấu là giá trị DẪN XUẤT từ dữ liệu đã có
    /// (loài, độ hiếm, dáng, giai đoạn, đột biến, gắn bó, tính cách); không lưu trong save. Toàn bộ là số nguyên.
    /// </summary>
    public readonly struct BattleStats : IEquatable<BattleStats>
    {
        public BattleStats(int stamina, int attack, int defense, int speed)
        {
            Stamina = stamina; Attack = attack; Defense = defense; Speed = speed;
        }

        /// <summary>Sức bền tối đa. Về 0 = "mệt, rời sân" (không bị thương, không đụng Vitals).</summary>
        public int Stamina { get; }
        public int Attack { get; }
        public int Defense { get; }
        public int Speed { get; }

        public bool Equals(BattleStats o) => Stamina == o.Stamina && Attack == o.Attack && Defense == o.Defense && Speed == o.Speed;
        public override bool Equals(object obj) => obj is BattleStats o && Equals(o);
        public override int GetHashCode() => ((Stamina * 397 ^ Attack) * 397 ^ Defense) * 397 ^ Speed;
        public override string ToString() => "HP" + Stamina + "/ATK" + Attack + "/DEF" + Defense + "/SPD" + Speed;
    }

    /// <summary>
    /// Khắc hệ theo DRAVIO_DRAGON_SKILLS_SPEC §2.1 (U7.2): vòng 3 nhóm Lửa/Thiên nhiên (Đồng Cỏ) → Trời (Gió) → Nước → Lửa/Thiên nhiên.
    /// Khắc 120 %, bị khắc 85 %, còn lại 100 %. Tinh Tú (Astral) gây 110 % lên mọi hệ và nhận 110 % từ mọi hệ.
    /// </summary>
    public static class ElementChart
    {
        public const int StrongPercent = 120;
        public const int WeakPercent = 85;
        public const int AstralPercent = 110;

        private static int Group(ElementType e) => e == ElementType.Fire || e == ElementType.Nature ? 0 : e == ElementType.Sky ? 1 : 2;

        /// <summary>Hệ (không phải Tinh Tú) <paramref name="attack"/> khắc <paramref name="defender"/>.</summary>
        public static bool IsStrong(ElementType attack, ElementType defender) =>
            attack != ElementType.Astral && defender != ElementType.Astral && (Group(attack) + 1) % 3 == Group(defender);

        /// <summary>% của một hệ phòng thủ, không tính Tinh Tú.</summary>
        public static int PercentVs(ElementType attack, ElementType defender)
        {
            if (attack == ElementType.Astral || defender == ElementType.Astral) return 100;
            return IsStrong(attack, defender) ? StrongPercent : IsStrong(defender, attack) ? WeakPercent : 100;
        }

        /// <summary>
        /// Áp hệ số lên sát thương, chia nguyên sau mỗi lần nhân: đòn Tinh Tú ×110 % một lần (thay cho vòng khắc); đòn hệ khác nhân lần lượt
        /// từng hệ thường của mục tiêu; mục tiêu mang Tinh Tú nhận thêm ×110 % một lần.
        /// </summary>
        public static long Apply(long damage, ElementType attack, IReadOnlyList<ElementType> defender)
        {
            bool astralDefender = false;
            if (attack == ElementType.Astral) damage = damage * AstralPercent / 100;
            foreach (ElementType d in defender)
            {
                if (d == ElementType.Astral) { astralDefender = true; continue; }
                damage = damage * PercentVs(attack, d) / 100;
            }
            if (astralDefender) damage = damage * AstralPercent / 100;
            return damage;
        }

        /// <summary>-1 bị khắc, 0 trung tính, +1 khắc (theo hệ số gộp).</summary>
        public static int Effectiveness(ElementType attack, IReadOnlyList<ElementType> defender)
        {
            long v = Apply(10_000, attack, defender);
            return v > 10_000 ? 1 : v < 10_000 ? -1 : 0;
        }
    }

    /// <summary>
    /// Hệ chiến đấu của loài = hệ gốc trong catalog + Tinh Tú với 3 loài thiên thể (U7.2). Hệ gốc không đổi để luật lai và parity TS giữ nguyên.
    /// </summary>
    public static class BattleElements
    {
        public static readonly IReadOnlyList<string> AstralSpecies = Array.AsReadOnly(new[] { "solaris", "celestia", "aurorawing" });

        public static IReadOnlyList<ElementType> Of(DragonSpecies sp)
        {
            foreach (string id in AstralSpecies)
                if (id == sp.Id)
                {
                    var l = new List<ElementType>(sp.Elements) { ElementType.Astral };
                    return l.AsReadOnly();
                }
            return sp.Elements;
        }
    }

    /// <summary>Công thức chỉ số. Mọi bảng là hằng số công khai để UI / test đọc, không suy diễn lại.</summary>
    public static class BattleStatRules
    {
        /// <summary>Ngân sách chỉ số theo độ hiếm (Adult, Normal, gắn bó 0).</summary>
        public static int RarityBudget(Rarity r)
        {
            switch (r)
            {
                case Rarity.Common: return 100;
                case Rarity.Rare: return 125;
                case Rarity.Epic: return 155;
                default: return 190;
            }
        }

        /// <summary>Phân bổ theo dáng, % của ngân sách: (sức bền, công, thủ, tốc). Sức bền nhân thêm <see cref="StaminaScale"/>.</summary>
        public static (int hp, int atk, int def, int spd) BodyProfile(BodyStyle b)
        {
            switch (b)
            {
                case BodyStyle.Round: return (120, 90, 100, 90);
                case BodyStyle.Serpent: return (100, 120, 90, 100);
                case BodyStyle.Winged: return (90, 105, 85, 125);
                default: return (105, 105, 120, 75); // Horned
            }
        }

        public const int StaminaScale = 3;

        /// <summary>% theo giai đoạn. Baby không thi đấu (0).</summary>
        public static int StagePercent(GrowthStage s) => s == GrowthStage.Adult ? 100 : s == GrowthStage.Juvenile ? 75 : 0;

        /// <summary>% cộng thêm theo đột biến.</summary>
        public static int MutationBonusPercent(MutationType m)
        {
            switch (m)
            {
                case MutationType.Crystal: return 4;
                case MutationType.Golden: return 8;
                case MutationType.Prismatic: return 12;
                default: return 0;
            }
        }

        /// <summary>Gắn bó 0–100 → +0…+10 %.</summary>
        public static int BondBonusPercent(int bond) => Math.Max(0, Math.Min(CareRules.BondMax, bond)) / 10;

        /// <summary>Tính cách lệch nhẹ một chỉ số (+5 %).</summary>
        public const int PersonalityBonusPercent = 5;

        /// <summary>
        /// Chỉ số của một rồng. <paramref name="powerPercent"/> = 100 cho rồng của người chơi; màn PvE dùng để chỉnh độ khó đối thủ.
        /// </summary>
        public static BattleStats Compute(DragonSpecies species, GrowthStage stage, MutationType mutation, int bond, Personality personality, int powerPercent = 100)
        {
            if (species == null) throw new ArgumentNullException(nameof(species));
            int stagePct = StagePercent(stage);
            if (stagePct == 0) throw new DomainInvariantException("Baby dragons do not battle");
            long budget = RarityBudget(species.Rarity);
            (int hp, int atk, int def, int spd) p = BodyProfile(species.BodyStyle);
            // tổng hệ số (phần vạn nhân phần trăm): budget × stage% × (100 + đột biến + gắn bó)% × power%
            long scale = (long)stagePct * (100 + MutationBonusPercent(mutation) + BondBonusPercent(bond)) * powerPercent; // ×1e6
            int Stat(int profilePct, bool boosted, int extra = 1)
            {
                long v = budget * profilePct * extra * scale / 100L / 1_000_000L;
                if (boosted) v = v * (100 + PersonalityBonusPercent) / 100;
                return (int)Math.Max(1, v);
            }
            return new BattleStats(
                Stat(p.hp, personality == Personality.Shy, StaminaScale),
                Stat(p.atk, personality == Personality.Curious),
                Stat(p.def, personality == Personality.Calm),
                Stat(p.spd, personality == Personality.Playful));
        }

        public static BattleStats Compute(DragonState d)
        {
            DragonSpecies sp = SpeciesCatalog.Get(d.SpeciesId);
            return Compute(sp, EconomyRates.GrowthStageOf(d.XpSec, sp), d.Mutation, d.Bond, d.Personality);
        }
    }
}
