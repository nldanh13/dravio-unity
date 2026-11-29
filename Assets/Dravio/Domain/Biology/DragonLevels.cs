using System;
using Dravio.Domain.Catalog;
using Dravio.Domain.Progression;

namespace Dravio.Domain.Biology
{
    /// <summary>
    /// U8.1: giai đoạn theo CẤP rồng (Lv 1–30). Phân vai với <see cref="GrowthStage"/> (Baby/Juvenile/Adult theo thời gian XP), chốt ở U8.2:
    /// GrowthStage điều khiển các luật gốc TS (vàng, giá bán, lai tạo, thành tựu trưởng thành); cấp rồng điều khiển 6 chỉ số, chiến đấu
    /// (ra sân từ Lv 5, ô kỹ năng), nhiệm vụ và tỷ lệ mô hình.
    /// </summary>
    public enum DragonLevelStage { Baby, Juvenile, Adult, Elder }

    /// <summary>Cấp rồng, cho ăn 4 nấc mỗi cấp, giai đoạn theo cấp.</summary>
    public static class DragonLevels
    {
        public const int MaxLevel = 30;
        public const int FeedStepsPerLevel = 4;
        public const int JuvenileLevel = 5;
        public const int AdultLevel = 10;
        public const int ElderLevel = 20;

        public static DragonLevelStage StageOf(int level) =>
            level >= ElderLevel ? DragonLevelStage.Elder : level >= AdultLevel ? DragonLevelStage.Adult : level >= JuvenileLevel ? DragonLevelStage.Juvenile : DragonLevelStage.Baby;

        /// <summary>Tỷ lệ mô hình 3D theo phần nghìn: 650 / 850 / 1000 / 1120.</summary>
        public static int ScalePermille(DragonLevelStage s)
        {
            switch (s)
            {
                case DragonLevelStage.Baby: return 650;
                case DragonLevelStage.Juvenile: return 850;
                case DragonLevelStage.Adult: return 1000;
                default: return 1120;
            }
        }

        /// <summary>Lượng thức ăn mỗi nấc ở cấp <paramref name="level"/>: 10 + (Lv−1)×5 + (Lv−1)²/2 (chia nguyên).</summary>
        public static int FoodPerStep(int level)
        {
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
            int n = level - 1;
            return 10 + n * 5 + n * n / 2;
        }

        public static int LevelOf(GameState s, string dragonUid) => s?.PlayerProgress?.DragonOf(dragonUid)?.Level ?? 1;
        public static int FeedStepOf(GameState s, string dragonUid) => s?.PlayerProgress?.DragonOf(dragonUid)?.FeedStep ?? 0;
        public static DragonLevelStage StageOf(GameState s, string dragonUid) => StageOf(LevelOf(s, dragonUid));

        /// <summary>Trần cấp hiện tại của mọi rồng theo cấp người chơi.</summary>
        public static int CapOf(GameState s) => PlayerLevels.MaxDragonLevel(PlayerLevels.LevelOf(s));

        /// <summary>
        /// Một nấc cho ăn. Trả true nếu nhận nấc (false khi đã chạm trần). Đủ 4 nấc → lên cấp, nấc về 0.
        /// Ở trần, rồng giữ tối đa 3 nấc để nấc cuối chờ người chơi lên cấp.
        /// </summary>
        public static bool CanTakeStep(DragonLevelState d, int cap)
        {
            if (d == null) throw new ArgumentNullException(nameof(d));
            int limit = Math.Min(MaxLevel, cap);
            if (d.Level >= limit && d.FeedStep >= FeedStepsPerLevel - 1) return false;
            return d.Level < MaxLevel;
        }

        public static bool ApplyFeedStep(DragonLevelState d, int cap, out bool leveledUp)
        {
            leveledUp = false;
            if (!CanTakeStep(d, cap)) return false;
            d.FeedStep++;
            if (d.FeedStep >= FeedStepsPerLevel)
            {
                d.Level++;
                d.FeedStep = 0;
                leveledUp = true;
            }
            return true;
        }
    }

