using System.Linq;
using Dravio.Domain;
using Dravio.Domain.Battle;
using Dravio.Domain.Core;
using Dravio.Domain.Progression;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>The arena modal end to end: stage list, team pick, playing a fight with the buttons it shows, claiming the win.</summary>
    public sealed class BattleUiPolicyTests
    {
        const long T0 = 1_793_520_000_000;
        static GameState Fresh() => InitialStateFactory.Create("arena", T0, Rng.Create(21));

        [Test]
        public void Stage_list_and_team_pick_explain_what_is_locked()
        {
            var s = Fresh();
            var stages = BattleUiPolicy.Stages(s, T0, true);
            Assert.That(stages.Count, Is.EqualTo(BattleCampaign.All.Count));
            Assert.That((stages[0].Unlocked, stages[1].Unlocked), Is.EqualTo((true, false)), "first stage open, the next after a win");
            Assert.That(stages[0].Title, Is.EqualTo("Đồng Cỏ 1"));
            Assert.That(stages[0].Reward, Does.Contain("G"));
            var team = BattleUiPolicy.Candidates(s, true);
            Assert.That(team.Single().Blocked, Is.EqualTo("Cần Lv " + BattleStatRules.MinLevel), "a new Emberling is too young to fight");
            Assert.That(BattleUiPolicy.StarText(2), Is.EqualTo("★★☆"));
        }

        [Test]
        public void A_fight_played_with_the_shown_buttons_is_accepted_by_the_domain()
        {
            var s = Fresh();
            var d = s.Dragons[0];
            s.PlayerProgress.Dragons[d.Uid] = new DragonLevelState { Level = 12 };
            var team = new[] { d.Uid };
            Assert.That(BattleUiPolicy.Candidates(s, false).Single().CanFight, Is.True);
            Assert.That(BattleRules.CheckStart(s, "meadow_1", team), Is.Null);

            uint seed = BattleUiPolicy.Seed(s, "meadow_1", T0);
            var b = BattleRules.CreateSession(s, "meadow_1", team, seed);
            int guard = 0;
            while (!b.IsOver && guard++ < 200)
            {
                var choices = b.LegalChoices();
                Assert.That(choices.Count, Is.GreaterThan(0));
                foreach (var c in choices) Assert.That(BattleUiPolicy.ChoiceLabel(b, c, true), Is.Not.Empty);
                b.Submit(choices[0]);
            }
            Assert.That(b.IsOver, Is.True);
            Assert.That(b.Log.Select(e => BattleUiPolicy.LogLine(b, e, true)).All(l => l.Length > 0), Is.True);
            Assert.That(BattleUiPolicy.Result(b, true), Is.Not.Empty);

            var r = CommandDispatcher.Dispatch(s, BattleUiPolicy.Claim("claim-1", "meadow_1", team, seed, b), new FixedClock(T0));
            if (b.Outcome == BattleOutcome.PlayerWon)
            {
                Assert.That(r.Ok, Is.True, r.Error?.ToString());
                Assert.That(r.Events.OfType<BattleWon>().Single().Stars, Is.EqualTo(BattleUiPolicy.Stars(b)));
                Assert.That(BattleUiPolicy.Stages(r.State, T0, true)[1].Unlocked, Is.True, "the win opens the next stage");
            }
            else Assert.That(r.Ok, Is.False, "a lost fight is not paid");
        }
    }
}
