using System;
using System.Collections.Generic;

namespace Dravio.Domain.Progression
{
    /// <summary>Cấp và nấc cho ăn của một rồng (U8.1). Rồng chưa có mục = Lv 1, nấc 0.</summary>
    public sealed class DragonLevelState
    {
        /// <summary>1..<see cref="Biology.DragonLevels.MaxLevel"/>.</summary>
        public int Level { get; set; } = 1;
        /// <summary>0..3. Đủ 4 nấc thì lên cấp và về 0.</summary>
        public int FeedStep { get; set; }

        public DragonLevelState Clone() => (DragonLevelState)MemberwiseClone();
    }

    /// <summary>Nhiệm vụ hàng ngày của một ngày UTC (U8.1).</summary>
    public sealed class DailyTasksState
    {
        /// <summary>"YYYY-MM-DD" (UTC) của bộ nhiệm vụ; null = chưa sinh lần nào.</summary>
        public string Day { get; set; }
        /// <summary>3 ID nhiệm vụ theo thứ tự hiển thị.</summary>
        public List<string> TaskIds { get; set; } = new List<string>();
        /// <summary>Bộ đếm trọn đời lúc bắt đầu ngày; tiến độ = bộ đếm hiện tại − mốc.</summary>
        public SortedDictionary<string, long> Baseline { get; set; } = new SortedDictionary<string, long>(StringComparer.Ordinal);
        /// <summary>ID nhiệm vụ đã nhận thưởng trong ngày.</summary>
        public List<string> Claimed { get; set; } = new List<string>();
        public bool ChestClaimed { get; set; }

        public DailyTasksState Clone()
        {
            var c = (DailyTasksState)MemberwiseClone();
            c.TaskIds = new List<string>(TaskIds);
            c.Baseline = new SortedDictionary<string, long>(Baseline, StringComparer.Ordinal);
            c.Claimed = new List<string>(Claimed);
            return c;
        }
    }

    /// <summary>Bộ luật gắn bó. <see cref="Cozy"/> là luật của game (U8.2); <see cref="TypeScript"/> chỉ để phát lại golden vector TS.</summary>
    public enum BondRuleSet
    {
        /// <summary>Vuốt ve +5, cho ăn +3, tối đa <see cref="Catalog.CareRules.CozyBondDailyCap"/> / ngày UTC / rồng.</summary>
        Cozy,
        /// <summary>Luật gốc TS @ b33ec7a: +1 mỗi lần, tối đa 10 / ngày.</summary>
        TypeScript,
    }

