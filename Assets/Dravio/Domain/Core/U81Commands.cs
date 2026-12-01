using System.Collections.Generic;

namespace Dravio.Domain.Core
{
    // U8.1: cấp người chơi, nhiệm vụ chương, thành tựu 3 sao, nhiệm vụ ngày, bậc habitat. Lệnh và event mới, không đổi lệnh cũ.

    /// <summary>Nhận sao kế tiếp của một thành tựu 3 sao (★ → ★★ → ★★★, mỗi lệnh một sao).</summary>
    public sealed class ClaimStarAchievementCommand : GameCommand
    {
        public ClaimStarAchievementCommand(string requestId, string achievementId) : base(requestId) { AchievementId = achievementId; }
        public string AchievementId { get; }
        public override string Type => "claimStarAchievement";
        internal override bool IsWellFormed() => IsId(AchievementId);
    }

    /// <summary>Nhận nhiệm vụ chương đang mở (phải là nhiệm vụ kế tiếp trong catalog).</summary>
    public sealed class ClaimStoryMilestoneCommand : GameCommand
    {
        public ClaimStoryMilestoneCommand(string requestId, string milestoneId) : base(requestId) { MilestoneId = milestoneId; }
        public string MilestoneId { get; }
        public override string Type => "claimStoryMilestone";
        internal override bool IsWellFormed() => IsId(MilestoneId);
    }

    /// <summary>Nhận một nhiệm vụ ngày (<see cref="TaskId"/>), hoặc rương ngày khi <see cref="TaskId"/> = <see cref="ChestId"/>.</summary>
    public sealed class ClaimDailyTaskCommand : GameCommand
    {
        public const string ChestId = "DAILY_CHEST";
        public ClaimDailyTaskCommand(string requestId, string taskId) : base(requestId) { TaskId = taskId; }
        public string TaskId { get; }
        public override string Type => "claimDailyTask";
        internal override bool IsWellFormed() => IsId(TaskId);
    }

    /// <summary>Nâng bậc habitat đã mở lên bậc kế (Tier 1 → 2 ở Player Lv 5, 2 → 3 ở Lv 10).</summary>
    public sealed class UpgradeHabitatTierCommand : GameCommand
    {
        public UpgradeHabitatTierCommand(string requestId, string habitatId) : base(requestId) { HabitatId = habitatId; }
        public string HabitatId { get; }
        public override string Type => "upgradeHabitatTier";
        internal override bool IsWellFormed() => IsId(HabitatId);
    }

    /// <summary>U8.3: hoàn thành một nghiên cứu có tên ở Nhà kính (<see cref="Progression.ResearchCatalog"/>), trả bằng vàng.</summary>
    public sealed class CompleteResearchCommand : GameCommand
    {
        public CompleteResearchCommand(string requestId, string researchId) : base(requestId) { ResearchId = researchId; }
        public string ResearchId { get; }
        public override string Type => "completeResearch";
        internal override bool IsWellFormed() => IsId(ResearchId);
    }

    public sealed class ResearchCompleted : DomainEvent
    {
        public ResearchCompleted(string researchId, long goldMicro) { ResearchId = researchId; GoldMicro = goldMicro; }
        public override string Type => "researchCompleted";
        public string ResearchId { get; }
        public long GoldMicro { get; }
    }

    /// <summary>U8.2: đổi vàng lấy thức ăn ở sạp chợ (<see cref="Progression.FoodRules"/>), <see cref="Packs"/> gói một lần.</summary>
    public sealed class BuyFoodCommand : GameCommand
    {
        public BuyFoodCommand(string requestId, int packs) : base(requestId) { Packs = packs; }
        public int Packs { get; }
        public override string Type => "buyFood";
        internal override bool IsWellFormed() => Packs >= 1 && Packs <= Progression.FoodRules.MaxPacksPerOrder;
    }

    public sealed class FoodPurchased : DomainEvent
    {
        public FoodPurchased(int packs, long goldMicro, long food, long foodTotal) { Packs = packs; GoldMicro = goldMicro; Food = food; FoodTotal = foodTotal; }
        public override string Type => "foodPurchased";
        public int Packs { get; }
        public long GoldMicro { get; }
        public long Food { get; }
        /// <summary>Kho thức ăn sau khi mua.</summary>
        public long FoodTotal { get; }
    }

