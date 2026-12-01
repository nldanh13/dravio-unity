using System.Linq;
using Dravio.Domain.Core;
using Dravio.Domain.Economy;
using Dravio.Domain.Progression;
using NUnit.Framework;
using static Dravio.Domain.Tests.Support.Fixtures;

namespace Dravio.Domain.Tests
{
    /// <summary>Owner rule 2026-12: daily chest and chapter claims offer one gift (food / gold / wood + seed), chapter ×3.</summary>
    public sealed class RewardChoiceTests
    {
        [Test]
        public void Chapter_claim_offers_a_gift_that_is_taken_once()
        {
            var (s, clock) = NewGame();
            Assert.That(RewardChoiceRules.Pending(s), Is.Empty);
            var claimed = Ok(s, new ClaimStoryMilestoneCommand(Rid(), "STORY_01_FIRST_HEARTBEAT"), clock);
            Assert.That(claimed.Events.OfType<RewardChosen>(), Is.Empty, "the claim itself grants nothing new");
            Assert.That(claimed.State.PlayerProgress.TotalXp, Is.EqualTo(60), "chapter XP unchanged");
            s = claimed.State;
            string key = RewardChoiceRules.StoryKey("STORY_01_FIRST_HEARTBEAT");
            Assert.That(RewardChoiceRules.Pending(s), Is.EqualTo(new[] { key }));

            long gold = s.Player.Gold.Micro;
            var r = Ok(s, new ChooseRewardCommand(Rid(), key, RewardChoiceRules.Gold), clock);
            var e = r.Events.OfType<RewardChosen>().Single();
            Assert.That((e.Key, e.Option, e.GoldMicro), Is.EqualTo((key, RewardChoiceRules.Gold, MicroGold.FromWholeGold(60).Micro)));
            Assert.That(r.State.Player.Gold.Micro - gold, Is.EqualTo(MicroGold.FromWholeGold(60).Micro));
            Assert.That(RewardChoiceRules.Pending(r.State), Is.Empty);
            Fail(r.State, new ChooseRewardCommand(Rid(), key, RewardChoiceRules.Food), clock, DomainErrorCode.InvalidCommand);
        }

        [Test]
        public void Daily_chest_offers_the_small_gift_and_options_pay_as_listed()
        {
            var (s, clock) = NewGame();
            s = Ok(s, Online(), clock).State;
            DailyTasksState daily = s.PlayerProgress.Daily;
            foreach (string id in daily.TaskIds)
                foreach (string c in DailyTasks.Get(id).Counters)
                    if (ProgressCounters.All.Contains(c)) s.PlayerProgress.Counters[c] = s.PlayerProgress.Counter(c) + DailyTasks.Get(id).Target;
                    else if (c == DailyTasks.BattleWins) s.BattleProgress.Wins += 1;
            foreach (string id in daily.TaskIds) s = Ok(s, new ClaimDailyTaskCommand(Rid(), id), clock).State;
            Assert.That(RewardChoiceRules.Pending(s), Is.Empty, "tasks alone offer nothing");
            s = Ok(s, new ClaimDailyTaskCommand(Rid(), ClaimDailyTaskCommand.ChestId), clock).State;
            string key = RewardChoiceRules.DailyKey(daily.Day);
            Assert.That(RewardChoiceRules.Pending(s), Is.EqualTo(new[] { key }));

            var food = Ok(s, new ChooseRewardCommand(Rid(), key, RewardChoiceRules.Food), clock).State;
            Assert.That(food.PlayerProgress.Food - s.PlayerProgress.Food, Is.EqualTo(30));
            var mats = Ok(s, new ChooseRewardCommand(Rid(), key, RewardChoiceRules.Materials), clock).State;
            foreach (string m in RewardChoiceRules.MaterialIds)
                Assert.That(mats.Player.Inventory[m] - (s.Player.Inventory.TryGetValue(m, out long had) ? had : 0), Is.EqualTo(3));
            Assert.That(RewardChoiceRules.Amounts(RewardChoiceRules.StoryKey("x"), RewardChoiceRules.Materials), Is.EqualTo((0L, 0L, 9L)));
        }

        [Test]
        public void Unknown_or_malformed_choices_are_refused_without_change()
        {
            var (s, clock) = NewGame();
            Fail(s, new ChooseRewardCommand(Rid(), RewardChoiceRules.DailyKey("2026-12-01"), RewardChoiceRules.Food), clock, DomainErrorCode.InvalidCommand);
            Fail(s, new ChooseRewardCommand(Rid(), "bonus:anything", RewardChoiceRules.Food), clock, DomainErrorCode.InvalidCommand);
            s.PlayerProgress.RewardChoices.Add(RewardChoiceRules.DailyKey("2026-12-01"));
            Fail(s, new ChooseRewardCommand(Rid(), RewardChoiceRules.DailyKey("2026-12-01"), "gems"), clock, DomainErrorCode.InvalidCommand);
            Assert.That(s.PlayerProgress.Clone().RewardChoices, Is.EqualTo(s.PlayerProgress.RewardChoices));
            Assert.That(s.PlayerProgress.IsEmpty, Is.False);
        }
    }
}