    /// <summary>
    /// U8.1: cấp người chơi, nhiệm vụ chương, thành tựu 3 sao, nhiệm vụ ngày, cấp rồng và bậc habitat.
    /// Khối tùy chọn của save ("playerProgress", không nâng Schema), giống khối "battle" của U7.1.
    /// </summary>
    public sealed class PlayerProgress
    {
        /// <summary>(xp) Tổng XP người chơi tích lũy. Cấp là giá trị dẫn xuất (<see cref="PlayerLevels.LevelForXp"/>).</summary>
        public long TotalXp { get; set; }
        /// <summary>(counters) Bộ đếm trọn đời mà save cũ chưa có (xem <see cref="ProgressCounters"/>).</summary>
        public SortedDictionary<string, long> Counters { get; set; } = new SortedDictionary<string, long>(StringComparer.Ordinal);
        /// <summary>(achievementStars) ID thành tựu → số sao đã nhận 1..3.</summary>
        public SortedDictionary<string, int> AchievementStars { get; set; } = new SortedDictionary<string, int>(StringComparer.Ordinal);
        /// <summary>(story) Nhiệm vụ chương đã nhận, theo thứ tự catalog (luôn là tiền tố của catalog).</summary>
        public List<string> StoryClaimed { get; set; } = new List<string>();
        public DailyTasksState Daily { get; set; } = new DailyTasksState();
        /// <summary>(dragons) uid → cấp rồng. Chỉ giữ rồng còn trong save.</summary>
        public SortedDictionary<string, DragonLevelState> Dragons { get; set; } = new SortedDictionary<string, DragonLevelState>(StringComparer.Ordinal);
        /// <summary>(habitatTiers) habitatId → bậc 2..3. Không có mục = bậc 1.</summary>
        public SortedDictionary<string, int> HabitatTiers { get; set; } = new SortedDictionary<string, int>(StringComparer.Ordinal);
        /// <summary>(food) U8.2: kho thức ăn để rồng lên nấc. Save chưa có trường này nhận gói khởi đầu <see cref="FoodRules.StarterFood"/>.</summary>
        public long Food { get; set; } = FoodRules.StarterFood;
        /// <summary>(researchDone) U8.3: nghiên cứu có tên đã hoàn thành ở Nhà kính, theo thứ tự catalog.</summary>
        public List<string> ResearchDone { get; set; } = new List<string>();
        /// <summary>(clearedVeils) Cloud-veil gates the player has cleared ("gate_Act2A_…"), sorted Ordinal. Presentation decides when a
        /// gate's checklist is met; the save only remembers that it was cleared.</summary>
        public List<string> ClearedVeils { get; set; } = new List<string>();
        /// <summary>(bondRules) U8.2: luật gắn bó. Chỉ ghi vào save khi khác mặc định.</summary>
        public BondRuleSet BondRules { get; set; } = BondRuleSet.Cozy;
        /// <summary>(radiant) Cozy extras: uid của rồng Ánh Sắc (<see cref="RadiantRules"/>), sắp xếp Ordinal. Chỉ giữ rồng còn trong save.</summary>
        public List<string> Radiant { get; set; } = new List<string>();
        /// <summary>(islandProps) Cozy extras: đồ trang trí đặt tự do trên đảo, theo thứ tự đặt (<see cref="IslandPropRules"/>).</summary>
        public List<IslandPropPlacement> IslandProps { get; set; } = new List<IslandPropPlacement>();
        /// <summary>(rewardChoices) Gifts waiting for the player's pick, oldest first (<see cref="RewardChoiceRules"/>).</summary>
        public List<string> RewardChoices { get; set; } = new List<string>();
        /// <summary>(focus) Cozy extras: phiên tập trung Pomodoro (<see cref="FocusRules"/>).</summary>
        public FocusState Focus { get; set; } = new FocusState();

        public bool IsEmpty => TotalXp == 0 && Counters.Count == 0 && AchievementStars.Count == 0 && StoryClaimed.Count == 0
            && Daily.Day == null && Dragons.Count == 0 && HabitatTiers.Count == 0 && Food == FoodRules.StarterFood && BondRules == BondRuleSet.Cozy && ResearchDone.Count == 0
            && Radiant.Count == 0 && IslandProps.Count == 0 && ClearedVeils.Count == 0 && RewardChoices.Count == 0 && (Focus == null || Focus.IsEmpty);

        public long Counter(string id) => Counters.TryGetValue(id, out long n) ? n : 0;

        public DragonLevelState DragonOf(string uid) => uid != null && Dragons.TryGetValue(uid, out DragonLevelState d) ? d : null;

        public bool IsRadiant(string uid) => uid != null && Radiant.BinarySearch(uid, StringComparer.Ordinal) >= 0;

        public int HabitatTierOf(string habitatId) => habitatId != null && HabitatTiers.TryGetValue(habitatId, out int t) ? t : 1;

