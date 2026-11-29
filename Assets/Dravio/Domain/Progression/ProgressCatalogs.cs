using System;
using System.Collections.Generic;
using Dravio.Domain.Biology;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;
using Dravio.Domain.Economy;

namespace Dravio.Domain.Progression
{
    /// <summary>
    /// U8.2: kho thức ăn (DRAVIO_ECONOMY_AND_OFFLINE_SPEC mục 1–2). Mỗi nấc cho ăn tốn <see cref="Biology.DragonLevels.FoodPerStep"/>;
    /// hết thức ăn thì rồng vẫn ăn (vàng, XP thời gian, bond theo luật cũ) nhưng không lên nấc. Thức ăn chỉ điều khiển cấp rồng.
    /// </summary>
    public static class FoodRules
    {
        /// <summary>Gói khởi đầu: đủ để Emberling Lv 1 ăn 4 nấc (4 × 10) lên Lv 2 mà không phải chờ.</summary>
        public const long StarterFood = 60;
        /// <summary>Sạp chợ đổi vàng lấy thức ăn: 10 G → 15 thức ăn mỗi gói, tỷ lệ cố định để không bao giờ kẹt.</summary>
        public const long PackPriceG = 10;
        public const long PackFood = 15;
        public const int MaxPacksPerOrder = 100;

        public static long FoodOf(GameState s) => s?.PlayerProgress?.Food ?? StarterFood;

        public static DomainErrorCode? CheckBuy(GameState s, int packs)
        {
            if (packs < 1 || packs > MaxPacksPerOrder) return DomainErrorCode.InvalidCommand;
            if (s.Player.Gold < MicroGold.FromWholeGold(PackPriceG * packs)) return DomainErrorCode.NotEnoughGold;
            return null;
        }

        public static DomainErrorCode? ApplyBuy(GameState s, int packs, List<DomainEvent> events)
        {
            DomainErrorCode? err = CheckBuy(s, packs);
            if (err != null) return err;
            if (s.PlayerProgress == null) s.PlayerProgress = new PlayerProgress();
            MicroGold price = MicroGold.FromWholeGold(PackPriceG * packs);
            long food = PackFood * packs;
            s.Player.Gold = s.Player.Gold - price;
            s.PlayerProgress.Food = checked(s.PlayerProgress.Food + food);
            events.Add(new FoodPurchased(packs, price.Micro, food, s.PlayerProgress.Food));
            return null;
        }
    }

    /// <summary>One named greenhouse research (U8.3).</summary>
    public sealed class ResearchDef
    {
        internal ResearchDef(string id,string branch,string nameVi,string nameEn,long costG,int minLevel,string requires,string unlockVi,string unlockEn)
        {
            Id=id;Branch=branch;NameVi=nameVi;NameEn=nameEn;CostG=costG;MinLevel=minLevel;Requires=requires;UnlockVi=unlockVi;UnlockEn=unlockEn;
        }
        public string Id { get; }
        /// <summary>"meadow" / "aquatic" / "sky" (the three rows of the greenhouse research tab).</summary>
        public string Branch { get; }
        public string NameVi { get; }
        public string NameEn { get; }
        public long CostG { get; }
        public int MinLevel { get; }
        /// <summary>Research that must be done first, or null.</summary>
        public string Requires { get; }
        public string UnlockVi { get; }
        public string UnlockEn { get; }
    }

    /// <summary>
    /// U8.3: the named research of the progression script (R_ANCIENT_STREAM, R_SUN_GATE, R_ASTRAL_CHART) with the
    /// economy spec costs (400 / 1,800 / 4,200, paid in gold; relic shards do not exist yet). Instant on purchase.
    /// Minimum player level = the stage before the one it opens (Act1B 3, Act3 7, Act4B 11). Stored in playerProgress.
    /// </summary>
    public static class ResearchCatalog
    {
        public static readonly IReadOnlyList<ResearchDef> All = Array.AsReadOnly(new[]
        {
            new ResearchDef("R_ANCIENT_STREAM","meadow","Dòng Chảy Cổ Đại","Ancient Stream",400,3,null,"Mở khóa: Bờ Cát Thủy Vực","Unlocks: the aquatic sand shore"),
            new ResearchDef("R_SUN_GATE","aquatic","Cộng Hưởng Cổng Mặt Trời","Sun Gate Resonance",1800,7,"R_ANCIENT_STREAM","Mở khóa: Cổng Mặt Trời & Đảo Cối Xay","Unlocks: the Sun Gate and windmill isle"),
            new ResearchDef("R_ASTRAL_CHART","sky","Bản Đồ Tinh Tú","Astral Chart",4200,11,"R_SUN_GATE","Mở khóa: Cổng Tinh Tú","Unlocks: the astral portal"),
        });