    /// <summary>XP người chơi tăng. FromLevel &lt; ToLevel khi lên cấp (có thể nhiều cấp một lần).</summary>
    public sealed class PlayerXpGained : DomainEvent
    {
        public PlayerXpGained(string source, string sourceId, int amount, long totalXp, int fromLevel, int toLevel)
        {
            Source = source; SourceId = sourceId; Amount = amount; TotalXp = totalXp; FromLevel = fromLevel; ToLevel = toLevel;
        }
        public override string Type => "playerXpGained";
        /// <summary>Xem <see cref="Progression.PlayerXpSource"/>.</summary>
        public string Source { get; }
        /// <summary>ID liên quan (habitat, rồng, nhiệm vụ…), có thể null.</summary>
        public string SourceId { get; }
        public int Amount { get; }
        public long TotalXp { get; }
        public int FromLevel { get; }
        public int ToLevel { get; }
        public bool LeveledUp => ToLevel > FromLevel;
    }

    /// <summary>
    /// Rồng nhận một nấc cho ăn. Capped = true khi đã chạm trần cấp; OutOfFood = true khi kho thiếu thức ăn (U8.2).
    /// Hai trường hợp đó không nhận nấc và không tốn thức ăn.
    /// </summary>
    public sealed class DragonFeedStep : DomainEvent
    {
        public DragonFeedStep(string dragonUid, int level, int feedStep, bool leveledUp, bool capped, long foodSpent = 0, bool outOfFood = false)
        {
            DragonUid = dragonUid; Level = level; FeedStep = feedStep; LeveledUp = leveledUp; Capped = capped; FoodSpent = foodSpent; OutOfFood = outOfFood;
        }
        public long FoodSpent { get; }
        public bool OutOfFood { get; }
        public override string Type => "dragonFeedStep";
        public string DragonUid { get; }
        public int Level { get; }
        public int FeedStep { get; }
        public bool LeveledUp { get; }
        public bool Capped { get; }
    }

    public sealed class StarAchievementClaimed : DomainEvent
    {
        public StarAchievementClaimed(string achievementId, int stars, int xp) { AchievementId = achievementId; Stars = stars; Xp = xp; }
        public override string Type => "starAchievementClaimed";
        public string AchievementId { get; }
        public int Stars { get; }
        public int Xp { get; }
    }

    public sealed class StoryMilestoneClaimed : DomainEvent
    {
        public StoryMilestoneClaimed(string milestoneId, int xp) { MilestoneId = milestoneId; Xp = xp; }
        public override string Type => "storyMilestoneClaimed";
        public string MilestoneId { get; }
        public int Xp { get; }
    }

    /// <summary>Sinh bộ nhiệm vụ ngày mới.</summary>
    public sealed class DailyTasksRolled : DomainEvent
    {
        public DailyTasksRolled(string day, IReadOnlyList<string> taskIds) { Day = day; TaskIds = taskIds; }
        public override string Type => "dailyTasksRolled";
        public string Day { get; }
        public IReadOnlyList<string> TaskIds { get; }
    }

    public sealed class DailyTaskClaimed : DomainEvent
    {
        public DailyTaskClaimed(string day, string taskId, int xp) { Day = day; TaskId = taskId; Xp = xp; }
        public override string Type => "dailyTaskClaimed";
        public string Day { get; }
        /// <summary>ID nhiệm vụ hoặc <see cref="ClaimDailyTaskCommand.ChestId"/>.</summary>
        public string TaskId { get; }
        public int Xp { get; }
    }

    public sealed class HabitatTierUpgraded : DomainEvent
    {
        public HabitatTierUpgraded(string habitatId, int fromTier, int toTier) { HabitatId = habitatId; FromTier = fromTier; ToTier = toTier; }
        public override string Type => "habitatTierUpgraded";
        public string HabitatId { get; }
        public int FromTier { get; }
        public int ToTier { get; }
    }
}

namespace Dravio.Domain.Core
{
    /// <summary>Picks one gift for a pending offer (<see cref="Progression.RewardChoiceRules"/>): key "daily:&lt;day&gt;" or "story:&lt;id&gt;".</summary>
    public sealed class ChooseRewardCommand : GameCommand
    {
        public ChooseRewardCommand(string requestId, string key, string option) : base(requestId) { Key = key; Option = option; }
        public string Key { get; }
        public string Option { get; }
        public override string Type => "chooseReward";
        internal override bool IsWellFormed() => Progression.RewardChoiceRules.IsKey(Key) && Progression.RewardChoiceRules.IsOption(Option);
    }

    public sealed class RewardChosen : DomainEvent
    {
        public RewardChosen(string key, string option, long food, long goldMicro, long eachMaterial)
        { Key = key; Option = option; Food = food; GoldMicro = goldMicro; EachMaterial = eachMaterial; }
        public override string Type => "rewardChosen";
        public string Key { get; }
        public string Option { get; }
        public long Food { get; }
        public long GoldMicro { get; }
        /// <summary>Amount of each of <see cref="Progression.RewardChoiceRules.MaterialIds"/>.</summary>
        public long EachMaterial { get; }
    }
}