        public PlayerProgress Clone()
        {
            var c = (PlayerProgress)MemberwiseClone();
            c.Counters = new SortedDictionary<string, long>(Counters, StringComparer.Ordinal);
            c.AchievementStars = new SortedDictionary<string, int>(AchievementStars, StringComparer.Ordinal);
            c.StoryClaimed = new List<string>(StoryClaimed);
            c.Daily = Daily?.Clone();
            c.Dragons = new SortedDictionary<string, DragonLevelState>(StringComparer.Ordinal);
            foreach (var kv in Dragons) c.Dragons[kv.Key] = kv.Value.Clone();
            c.HabitatTiers = new SortedDictionary<string, int>(HabitatTiers, StringComparer.Ordinal);
            c.ResearchDone = new List<string>(ResearchDone);
            c.ClearedVeils = new List<string>(ClearedVeils);
            c.Radiant = new List<string>(Radiant);
            c.IslandProps = new List<IslandPropPlacement>(IslandProps);
            c.RewardChoices = new List<string>(RewardChoices);
            c.Focus = Focus?.Clone() ?? new FocusState();
            return c;
        }
    }

    /// <summary>Một món trang trí trên đảo. Tọa độ thế giới tính bằng milimét (số nguyên để tất định), xoay theo bậc 45°.</summary>
    public readonly struct IslandPropPlacement : IEquatable<IslandPropPlacement>
    {
        public IslandPropPlacement(string propId, int xMm, int yMm, int zMm, int rotY)
        {
            PropId = propId; XMm = xMm; YMm = yMm; ZMm = zMm; RotY = rotY;
        }

        public string PropId { get; }
        public int XMm { get; }
        public int YMm { get; }
        public int ZMm { get; }
        /// <summary>0, 45, …, 315.</summary>
        public int RotY { get; }

        public bool Equals(IslandPropPlacement o) => PropId == o.PropId && XMm == o.XMm && YMm == o.YMm && ZMm == o.ZMm && RotY == o.RotY;
        public override bool Equals(object obj) => obj is IslandPropPlacement o && Equals(o);
        public override int GetHashCode() => (PropId ?? "").GetHashCode() ^ XMm * 31 ^ ZMm * 17 ^ RotY;
    }

    /// <summary>Phiên tập trung Pomodoro của Zen Mode. Thoát sớm chỉ xóa phiên, không phạt.</summary>
    public sealed class FocusState
    {
        /// <summary>Lúc bắt đầu phiên đang chạy; null = không có phiên.</summary>
        public long? StartedAtMs { get; set; }
        /// <summary>"YYYY-MM-DD" (UTC) của <see cref="RewardedToday"/>.</summary>
        public string Day { get; set; }
        /// <summary>Số phiên đã nhận quà trong <see cref="Day"/>.</summary>
        public int RewardedToday { get; set; }
        /// <summary>Tổng phiên đã hoàn thành (kể cả phiên vượt giới hạn quà ngày).</summary>
        public long Completed { get; set; }

        public bool IsEmpty => StartedAtMs == null && Day == null && RewardedToday == 0 && Completed == 0;
        public FocusState Clone() => (FocusState)MemberwiseClone();
    }

    /// <summary>ID bộ đếm trọn đời trong <see cref="PlayerProgress.Counters"/> (đếm từ các event của lệnh).</summary>
    public static class ProgressCounters
    {
        /// <summary>Phần ăn rồng đã ăn (foodConsumed).</summary>
        public const string Feeds = "feeds";
        /// <summary>Lần vuốt ve (dragonPetted).</summary>
        public const string Pets = "pets";
        /// <summary>Lần quan sát được ghi (dragonObserved).</summary>
        public const string Observations = "observations";
        /// <summary>Phát hiện nghiên cứu (mỗi finding của dragonObserved / nightJournalWritten = 1 nghiên cứu).</summary>
        public const string Research = "research";
        /// <summary>Ca chăm sóc đã xuất viện (dragonDischarged).</summary>
        public const string Care = "care";
        /// <summary>Rồng lai nở ra có độ hiếm Rare trở lên.</summary>
        public const string RareBred = "rareBred";

        public static readonly IReadOnlyList<string> All = Array.AsReadOnly(new[] { Care, Feeds, Observations, Pets, RareBred, Research });
    }
}