        public static ResearchDef Get(string id){foreach(var r in All)if(r.Id==id)return r;return null;}

        public static bool IsDone(GameState s,string id)=>s?.PlayerProgress?.ResearchDone?.Contains(id)==true;

        /// <summary>Why this research cannot start now (null = it can).</summary>
        public static DomainErrorCode? Check(GameState s,string id)
        {
            ResearchDef def=Get(id);
            if(def==null)return DomainErrorCode.UnknownResearch;
            if(IsDone(s,id))return DomainErrorCode.ResearchDone;
            if(def.Requires!=null && !IsDone(s,def.Requires))return DomainErrorCode.ResearchLocked;
            if(PlayerLevels.LevelOf(s)<def.MinLevel)return DomainErrorCode.PlayerLevelTooLow;
            if(s.Player.Gold<MicroGold.FromWholeGold(def.CostG))return DomainErrorCode.NotEnoughGold;
            return null;
        }
    }

    /// <summary>U8.1: bậc habitat Tier 1 → 3 (mục 5.1). Bậc lưu theo habitatId trong <see cref="PlayerProgress.HabitatTiers"/>.</summary>
    public static class HabitatTiers
    {
        public const int MaxTier = 3;

        /// <summary>Cấp người chơi cần để lên bậc <paramref name="tier"/>.</summary>
        public static int RequiredPlayerLevel(int tier) => tier <= 1 ? 1 : tier == 2 ? PlayerLevels.HabitatTier2Level : PlayerLevels.HabitatTier3Level;

        /// <summary>Số rồng tối đa theo spec (1 / 2 / 3). Áp vào zone qua <see cref="ExtraZoneSlots"/>: mỗi bậc trên 1 thêm 1 chỗ.</summary>
        public static int DragonSlots(int tier) => Math.Max(1, Math.Min(MaxTier, tier));

        /// <summary>
        /// Chỗ cộng thêm cho zone: Σ (bậc − 1) trên các habitat đã mở của zone. Zone giữ sức chứa gốc 5 (ADR 0003, lưu trong save);
        /// sức chứa hiệu lực = gốc + phần này. Save không có bậc → 0, nên luật TS không đổi.
        /// </summary>
        public static int ExtraZoneSlots(GameState s, ZoneState zone)
        {
            if (zone?.UnlockedHabitatIds == null || s?.PlayerProgress == null || s.PlayerProgress.HabitatTiers.Count == 0) return 0;
            int extra = 0;
            foreach (string h in zone.UnlockedHabitatIds) extra += DragonSlots(s.PlayerProgress.HabitatTierOf(h)) - 1;
            return extra;
        }

        /// <summary>Sức chứa hiệu lực của zone (gốc + <see cref="ExtraZoneSlots"/>).</summary>
        public static int ZoneCapacity(GameState s, ZoneState zone) => zone == null ? 0 : zone.Capacity + ExtraZoneSlots(s, zone);

        /// <summary>Bậc habitat nơi rồng đang ở (ngoài zone = 1).</summary>
        public static int TierOf(GameState s, DragonState d) =>
            d?.Location != null && d.Location.Kind == LocationKind.Zone && s?.PlayerProgress != null ? s.PlayerProgress.HabitatTierOf(d.Location.HabitatId) : 1;

        /// <summary>Tốc độ sinh vàng theo bậc, phần trăm: 100 / 115 / 130 (cùng bảng với <see cref="HarvestPercent"/>).</summary>
        public static int GoldPercent(int tier) => HarvestPercent(tier);

        /// <summary>Kho chứa, phần trăm: 100 / 220 / 400.</summary>
        public static int StoragePercent(int tier) => tier >= 3 ? 400 : tier == 2 ? 220 : 100;