    /// <summary>Chỉ số gốc + tăng mỗi cấp của một dòng rồng (bảng 4.3).</summary>
    public readonly struct DragonStatProfile
    {
        public DragonStatProfile(string id, int hp, int hpG, int atk, int atkG, int def, int defG, int spd, int spdG, int harvest, int harvestG)
        {
            Id = id; BaseHp = hp; GrowthHp = hpG; BaseAtk = atk; GrowthAtk = atkG; BaseDef = def; GrowthDef = defG; BaseSpd = spd; GrowthSpd = spdG;
            BaseHarvest = harvest; GrowthHarvest = harvestG;
        }
        public string Id { get; }
        public int BaseHp { get; }
        public int GrowthHp { get; }
        public int BaseAtk { get; }
        public int GrowthAtk { get; }
        public int BaseDef { get; }
        public int GrowthDef { get; }
        public int BaseSpd { get; }
        public int GrowthSpd { get; }
        public int BaseHarvest { get; }
        public int GrowthHarvest { get; }
    }

    /// <summary>Ảnh chụp 6 chỉ số của một rồng ở một cấp (giá trị dẫn xuất, không lưu).</summary>
    public readonly struct DragonStatsSnapshot : IEquatable<DragonStatsSnapshot>
    {
        public DragonStatsSnapshot(int level, int feedStep, DragonLevelStage stage, int maxHp, int attack, int defense, int speed, int harvestPerCycle, int bond)
        {
            Level = level; FeedStep = feedStep; Stage = stage; MaxHp = maxHp; Attack = attack; Defense = defense; Speed = speed;
            HarvestPerCycle = harvestPerCycle; Bond = bond;
        }
        public int Level { get; }
        /// <summary>0..3 (4 nấc = lên cấp).</summary>
        public int FeedStep { get; }
        public DragonLevelStage Stage { get; }
        public int MaxHp { get; }
        public int Attack { get; }
        public int Defense { get; }
        public int Speed { get; }
        public int HarvestPerCycle { get; }
        /// <summary>0..100.</summary>
        public int Bond { get; }

        public bool Equals(DragonStatsSnapshot o) => Level == o.Level && FeedStep == o.FeedStep && Stage == o.Stage && MaxHp == o.MaxHp && Attack == o.Attack
            && Defense == o.Defense && Speed == o.Speed && HarvestPerCycle == o.HarvestPerCycle && Bond == o.Bond;
        public override bool Equals(object obj) => obj is DragonStatsSnapshot o && Equals(o);
        public override int GetHashCode() => (((Level * 31 + FeedStep) * 31 + MaxHp) * 31 + Attack) * 31 + HarvestPerCycle;
        public override string ToString() => "Lv" + Level + "(" + FeedStep + "/4 " + Stage + ") HP" + MaxHp + "/ATK" + Attack + "/DEF" + Defense + "/SPD" + Speed + "/HARVEST" + HarvestPerCycle + "/BOND" + Bond;
    }

    /// <summary>Công thức 6 chỉ số (mục 4.2). Toàn bộ là số nguyên, chia nguyên ở cuối mỗi công thức như spec.</summary>
    public static class DragonStatRules
    {
        public static readonly DragonStatProfile EmberlingRed = new DragonStatProfile("Emberling_Red", 120, 14, 26, 4, 16, 2, 18, 2, 12, 3);
        public static readonly DragonStatProfile AzureBaby = new DragonStatProfile("Azure_Baby", 95, 11, 22, 3, 14, 2, 26, 4, 14, 3);
        public static readonly DragonStatProfile WaterAbyss = new DragonStatProfile("Water_Abyss", 145, 17, 20, 3, 24, 4, 15, 2, 18, 4);
        public static readonly DragonStatProfile SkyAstral = new DragonStatProfile("Sky_Astral", 110, 13, 32, 5, 15, 2, 28, 4, 22, 5);
        /// <summary>Dòng Thiên nhiên (bổ sung bảng 4.3, U8.2): bền và sản lượng khá, nằm giữa Emberling và Abyss.</summary>
        public static readonly DragonStatProfile VerdantNature = new DragonStatProfile("Verdant_Nature", 130, 15, 21, 3, 20, 3, 16, 2, 16, 4);

