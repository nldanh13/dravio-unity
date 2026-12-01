using System.Linq;
using Dravio.Domain;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;
using Dravio.Domain.Queries;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Expedition modal: route cards and departure panel follow the canonical queries, never invent rewards.</summary>
    public sealed class ExpeditionPlannerPolicyTests
    {
        const long Now=1795000000000;
        static GameState New()=>InitialStateFactory.Create("expedition-planner",Now,Rng.Create(1));
        static GameState Adult()
        {
            var s=New();s.Dragons[0].XpSec=SpeciesCatalog.Get(s.Dragons[0].SpeciesId).GrowthTimeSec;
            return s;
        }

        [Test]
        public void Route_cards_show_catalog_range_duration_and_status()
        {
            var cards=ExpeditionPlannerPolicy.Routes(Adult(),true);
            Assert.That(cards.Select(c=>c.RouteId),Is.EqualTo(ExpeditionCatalog.Routes.Select(r=>r.Id)));
            var forest=cards.Single(c=>c.RouteId=="origin_forest");
            var cat=ExpeditionCatalog.Routes.Single(r=>r.Id=="origin_forest");
            Assert.That(forest.Available,Is.True);
            Assert.That(forest.Title,Is.EqualTo("Rừng Khởi Nguyên"));
            Assert.That(forest.Zone,Is.EqualTo("Khởi Nguyên"));
            Assert.That(forest.Duration,Is.EqualTo(ExpeditionPresentation.Remaining(cat.DurationMs)));
            Assert.That(forest.Materials,Does.EndWith("tổng "+cat.MinQty+"–"+cat.MaxQty));
            Assert.That(forest.Status,Is.EqualTo("Sẵn sàng khởi hành"));
            Assert.That(cards.Single(c=>c.RouteId=="ocean_reef").Available,Is.False,"Ocean stays locked on a new save");
            Assert.That(ExpeditionPlannerPolicy.DefaultRoute(cards,"missing"),Is.EqualTo("origin_forest"));
            Assert.That(ExpeditionPlannerPolicy.DefaultRoute(cards,"ocean_reef"),Is.EqualTo("ocean_reef"));

            var baby=ExpeditionPlannerPolicy.Routes(New(),false).Single(c=>c.RouteId=="origin_forest");
            Assert.That((baby.Available,baby.Status),Is.EqualTo((false,"No suitable dragon yet")));
        }

        [Test]
        public void Chips_and_auto_pick_follow_canonical_eligibility()
        {
            var s=New();var uid=s.Dragons[0].Uid;
            var chip=ExpeditionPlannerPolicy.Chips(s,"origin_forest",true).Single();
            Assert.That(chip.Eligible,Is.EqualTo(Ecosystem.ExpeditionEligibility(s,"origin_forest",uid,out _)==null));
            Assert.That(chip.Eligible,Is.False);
            Assert.That(ExpeditionPlannerPolicy.AutoPick(s,"origin_forest"),Is.Null,"never suggests a dragon that cannot leave");
            Assert.That(ExpeditionPlannerPolicy.KeepOrPick(s,"origin_forest",null),Is.EqualTo(uid),"still shows why it is blocked");

            s=Adult();
            Assert.That(ExpeditionPlannerPolicy.AutoPick(s,"origin_forest"),Is.EqualTo(uid));
            Assert.That(ExpeditionPresentation.CanStart(s,"origin_forest",ExpeditionPlannerPolicy.AutoPick(s,"origin_forest"),out _),Is.True);
            Assert.That(ExpeditionPlannerPolicy.KeepOrPick(s,"origin_forest","gone"),Is.EqualTo(uid));
            Assert.That(ExpeditionPlannerPolicy.AutoPick(s,"ocean_reef"),Is.Null);
            Assert.That(ExpeditionPlannerPolicy.AutoPick(s,"missing"),Is.Null);
            var route=ExpeditionPresentation.Route(s,"origin_forest");
            Assert.That(ExpeditionPlannerPolicy.DepartLabel(route,true),Is.EqualTo("Khởi hành · 00:15:00"));
        }

        [Test]
        public void Trip_shows_countdown_then_committed_rewards()
        {
            var s=Adult();var uid=s.Dragons[0].Uid;
            Assert.That(ExpeditionPlannerPolicy.Current(s,Now,true),Is.Null);
            var clock=new FixedClock(Now);
            var r=CommandDispatcher.Dispatch(s,new StartExpeditionCommand("go","origin_forest",uid),clock);
            Assert.That(r.Ok,Is.True,r.Error?.ToString());
            s=r.State;
            var trip=ExpeditionPlannerPolicy.Current(s,Now,true);
            Assert.That((trip.Ready,trip.CanClaim,trip.Rewards),Is.EqualTo((false,false,(string)null)),"rewards stay hidden while away");
            Assert.That(trip.Status,Is.EqualTo("Còn 00:15:00"));
            Assert.That(ExpeditionPlannerPolicy.Routes(s,true).Single(c=>c.RouteId=="origin_forest").Available,Is.False,"one slot");

            clock.Set(s.Expedition.FinishAtMs);
            var tick=CommandDispatcher.Dispatch(s,new AdvanceTimeCommand("offline",AdvanceMode.Offline),clock);
            Assert.That(tick.Ok,Is.True,tick.Error?.ToString());
            s=tick.State;
            trip=ExpeditionPlannerPolicy.Current(s,clock.NowMs(),true);
            Assert.That((trip.Ready,trip.CanClaim),Is.EqualTo((true,true)));
            int total=s.Expedition.Rewards.Sum(x=>x.Value);
            Assert.That(trip.Rewards,Is.Not.Empty);
            Assert.That(trip.Rewards.Split(',').Sum(p=>int.Parse(p.Split('×')[1])),Is.EqualTo(total));
        }
    }
}