        /// <summary>Sản lượng, phần trăm: 100 / 115 / 130.</summary>
        public static int HarvestPercent(int tier) => tier >= 3 ? 130 : tier == 2 ? 115 : 100;

        /// <summary>HARVEST của rồng sau bậc habitat nơi nó đang ở (rồng ngoài zone dùng bậc 1).</summary>
        public static int EffectiveHarvest(GameState s, DragonState d)
        {
            int baseHarvest = DragonStatRules.Compute(s, d).HarvestPerCycle;
            return baseHarvest * HarvestPercent(TierOf(s, d)) / 100;
        }

        public static bool IsUnlockedHabitat(GameState s, string habitatId)
        {
            if (s.Zones == null || habitatId == null) return false;
            foreach (ZoneState z in s.Zones) if (z != null && z.Unlocked && z.UnlockedHabitatIds.Contains(habitatId)) return true;
            return false;
        }
    }

    /// <summary>Một thành tựu 3 sao.</summary>
    public sealed class StarAchievementDef
    {
        internal StarAchievementDef(string id, string nameVi, string nameEn, int t1, int t2, int t3, Func<GameState, long> value, Func<GameState, long> value3 = null)
        {
            Id = id; NameVi = nameVi; NameEn = nameEn; Thresholds = Array.AsReadOnly(new[] { t1, t2, t3 }); Value = value; Tier3Value = value3 ?? value;
        }
        public string Id { get; }
        public string NameVi { get; }
        public string NameEn { get; }
        /// <summary>Mốc ★, ★★, ★★★.</summary>
        public IReadOnlyList<int> Thresholds { get; }
        /// <summary>Tiến độ dùng cho ★ và ★★.</summary>
        public Func<GameState, long> Value { get; }
        /// <summary>Tiến độ dùng cho ★★★ (một số thành tựu đổi thước đo ở mốc cuối).</summary>
        public Func<GameState, long> Tier3Value { get; }

        public long ValueForTier(GameState s, int tier) => tier >= 3 ? Tier3Value(s) : Value(s);
    }

    /// <summary>8 thành tựu 3 sao (mục 3.2). Thưởng XP theo sao: 50 / 150 / 400. Nhận tay, đúng thứ tự sao.</summary>
    public static class StarAchievements
    {
        public static readonly IReadOnlyList<int> StarXp = Array.AsReadOnly(new[] { 50, 150, 400 });

        public static int UnlockedHabitatCount(GameState s)
        {
            int n = 0;
            if (s.Zones != null) foreach (ZoneState z in s.Zones) if (z != null && z.Unlocked) n += z.UnlockedHabitatIds.Count;
            return n;
        }

        public static long ExpeditionsClaimed(GameState s)
        {
            long n = 0;
            if (s.ExpeditionsClaimed != null) foreach (var kv in s.ExpeditionsClaimed) n += kv.Value;
            return n;
        }

        private static long C(GameState s, string id) => s.PlayerProgress?.Counter(id) ?? 0;

        public static readonly IReadOnlyList<StarAchievementDef> All = Array.AsReadOnly(new[]
        {
            new StarAchievementDef("STAR_EGG_KEEPER", "Người Gác Trứng", "Egg Keeper", 1, 6, 15, s => s.Player.Stats.TotalHatched),
            new StarAchievementDef("STAR_ISLAND_ARCHITECT", "Kiến Trúc Sư Đảo", "Island Architect", 2, 6, 12, s => UnlockedHabitatCount(s)),
            new StarAchievementDef("STAR_WARM_HANDS", "Bàn Tay Ấm Áp", "Warm Hands", 10, 60, 200, s => C(s, ProgressCounters.Feeds)),
            // ★★★ "12 biến thể hiếm": đếm rồng lai Rare trở lên.
            new StarAchievementDef("STAR_GENETICIST", "Nhà Di Truyền Học", "Geneticist", 1, 5, 12, s => s.Player.Stats.TotalBred, s => C(s, ProgressCounters.RareBred)),
            new StarAchievementDef("STAR_GREENHOUSE_SCHOLAR", "Học Giả Nhà Kính", "Greenhouse Scholar", 1, 5, 12, s => C(s, ProgressCounters.Research)),
            new StarAchievementDef("STAR_DRAGON_HEALER", "Thầy Thuốc Rồng", "Dragon Healer", 1, 5, 15, s => C(s, ProgressCounters.Care)),
            new StarAchievementDef("STAR_EXPLORER", "Nhà Thám Hiểm", "Explorer", 1, 8, 25, s => ExpeditionsClaimed(s)),
            // ★ và ★★ đếm trận thắng; ★★★ "hoàn thành đủ 15 ải" đếm màn đã thắng.
            new StarAchievementDef("STAR_FRIENDLY_FIGHTER", "Chiến Binh Thân Thiện", "Friendly Fighter", 3, 10, 15,
                s => s.BattleProgress?.Wins ?? 0, s => s.BattleProgress?.Stars.Count ?? 0),
        });

