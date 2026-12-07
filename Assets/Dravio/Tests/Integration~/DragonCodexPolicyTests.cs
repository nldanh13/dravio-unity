using System;
using System.Linq;
using Dravio.Domain;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Dragon codex cards and the hatchery ring follow the catalog and the save, never invented numbers.</summary>
    public sealed class DragonCodexPolicyTests
    {
        const long Now=1795000000000;
        static GameState New()=>InitialStateFactory.Create("codex",Now,Rng.Create(9));

        [Test]
        public void Pack_chances_match_the_roll_and_sum_to_100_per_pack()
        {
            foreach(var pack in PackCatalog.All)
            {
                double sum=SpeciesCatalog.All.Sum(sp=>DragonCodexPolicy.PackPercent(pack,sp));
                Assert.That(sum,Is.EqualTo(100).Within(1e-9),pack.Id);
            }
            var starter=PackCatalog.Get("starter");
            var common=SpeciesCatalog.All.First(sp=>sp.PackEligible && sp.Rarity==Rarity.Common);
            int pool=SpeciesCatalog.All.Count(sp=>sp.PackEligible && sp.Rarity==Rarity.Common);
            Assert.That(DragonCodexPolicy.PackPercent(starter,common),Is.EqualTo(90.0/pool).Within(1e-9));
            var notPack=SpeciesCatalog.All.FirstOrDefault(sp=>!sp.PackEligible);
            if(notPack!=null)Assert.That(PackCatalog.All.All(p=>DragonCodexPolicy.PackPercent(p,notPack)==0),Is.True);
            Assert.That(DragonCodexPolicy.Percent(45),Is.EqualTo("45%"));
            Assert.That(DragonCodexPolicy.Percent(2.25),Is.EqualTo("2.3%").Or.EqualTo("2.2%"));
            Assert.That(DragonCodexPolicy.Percent(0.75),Is.EqualTo("0.75%"));
        }

        [Test]
        public void Cards_follow_codex_stages_and_element_tabs()
        {
            var s=New();
            var all=DragonCodexPolicy.Cards(s,null,true);
            Assert.That(all.Select(c=>c.SpeciesId),Is.EqualTo(SpeciesCatalog.All.Select(sp=>sp.Id)));
            var first=s.Dragons[0].SpeciesId;
            var mine=all.Single(c=>c.SpeciesId==first);
            Assert.That(mine.Discovered,Is.True);
            Assert.That(mine.Owned,Is.EqualTo(1));
            var hidden=all.First(c=>!c.Discovered);
            Assert.That(hidden.Name,Is.EqualTo("Loài chưa khám phá"));
            Assert.That(hidden.Seen,Is.EqualTo(new[]{false,false,false}));

            var codex=s.Codex.Single(c=>c.SpeciesId==first);
            codex.ObservedStages.Clear();codex.ObservedStages.Add(GrowthStage.Baby);codex.ObservedStages.Add(GrowthStage.Adult);
            Assert.That(DragonCodexPolicy.Cards(s,null,true).Single(c=>c.SpeciesId==first).Seen,Is.EqualTo(new[]{true,false,true}));

            var tabs=DragonCodexPolicy.Tabs();
            Assert.That(tabs[0],Is.Null);
            int byTab=tabs.Skip(1).Sum(t=>DragonCodexPolicy.Cards(s,t,true).Count);
            Assert.That(byTab,Is.EqualTo(all.Count),"every species sits in exactly one element tab");
            Assert.That(DragonCodexPolicy.Progress(s,true),Does.StartWith("Đã gặp "));
            Assert.That(mine.Packs.Select(p=>p.Name).First(),Is.EqualTo("Khởi đầu"),"pack names follow the language");
            Assert.That(DragonCodexPolicy.Cards(s,null,false).Single(c=>c.SpeciesId==first).Packs.First().Name,Is.EqualTo("Starter"));
        }

        [Test]
        public void Hatchery_ring_tracks_the_nest_egg()
        {
            var s=New();
            Assert.That(ActiveTaskPolicy.Nest(s,Now,true),Is.Null);
            s.BreedingNest=new BreedingEgg{Id="egg",SpeciesId=s.Dragons[0].SpeciesId,CreatedAtMs=Now,DurationMs=600_000,FinishAtMs=Now+600_000,Status=EggStatus.Incubating};
            var half=ActiveTaskPolicy.Nest(s,Now+300_000,true);
            Assert.That((half.Ready,half.Text),Is.EqualTo((false,"00:05:00")));
            Assert.That(half.Progress,Is.EqualTo(.5f).Within(.01f));
            var done=ActiveTaskPolicy.Nest(s,Now+600_000,false);
            Assert.That((done.Ready,done.Progress,done.Text),Is.EqualTo((true,1f,"Ready!")));
        }
    }
}