        public const int BondBonusThreshold = 80;
        public const int BondHarvestPercent = 115;

        /// <summary>Hệ số độ hiếm (phần trăm): Common 100, Rare 115, Epic 130, Legendary 145.</summary>
        public static int RarityMult(Rarity r)
        {
            switch (r)
            {
                case Rarity.Common: return 100;
                case Rarity.Rare: return 115;
                case Rarity.Epic: return 130;
                default: return 145;
            }
        }

        /// <summary>Huyền thoại dùng dòng Tinh Tú; loài khác theo hệ đầu tiên: Lửa → Emberling, Trời → Azure, Nước → Abyss, Thiên nhiên → Verdant.</summary>
        public static DragonStatProfile ProfileOf(DragonSpecies sp)
        {
            if (sp == null) throw new ArgumentNullException(nameof(sp));
            if (sp.Rarity == Rarity.Legendary) return SkyAstral;
            switch (sp.Elements[0])
            {
                case ElementType.Fire: return EmberlingRed;
                case ElementType.Sky: return AzureBaby;
                case ElementType.Water: return WaterAbyss;
                default: return VerdantNature;
            }
        }

        /// <summary>Gen cộng thêm (GeneHP…). Bộ locus P0 chưa có gen chỉ số nên luôn 0.</summary>
        public const int GeneBonus = 0;

        public static int BondHarvestBonus(int bond) => bond >= BondBonusThreshold ? BondHarvestPercent : 100;

        public static DragonStatsSnapshot Compute(DragonSpecies sp, int level, int feedStep, int bond) => Compute(sp, level, feedStep, bond, false);

        /// <summary><paramref name="radiant"/>: rồng Ánh Sắc (cozy extras) được HARVEST × 110%, các chỉ số khác giữ nguyên.</summary>
        public static DragonStatsSnapshot Compute(DragonSpecies sp, int level, int feedStep, int bond, bool radiant)
        {
            if (level < 1 || level > DragonLevels.MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
            DragonStatProfile p = ProfileOf(sp);
            int mult = RarityMult(sp.Rarity);
            int n = level - 1;
            int b = Math.Max(0, Math.Min(CareRules.BondMax, bond));
            int Grow(int baseV, int growth) => baseV + n * growth * mult / 100 + GeneBonus;
            int harvest = (p.BaseHarvest + n * p.GrowthHarvest) * BondHarvestBonus(b) / 100;
            if (radiant) harvest = harvest * Progression.RadiantRules.HarvestPercent / 100;
            return new DragonStatsSnapshot(level, feedStep, DragonLevels.StageOf(level),
                Grow(p.BaseHp, p.GrowthHp), Grow(p.BaseAtk, p.GrowthAtk), Grow(p.BaseDef, p.GrowthDef), Grow(p.BaseSpd, p.GrowthSpd), harvest, b);
        }

        public static DragonStatsSnapshot Compute(GameState s, DragonState d)
        {
            if (d == null) throw new ArgumentNullException(nameof(d));
            DragonLevelState lv = s?.PlayerProgress?.DragonOf(d.Uid);
            return Compute(SpeciesCatalog.Get(d.SpeciesId), lv?.Level ?? 1, lv?.FeedStep ?? 0, d.Bond, s?.PlayerProgress != null && s.PlayerProgress.IsRadiant(d.Uid));
        }

        /// <summary>Sát thương sau giáp: Damage × 100 / (100 + DEF).</summary>
        public static int MitigatedDamage(int damage, int defense) => damage * 100 / (100 + Math.Max(0, defense));
    }
}