        public static StarAchievementDef Get(string id)
        {
            foreach (StarAchievementDef d in All) if (d.Id == id) return d;
            return null;
        }

        public static int StarsOf(GameState s, string id) => s.PlayerProgress != null && s.PlayerProgress.AchievementStars.TryGetValue(id, out int n) ? n : 0;

        /// <summary>true nếu sao kế tiếp đã đủ điều kiện mà chưa nhận (chấm đỏ).</summary>
        public static bool CanClaimNext(GameState s, StarAchievementDef d)
        {
            int next = StarsOf(s, d.Id) + 1;
            return next <= 3 && d.ValueForTier(s, next) >= d.Thresholds[next - 1];
        }
    }

    /// <summary>Một nhiệm vụ chương (mục 3.1).</summary>
    public sealed class StoryMilestoneDef
    {
        internal StoryMilestoneDef(string id, string act, string titleVi, int xp, Func<GameState, bool> isMet, string mapping)
        {
            Id = id; Act = act; TitleVi = titleVi; Xp = xp; IsMet = isMet; Mapping = mapping;
        }
        public string Id { get; }
        /// <summary>Màn kịch bản gắn với nhiệm vụ ("0", "1A", …).</summary>
        public string Act { get; }
        public string TitleVi { get; }
        public int Xp { get; }
        public Func<GameState, bool> IsMet { get; }
        /// <summary>Điều kiện đã quy đổi sang dữ liệu Domain hiện có (ghi chú cho thiết kế, không hiển thị).</summary>
        public string Mapping { get; }
    }

    /// <summary>
    /// 12 nhiệm vụ chương, nhận lần lượt. "Xây PLOT_xx" được quy về habitat đã mở (như SanctuaryProgressSource của diorama),
    /// "nghiên cứu có tên" quy về số phát hiện nghiên cứu, "vén mây" quy về zone đã mở. Rồng "Lv N" là cấp rồng U8.1.
    /// </summary>
    public static class StoryMilestones
    {
        private static IEnumerable<DragonState> Owned(GameState s)
        {
            foreach (DragonState d in s.Dragons) if (d != null && d.Location?.Kind != LocationKind.Released) yield return d;
        }

        private static int CountOwned(GameState s, Func<DragonState, bool> pred)
        {
            int n = 0;
            foreach (DragonState d in Owned(s)) if (pred(d)) n++;
            return n;
        }

        private static int Lv(GameState s, DragonState d) => DragonLevels.LevelOf(s, d.Uid);
        private static bool ZoneOpen(GameState s, string id) => s.FindZone(id)?.Unlocked == true;
        private static int Habitats(GameState s, string zone) { ZoneState z = s.FindZone(zone); return z != null && z.Unlocked ? z.UnlockedHabitatIds.Count : 0; }
        private static long Research(GameState s) => s.PlayerProgress?.Counter(ProgressCounters.Research) ?? 0;
        private static bool HasElement(DragonState d, ElementType e) { foreach (ElementType x in SpeciesCatalog.Get(d.SpeciesId).Elements) if (x == e) return true; return false; }

        private static bool DistinctAdultElements(GameState s, int need)
        {
            var seen = new HashSet<ElementType>();
            foreach (DragonState d in Owned(s))
                if (DragonLevels.StageOf(Lv(s, d)) >= DragonLevelStage.Adult) seen.Add(SpeciesCatalog.Get(d.SpeciesId).Elements[0]);
            return seen.Count >= need;
        }

