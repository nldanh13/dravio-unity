using System.Linq;
using Dravio.Domain;
using Dravio.Domain.Core;
using Dravio.Domain.Progression;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Wave 3 of the UI/UX spec: nest (3.2), greenhouse (3.3), build tray (3.6).</summary>
    public sealed class Wave3PolicyTests
    {
        const long T0=1_793_520_000_000;
        static GameState Fresh()=>InitialStateFactory.Create("wave3",T0,Rng.Create(11));

        [Test]
        public void Nest_shows_only_real_eggs_with_progress_and_a_pack_shop()
        {
            var s=Fresh();
            Assert.That(NestPolicy.Eggs(s,T0,true),Is.Empty,"a new save has no egg waiting");
            var r=CommandDispatcher.Dispatch(s,new BuyPackCommand("buy",  "starter"),new FixedClock(T0));
            Assert.That(r.Ok,Is.True,r.Error?.ToString());
            var eggs=NestPolicy.Eggs(r.State,T0,true);
            Assert.That(eggs.Count,Is.EqualTo(1));
            Assert.That((eggs[0].Kind,eggs[0].CanHatch,eggs[0].Progress),Is.EqualTo((NestPolicy.EggKind.Pack,true,1f)));
            var shop=NestPolicy.Shop(s,true);
            Assert.That(shop.Select(x=>x.id),Is.EqualTo(new[]{"starter","elemental","mystic","astral"}));
            Assert.That(shop[0].label,Does.StartWith("Khởi đầu · "));
            Assert.That(NestPolicy.Remaining(61_000,true),Is.EqualTo("Còn 1 phút 1s"));
            Assert.That(NestPolicy.SuggestName(-1),Is.EqualTo("Taro"));
        }

        [Test]
        public void FirstEggTargetIsCanonicalAndStaleIdentityIsRejected()
        {
            var s=InitialStateFactory.CreateFirstEgg("v21-egg",T0,Rng.Create(17));
            var e=NestPolicy.Eggs(s,T0,true).Single();
            Assert.That(e.Id,Is.EqualTo(s.PendingPack.Id));
            Assert.That(NestPolicy.TryChooseHatchTarget(s,e,T0,out var target,out var reason),Is.True);
            Assert.That(reason,Is.Null);
            Assert.That(target.HabitatId,Is.EqualTo("origin_meadow"));
            var r=CommandDispatcher.Dispatch(s,new ClaimPackCommand("v21-hatch",target),new FixedClock(T0));
            Assert.That(r.Ok,Is.True,r.Error?.ToString());
            Assert.That(NestPolicy.TryChooseHatchTarget(r.State,e,T0,out _,out _),Is.False);
            Assert.That(r.State.Dragons.Count,Is.EqualTo(1));
        }

        [Test]
        public void Mystery_egg_until_the_species_was_hatched_once()
        {
            var s=Fresh();
            Assert.That(NestPolicy.EggTitle(s,"leviathan",true),Is.EqualTo("Trứng bí ẩn"));
            s.Codex.First().TotalHatched=1;
            Assert.That(NestPolicy.EggTitle(s,s.Codex.First().SpeciesId,false),Does.StartWith("Egg: "));
        }

        [Test]
        public void Greenhouse_research_cards_follow_the_domain_checks()
        {
            var s=Fresh();
            var cards=GreenhousePolicy.Research(s,true);
            Assert.That(cards.Select(c=>c.State),Is.EqualTo(new[]{GreenhousePolicy.ResearchState.NeedLevel,GreenhousePolicy.ResearchState.Locked,GreenhousePolicy.ResearchState.Locked}));
            Assert.That(cards[0].Status,Is.EqualTo("Cần cấp 3"));
            Assert.That(cards[0].Unlock,Is.EqualTo("Mở khóa: Bờ Cát Thủy Vực"));
            s.PlayerProgress.TotalXp=PlayerLevels.TotalXpForLevel(3);
            Assert.That(GreenhousePolicy.Research(s,true)[0].State,Is.EqualTo(GreenhousePolicy.ResearchState.NeedGold),"150 G < 400 G");
            s.Player.Gold=MicroGold.FromWholeGold(500);
            Assert.That(GreenhousePolicy.Research(s,true)[0].State,Is.EqualTo(GreenhousePolicy.ResearchState.Ready));
            s.PlayerProgress.ResearchDone.Add("R_ANCIENT_STREAM");
            Assert.That(GreenhousePolicy.Research(s,false).Select(c=>c.Status).Take(2),Is.EqualTo(new[]{"Done","Needs level 7"}));
        }

        [Test]
        public void Breeding_forecast_explains_missing_parents()
        {
            var s=Fresh();
            Assert.That(GreenhousePolicy.Parents(s),Is.Empty,"the starter is a baby");
            Assert.That(GreenhousePolicy.Forecast(s,null,null,T0,true),Does.StartWith("Chọn hai rồng"));
            Assert.That(GreenhousePolicy.Forecast(s,"a","a",T0,false),Is.EqualTo("Pick two different dragons."));
        }

        [Test]
        public void Restoration_quote_uses_domain_cost_and_changes_after_real_build()
        {
            var s=Fresh();
            var poor=BuildingProgressPolicy.Quote(s,T0);
            Assert.That(poor.NextProjectCostGoldMicro,Is.EqualTo(20_000_000_000L));
            Assert.That(poor.NextProjectBlockedBy,Is.EqualTo("not-enough-gold"));
            s.Player.Gold=MicroGold.FromWholeGold(100_000);
            var funded=BuildingProgressPolicy.Quote(s,T0);
            Assert.That(funded.NextProjectBlockedBy,Is.Null);
            Assert.That(BuildingProgressPolicy.SameProjectQuote(poor,funded),Is.True);
            var r=CommandDispatcher.Dispatch(s,new BuildSanctuaryProjectCommand("v20-project"),new FixedClock(T0));
            Assert.That(r.Ok,Is.True,r.Error?.ToString());
            Assert.That(r.State.SanctuaryProjectsBuilt,Is.EqualTo(1));
            Assert.That(r.State.Player.Gold.Micro,Is.EqualTo(80_000_000_000L));
            Assert.That(BuildingProgressPolicy.SameProjectQuote(funded,BuildingProgressPolicy.Quote(r.State,T0)),Is.False);
            Assert.That(BuildingProgressPolicy.HallAppearance(0),Is.EqualTo(1));
            Assert.That(BuildingProgressPolicy.HallAppearance(4),Is.EqualTo(2));
            Assert.That(BuildingProgressPolicy.HallAppearance(8),Is.EqualTo(3));
        }

        [Test]
        public void Build_tray_lists_open_realm_plots_with_their_next_step()
        {
            var s=Fresh();
            var cards=BuildTrayPolicy.Cards(s,true);
            Assert.That(cards.Select(c=>c.HabitatId),Is.EquivalentTo(new[]{"origin_meadow","origin_pondbank","origin_warm_rocks"}),"only the open Origin realm");
            var meadow=cards.Single(c=>c.HabitatId=="origin_meadow");
            Assert.That(meadow.Tier,Is.EqualTo(1));
            Assert.That(meadow.Residents,Is.EqualTo(1));
            Assert.That(meadow.RealmCapacity,Is.EqualTo(5));
            Assert.That((meadow.Action,meadow.Enabled,meadow.ActionText),Is.EqualTo((BuildTrayPolicy.Action.Upgrade,false,"Nâng bậc 2 (cần cấp 5)")));
            Assert.That(cards.Where(c=>c.HabitatId!="origin_meadow").All(c=>c.Action!=BuildTrayPolicy.Action.Upgrade),Is.True);
            s.PlayerProgress.TotalXp=PlayerLevels.TotalXpForLevel(5);
            Assert.That(BuildTrayPolicy.Cards(s,false).Single(c=>c.HabitatId=="origin_meadow").ActionText,Is.EqualTo("Upgrade to tier 2"));
        }
    }
}
