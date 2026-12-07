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
        public void AutoBattle_CompletesDeterministicMatchWithSameSeed()
        {
            var s=Fresh();var d=s.Dragons[0];s.PlayerProgress.Dragons[d.Uid]=new DragonLevelState{Level=12};
            var team=new[]{d.Uid};uint seed=BattleUiPolicy.Seed(s,"meadow_1",T0);
            var a=BattleRules.CreateSession(s,"meadow_1",team,seed);
            var b=BattleRules.CreateSession(s,"meadow_1",team,seed);
            int guard=0;
            while(!a.IsOver&&guard++<ClaimBattleCommand.MaxChoices)Assert.That(BattleUiPolicy.AutoStep(a,seed),Is.True);
            guard=0;while(!b.IsOver&&guard++<ClaimBattleCommand.MaxChoices)Assert.That(BattleUiPolicy.AutoStep(b,seed),Is.True);
            Assert.That(a.IsOver&&b.IsOver,Is.True);
            Assert.That(a.Outcome,Is.EqualTo(b.Outcome));
            Assert.That(a.PlayerChoices,Is.EqualTo(b.PlayerChoices));
            Assert.That(a.Log.Select(e=>BattleUiPolicy.LogLine(a,e,true)),Is.EqualTo(b.Log.Select(e=>BattleUiPolicy.LogLine(b,e,true))));
            Assert.That(BattleUiPolicy.AutoStep(a,seed),Is.False);
            var result=CommandDispatcher.Dispatch(s,BattleUiPolicy.Claim("auto-win","meadow_1",team,seed,a),new FixedClock(T0));
            Assert.That(result.Ok,Is.EqualTo(a.Outcome==BattleOutcome.PlayerWon));
        }

        [Test]
        public void MultiElementClaimCarriesModeAndUsesInheritedAttack()
        {
            var s=Fresh();var d=s.Dragons[0];s.PlayerProgress.Dragons[d.Uid]=new DragonLevelState{Level=12};
            s.DragonSkills[d.Uid]=new DragonSkillState{InheritedElemental="crystal_shield"};
            var team=new[]{d.Uid};uint seed=BattleUiPolicy.Seed(s,"meadow_1",T0);
            var b=BattleRules.CreateSession(s,"meadow_1",team,seed,multiElement:true);
            Assert.That(b.PlayerTeam[0].Spec.TryGetSkill("jade_wave",out _),Is.True);
            Assert.That(PassportPolicy.For(s,d,true).CombatElements,Does.Contain("Nước"));
            while(!b.IsOver)Assert.That(BattleUiPolicy.AutoStep(b,seed),Is.True);
            var claim=BattleUiPolicy.Claim("multi-win","meadow_1",team,seed,b);
            Assert.That(claim.MultiElement,Is.True);
            Assert.That(claim.Tactical,Is.False);
            Assert.That(CommandDispatcher.Dispatch(s,claim,new FixedClock(T0)).Ok,Is.EqualTo(b.Outcome==BattleOutcome.PlayerWon));
        }

        [Test]
        public void TacticalClaimCarriesExactSessionMode()
        {
            var s=Fresh();var d=s.Dragons[0];s.PlayerProgress.Dragons[d.Uid]=new DragonLevelState{Level=12};
            var team=new[]{d.Uid};uint seed=BattleUiPolicy.Seed(s,"meadow_1",T0);
            var b=BattleRules.CreateSession(s,"meadow_1",team,seed,true);
            while(!b.IsOver)Assert.That(BattleUiPolicy.AutoStep(b,seed),Is.True);
            var claim=BattleUiPolicy.Claim("tactical-win","meadow_1",team,seed,b);
            Assert.That(claim.Tactical,Is.True);
            Assert.That(CommandDispatcher.Dispatch(s,claim,new FixedClock(T0)).Ok,Is.EqualTo(b.Outcome==BattleOutcome.PlayerWon));
        }

        [Test]
        public void ArenaPagingAndSaveIdentity()
        {
            Assert.That(BattleUiPolicy.PageCount(0,12),Is.EqualTo(1));
            Assert.That(BattleUiPolicy.PageCount(13,12),Is.EqualTo(2));
            Assert.That(BattleUiPolicy.PageCount(9,6),Is.EqualTo(2));
            var s=Fresh();Assert.That(BattleUiPolicy.SameBattleSave(s,s.SaveId),Is.True);
            Assert.That(BattleUiPolicy.SameBattleSave(s,"other-save"),Is.False);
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