        public static readonly IReadOnlyList<StoryMilestoneDef> All = Array.AsReadOnly(new[]
        {
            new StoryMilestoneDef("STORY_01_FIRST_HEARTBEAT", "0", "Nhịp Tim Đầu Tiên", 60,
                s => CountOwned(s, d => d.SpeciesId == "emberling") >= 1 && Habitats(s, "origin") >= 1, "có Emberling + ≥1 habitat Origin"),
            new StoryMilestoneDef("STORY_02_WARM_MEAL", "0", "Bữa Ăn Ấm Áp", 40,
                s => CountOwned(s, d => d.SpeciesId == "emberling" && Lv(s, d) >= 2) >= 1, "Emberling Lv ≥ 2"),
            new StoryMilestoneDef("STORY_03_MEADOW_FRIEND", "1A", "Người Bạn Đồng Cỏ", 100,
                s => s.Player.Stats.TotalHatched >= 1 && CountOwned(s, d => true) >= 2 && Habitats(s, "origin") >= 2, "đã nở ≥1, ≥2 rồng, ≥2 habitat Origin"),
            new StoryMilestoneDef("STORY_04_GREENHOUSE", "1B", "Khôi Phục Nhà Kính", 150,
                s => CountOwned(s, d => Lv(s, d) >= 5) >= 2 && Habitats(s, "origin") >= 3, "2 rồng Lv ≥ 5, đủ 3 habitat Origin"),
            new StoryMilestoneDef("STORY_05_ANCIENT_STREAM", "1B", "Giải Mã Dòng Chảy", 180,
                s => Research(s) >= 3, "≥3 phát hiện nghiên cứu (thay cho R_ANCIENT_STREAM)"),
            new StoryMilestoneDef("STORY_06_WATER_GATE", "2A", "Cửa Ngõ Thủy Vực", 200,
                s => ZoneOpen(s, "ocean") && Habitats(s, "ocean") >= 1, "zone ocean mở + ≥1 habitat ocean"),
            new StoryMilestoneDef("STORY_07_CORAL_COLORS", "2B", "Sắc Màu San Hô", 240,
                s => Habitats(s, "ocean") >= 2 && CountOwned(s, d => HasElement(d, ElementType.Water)) >= 2, "≥2 habitat ocean + 2 rồng hệ Nước"),
            new StoryMilestoneDef("STORY_08_ABYSS_LANTERN", "3", "Ngọn Đèn Vực Sâu", 300,
                s => (s.PlayerProgress?.Counter(ProgressCounters.Care) ?? 0) >= 1, "≥1 ca chăm sóc đã xuất viện"),
            new StoryMilestoneDef("STORY_09_SUN_GATE", "4A", "Khúc Ca Cổng Mặt Trời", 350,
                s => Research(s) >= 8 && ZoneOpen(s, "sky"), "≥8 phát hiện nghiên cứu + zone sky mở (thay cho R_SUN_GATE)"),
            new StoryMilestoneDef("STORY_10_CLOUD_BRIDGE", "4B", "Nhịp Cầu Trên Mây", 380,
                s => Habitats(s, "sky") >= 2, "≥2 habitat sky"),
            new StoryMilestoneDef("STORY_11_ASTRAL_MARK", "5", "Dấu Ấn Tinh Tú", 450,
                s => (s.PlayerProgress?.Counter(ProgressCounters.RareBred) ?? 0) >= 1, "lai ra ≥1 rồng Rare trở lên"),
            new StoryMilestoneDef("STORY_12_ELEMENT_SQUAD", "6", "Đội Hình Nguyên Tố", 500,
                s => DistinctAdultElements(s, 3), "3 rồng giai đoạn cấp ≥ Adult, khác hệ chính"),
        });

        public static StoryMilestoneDef Get(string id)
        {
            foreach (StoryMilestoneDef d in All) if (d.Id == id) return d;
            return null;
        }

        /// <summary>Nhiệm vụ đang mở (kế tiếp chưa nhận), null khi đã xong cả 12.</summary>
        public static StoryMilestoneDef Current(GameState s)
        {
            int n = s.PlayerProgress?.StoryClaimed.Count ?? 0;
            return n < All.Count ? All[n] : null;
        }
    }

