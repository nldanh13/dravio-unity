using System;
using System.Collections.Generic;
using Dravio.Domain.Core;
using Dravio.Domain.Economy;

namespace Dravio.Domain.Progression
{
    /// <summary>
    /// Game-only rule (owner decision 2026-12): after the daily chest or a chapter milestone is claimed, the player also picks
    /// one gift: food, gold, or wood + seed. The chapter gift is <see cref="StoryMultiplier"/>× the daily one.
    /// The existing claims are unchanged (same XP and events); the offer is kept in <c>playerProgress.rewardChoices</c>
    /// until <see cref="ChooseRewardCommand"/> takes it, so saves from before the rule have no pending gift and nothing
    /// is granted retroactively.
    /// </summary>
    public static class RewardChoiceRules
    {
        public const string Food = "food", Gold = "gold", Materials = "materials";
        public static readonly IReadOnlyList<string> Options = Array.AsReadOnly(new[] { Food, Gold, Materials });

        /// <summary>Daily-chest amounts: worth about 20 G each at the market rate (10 G = 15 food).</summary>
        public const long FoodSmall = 30, GoldSmall = 20, MaterialSmall = 3;
        public const int StoryMultiplier = 3;
        public static readonly IReadOnlyList<string> MaterialIds = Array.AsReadOnly(new[] { "wood", "seed" });

        public const string DailyPrefix = "daily:", StoryPrefix = "story:";
        public static string DailyKey(string day) => DailyPrefix + day;
        public static string StoryKey(string milestoneId) => StoryPrefix + milestoneId;

        public static bool IsKey(string key) =>
            key != null && key.Length <= 80 &&
            ((key.StartsWith(DailyPrefix, StringComparison.Ordinal) && key.Length > DailyPrefix.Length) ||
             (key.StartsWith(StoryPrefix, StringComparison.Ordinal) && key.Length > StoryPrefix.Length));

        public static bool IsOption(string option) => option == Food || option == Gold || option == Materials;

        public static int Multiplier(string key) => key != null && key.StartsWith(StoryPrefix, StringComparison.Ordinal) ? StoryMultiplier : 1;

        /// <summary>What one option gives for a key: food, whole gold, and each of <see cref="MaterialIds"/>.</summary>
        public static (long food, long gold, long eachMaterial) Amounts(string key, string option)
        {
            int m = Multiplier(key);
            switch (option)
            {
                case Food: return (FoodSmall * m, 0, 0);
                case Gold: return (0, GoldSmall * m, 0);
                case Materials: return (0, 0, MaterialSmall * m);
                default: return (0, 0, 0);
            }
        }

        public static IReadOnlyList<string> Pending(GameState s) => (IReadOnlyList<string>)s?.PlayerProgress?.RewardChoices ?? Array.Empty<string>();

        /// <summary>Adds an offer once (called by the daily-chest and chapter claims).</summary>
        internal static void Offer(GameState s, string key)
        {
            if (s.PlayerProgress == null) s.PlayerProgress = new PlayerProgress();
            if (!s.PlayerProgress.RewardChoices.Contains(key)) s.PlayerProgress.RewardChoices.Add(key);
        }

        public static DomainErrorCode? Check(GameState s, string key, string option)
        {
            if (!IsKey(key) || !IsOption(option)) return DomainErrorCode.InvalidCommand;
            if (s.PlayerProgress == null || !s.PlayerProgress.RewardChoices.Contains(key)) return DomainErrorCode.InvalidCommand;
            return null;
        }

        public static DomainErrorCode? Apply(GameState s, string key, string option, List<DomainEvent> events)
        {
            DomainErrorCode? err = Check(s, key, option);
            if (err != null) return err;
            var (food, gold, each) = Amounts(key, option);
            PlayerProgress p = s.PlayerProgress;
            if (food > 0) p.Food = checked(p.Food + food);
            MicroGold goldMicro = MicroGold.FromWholeGold(gold);
            if (gold > 0) s.Player.Gold = s.Player.Gold + goldMicro;
            if (each > 0)
                foreach (string id in MaterialIds)
                    s.Player.Inventory[id] = checked((s.Player.Inventory.TryGetValue(id, out long cur) ? cur : 0) + each);
            p.RewardChoices.Remove(key);
            events.Add(new RewardChosen(key, option, food, goldMicro.Micro, each));
            return null;
        }
    }
}
