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
    /// Bảng khắc hệ vòng 4: Nước &gt; Lửa &gt; Thiên nhiên &gt; Trời &gt; Nước. Hệ đối diện trong vòng là trung tính.
    /// Hệ số theo DRAVIO_DRAGON_SKILLS_SPEC §2.1: khắc 120 %, bị khắc 85 %.
    /// </summary>
    public static class ElementChart
    {
        public const int StrongPercent = 120;
        public const int WeakPercent = 85;

        /// <summary>Hệ mà <paramref name="attacker"/> khắc (mỗi hệ khắc đúng một hệ và bị đúng một hệ khắc).</summary>
        public static ElementType Beats(ElementType attacker)
        {
            switch (attacker)
            {
                case ElementType.Water: return ElementType.Fire;
                case ElementType.Fire: return ElementType.Nature;
                case ElementType.Nature: return ElementType.Sky;
                default: return ElementType.Water;
            }
        }

        /// <summary>% của một hệ phòng thủ.</summary>
        public static int PercentVs(ElementType attack, ElementType defender) =>
            Beats(attack) == defender ? StrongPercent : Beats(defender) == attack ? WeakPercent : 100;

        /// <summary>Áp hệ số lên sát thương: rồng hai hệ nhân lần lượt từng hệ, mỗi lần chia nguyên cho 100.</summary>
        public static long Apply(long damage, ElementType attack, IReadOnlyList<ElementType> defender)
        {
            foreach (ElementType d in defender) damage = damage * PercentVs(attack, d) / 100;
            return damage;
        }

        /// <summary>-1 bị khắc, 0 trung tính, +1 khắc (theo hệ số gộp).</summary>
        public static int Effectiveness(ElementType attack, IReadOnlyList<ElementType> defender)
        {
            long v = Apply(10_000, attack, defender);
            return v > 10_000 ? 1 : v < 10_000 ? -1 : 0;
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
