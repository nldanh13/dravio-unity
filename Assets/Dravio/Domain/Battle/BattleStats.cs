using System;
using System.Collections.Generic;
using Dravio.Domain.Biology;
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

        public const int MaxAffinities=4;

        /// <summary>Ordered, unique attack affinities: biological primary/secondary, Astral, inherited skill.
        /// Inherited affinity is offensive only; native defense and habitat/breeding rules stay unchanged.</summary>
        public static IReadOnlyList<ElementType> Affinities(DragonSpecies sp,DragonSkillState skillState)
        {
            var list=new List<ElementType>(Of(sp));
            if(skillState?.InheritedElemental!=null&&DragonSkillCatalog.TryGet(skillState.InheritedElemental,out var skill)&&
                skill.Slot==DragonSkillSlot.Elemental&&!list.Contains(skill.Element)&&list.Count<MaxAffinities)
                list.Add(skill.Element);
            return list.AsReadOnly();
        }

        public static IReadOnlyList<ElementType> Affinities(GameState s,DragonState d)
            =>Affinities(SpeciesCatalog.Get(d.SpeciesId),DragonSkillProgress.Of(s,d.Uid));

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

    /// <summary>
    /// Công thức chỉ số trận đấu (U8.2): lấy HP/ATK/DEF/SPD từ 6 chỉ số theo CẤP rồng (<see cref="DragonStatRules"/>, Lv 1–30, độ hiếm),
    /// rồi cộng đột biến và tính cách. Sức bền = HP. Rồng ra sân từ Lv <see cref="MinLevel"/> (giai đoạn cấp Juvenile).
    /// Gắn bó không cộng vào chỉ số trận (chỉ vào HARVEST), như spec 6 chỉ số.
    /// </summary>
    public static class BattleStatRules
    {
        /// <summary>Cấp tối thiểu để ra sân: Juvenile theo cấp (<see cref="DragonLevels.JuvenileLevel"/>).</summary>
        public const int MinLevel = DragonLevels.JuvenileLevel;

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

        /// <summary>Tính cách lệch nhẹ một chỉ số (+5 %).</summary>
        public const int PersonalityBonusPercent = 5;

        /// <summary>
        /// Chỉ số của một rồng ở cấp <paramref name="level"/>. <paramref name="powerPercent"/> = 100 cho rồng của người chơi; màn PvE dùng để chỉnh độ khó.
        /// </summary>
        public static BattleStats Compute(DragonSpecies species, int level, MutationType mutation, Personality personality, int powerPercent = 100)
        {
            if (species == null) throw new ArgumentNullException(nameof(species));
            if (level < MinLevel) throw new DomainInvariantException("Dragons below Lv " + MinLevel + " do not battle");
            DragonStatsSnapshot b = DragonStatRules.Compute(species, level, 0, 0);
            long scale = (long)(100 + MutationBonusPercent(mutation)) * powerPercent; // phần vạn
            int Stat(int v, bool boosted)
            {
                long x = v * scale / 10_000L;
                if (boosted) x = x * (100 + PersonalityBonusPercent) / 100;
                return (int)Math.Max(1, x);
            }
            return new BattleStats(
                Stat(b.MaxHp, personality == Personality.Shy),
                Stat(b.Attack, personality == Personality.Curious),
                Stat(b.Defense, personality == Personality.Calm),
                Stat(b.Speed, personality == Personality.Playful));
        }

        public static BattleStats Compute(GameState s, DragonState d) =>
            Compute(SpeciesCatalog.Get(d.SpeciesId), DragonLevels.LevelOf(s, d.Uid), d.Mutation, d.Personality);
    }
}