    /// <summary>Một nhiệm vụ hàng ngày.</summary>
    public sealed class DailyTaskDef
    {
        internal DailyTaskDef(string id, string titleVi, int target, string[] counters, Func<GameState, bool> available)
        {
            Id = id; TitleVi = titleVi; Target = target; Counters = Array.AsReadOnly(counters); Available = available;
        }
        public string Id { get; }
        public string TitleVi { get; }
        public int Target { get; }
        /// <summary>Tiến độ = tổng mức tăng của các bộ đếm này trong ngày.</summary>
        public IReadOnlyList<string> Counters { get; }
        public Func<GameState, bool> Available { get; }
    }

    /// <summary>Nhiệm vụ hàng ngày (mục 3.3): 3 nhiệm vụ / ngày UTC, chọn tất định từ seed (saveId, ngày), không tiêu RNG domain.</summary>
    public static class DailyTasks
    {
        public const int TasksPerDay = 3;
        /// <summary>Bộ đếm suy ra (không lưu trong Counters).</summary>
        public const string BattleWins = "battleWins";
        public const string Expeditions = "expeditions";
        public const string Hatched = "hatched";

        public static readonly IReadOnlyList<DailyTaskDef> Pool = Array.AsReadOnly(new[]
        {
            new DailyTaskDef("DAILY_FEED_4", "Cho rồng ăn 4 lần", 4, new[] { ProgressCounters.Feeds }, s => true),
            new DailyTaskDef("DAILY_PET_2", "Vuốt ve rồng 2 lần", 2, new[] { ProgressCounters.Pets }, s => true),
            new DailyTaskDef("DAILY_OBSERVE_2", "Quan sát rồng 2 lần", 2, new[] { ProgressCounters.Observations }, s => true),
            new DailyTaskDef("DAILY_ADVENTURE_1", "Hoàn thành 1 trận PvE hoặc 1 chuyến thám hiểm", 1, new[] { BattleWins, Expeditions }, s => true),
            new DailyTaskDef("DAILY_HATCH_1", "Ấp nở 1 rồng", 1, new[] { Hatched }, s => s.Player.Stats.TotalHatched >= 1),
        });

        public static DailyTaskDef Get(string id)
        {
            foreach (DailyTaskDef d in Pool) if (d.Id == id) return d;
            return null;
        }

        /// <summary>Giá trị trọn đời của một bộ đếm (lưu hoặc suy ra).</summary>
        public static long CounterValue(GameState s, string id)
        {
            switch (id)
            {
                case BattleWins: return s.BattleProgress?.Wins ?? 0;
                case Expeditions: return StarAchievements.ExpeditionsClaimed(s);
                case Hatched: return s.Player.Stats.TotalHatched;
                default: return s.PlayerProgress?.Counter(id) ?? 0;
            }
        }

        public static long ProgressOf(GameState s, DailyTaskDef d)
        {
            DailyTasksState daily = s.PlayerProgress.Daily;
            long sum = 0;
            foreach (string c in d.Counters)
            {
                long baseV = daily.Baseline.TryGetValue(c, out long b) ? b : 0;
                sum += Math.Max(0, CounterValue(s, c) - baseV);
            }
            return Math.Min(d.Target, sum);
        }

        /// <summary>Sinh bộ nhiệm vụ cho <paramref name="day"/> nếu ngày đã đổi. Trả true nếu có đổi.</summary>
        public static bool EnsureDay(GameState s, string day)
        {
            DailyTasksState daily = s.PlayerProgress.Daily;
            if (daily.Day == day) return false;
            var candidates = new List<DailyTaskDef>();
            foreach (DailyTaskDef d in Pool) if (d.Available(s)) candidates.Add(d);
            var rng = new Core.Mulberry32(Core.Rng.HashSeed("daily", s.SaveId ?? "", day));
            var picked = new List<string>();
            while (picked.Count < TasksPerDay && candidates.Count > 0)
            {
                int i = (int)(rng.Next() * candidates.Count);
                if (i >= candidates.Count) i = candidates.Count - 1;
                picked.Add(candidates[i].Id);
                candidates.RemoveAt(i);
            }
            daily.Day = day;
            daily.TaskIds = picked;
            daily.Claimed = new List<string>();
            daily.ChestClaimed = false;
            daily.Baseline = new SortedDictionary<string, long>(StringComparer.Ordinal);
            var counters = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in picked) foreach (string c in Get(id).Counters) counters.Add(c);
            foreach (string c in counters) daily.Baseline[c] = CounterValue(s, c);
            return true;
        }
    }
}
