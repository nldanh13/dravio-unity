using System;
using System.Linq;
using Dravio.Domain;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;
using Dravio.Domain.Economy;
using Dravio.Domain.Progression;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Bag tabs, mailbox claim-all, food quantity picker and arena formation labels.</summary>
    public sealed class BagAndInboxPolicyTests
    {
        const long Now=1795000000000;
        static GameState New()=>InitialStateFactory.Create("bag-inbox",Now,Rng.Create(5));

        [Test]
        public void Bag_lists_catalog_materials_extras_supplies_eggs_and_decor()
        {
            var s=New();
            s.Player.Inventory["wood"]=7;s.Player.Inventory["blueprint"]=2;
            var mats=BagPolicy.Cells(s,BagPolicy.Tab.Materials,Now,true);
            Assert.That(mats.Take(ExpeditionCatalog.Materials.Count).Select(c=>c.Id),Is.EqualTo(ExpeditionCatalog.Materials.Select(m=>m.Id)));
            Assert.That(mats.Single(c=>c.Id=="wood").Name,Is.EqualTo("Gỗ"));
            Assert.That(mats.Single(c=>c.Id=="wood").Count,Is.EqualTo("7"));
            Assert.That(mats.Single(c=>c.Id=="seed").Empty,Is.True);
            Assert.That(mats.Last().Id,Is.EqualTo("blueprint"),"items outside the material catalog still show");

            var sup=BagPolicy.Cells(s,BagPolicy.Tab.Supplies,Now,false);
            Assert.That(sup.Select(c=>c.Id),Is.EqualTo(new[]{"food","gold"}));
            Assert.That(sup[0].Count,Is.EqualTo(CornerHudPolicy.Food(s)));

            Assert.That(BagPolicy.Cells(s,BagPolicy.Tab.Eggs,Now,true),Is.Empty);
            s.RewardQueue.Add(new QueuedEgg{RewardId="r1",SpeciesId=s.Dragons[0].SpeciesId,QueuedAtMs=Now});
            Assert.That(BagPolicy.Cells(s,BagPolicy.Tab.Eggs,Now,true).Single().Id,Is.EqualTo("r1"));
            var hatched=s.Codex.First(c=>c.SpeciesId==s.Dragons[0].SpeciesId);
            long had=hatched.TotalHatched;hatched.TotalHatched=0;
            Assert.That(BagPolicy.Cells(s,BagPolicy.Tab.Eggs,Now,true).Single().Slot,Is.EqualTo("common"),"a mystery egg does not leak its rarity");
            hatched.TotalHatched=Math.Max(1,had);
            Assert.That(BagPolicy.Cells(s,BagPolicy.Tab.Eggs,Now,true).Single().Slot,Is.EqualTo(SpeciesCatalog.Get(s.Dragons[0].SpeciesId).Rarity.ToString().ToLowerInvariant()));

            Assert.That(BagPolicy.Cells(s,BagPolicy.Tab.Decorations,Now,true),Is.Empty);
            var deco=DecorationCatalog.All[0];
            s.Zones[0].DecorationIds.Add(deco.Id);s.Zones[0].DecorationIds.Add(deco.Id);
            var cell=BagPolicy.Cells(s,BagPolicy.Tab.Decorations,Now,true).Single();
            Assert.That((cell.Name,cell.Count),Is.EqualTo((deco.NameVi,"2")));
        }

        [Test]
        public void Food_quantity_picker_follows_gold_and_order_cap()
        {
            var s=New();
            s.Player.Gold=MicroGold.FromWholeGold(35);
            Assert.That(QuantityPolicy.MaxFoodPacks(s),Is.EqualTo(3));
            Assert.That(FoodRules.CheckBuy(s,QuantityPolicy.MaxFoodPacks(s)),Is.Null);
            Assert.That(FoodRules.CheckBuy(s,QuantityPolicy.MaxFoodPacks(s)+1),Is.Not.Null);
            s.Player.Gold=MicroGold.FromWholeGold(1_000_000);
            Assert.That(QuantityPolicy.MaxFoodPacks(s),Is.EqualTo(FoodRules.MaxPacksPerOrder));
            s.Player.Gold=MicroGold.FromWholeGold(0);
            Assert.That(QuantityPolicy.MaxFoodPacks(s),Is.EqualTo(1));
            Assert.That(QuantityPolicy.Clamp(0,5),Is.EqualTo(1));
            Assert.That(QuantityPolicy.Clamp(9,5),Is.EqualTo(5));
            Assert.That(QuantityPolicy.FoodOrder(3,true),Is.EqualTo("Mua 45 thức ăn · 30 G"));
        }

        [Test]
        public void Inbox_claim_all_runs_every_waiting_claim_through_the_domain()
        {
            var s=New();
            var clock=new FixedClock(Now);
            // Advance once so the daily set exists, then make the next chapter, a star and the expedition claimable.
            var tick=CommandDispatcher.Dispatch(s,new AdvanceTimeCommand("t0",AdvanceMode.Online),clock);
            Assert.That(tick.Ok,Is.True,tick.Error?.ToString());s=tick.State;
            var before=InboxPolicy.Items(s,Now,true);
            Assert.That(before.All(i=>i.Claimable==(i.Claim!=null)),Is.True);

            s.Dragons[0].XpSec=SpeciesCatalog.Get(s.Dragons[0].SpeciesId).GrowthTimeSec;
            var go=CommandDispatcher.Dispatch(s,new StartExpeditionCommand("go","origin_forest",s.Dragons[0].Uid),clock);
            Assert.That(go.Ok,Is.True,go.Error?.ToString());s=go.State;
            clock.Set(s.Expedition.FinishAtMs);
            var back=CommandDispatcher.Dispatch(s,new AdvanceTimeCommand("back",AdvanceMode.Offline),clock);
            Assert.That(back.Ok,Is.True,back.Error?.ToString());s=back.State;
            var items=InboxPolicy.Items(s,clock.NowMs(),true);
            Assert.That(items.Any(i=>i.Kind==InboxPolicy.Kind.Expedition && i.Claimable && i.Reward!=null),Is.True);
            int expected=InboxPolicy.ClaimableCount(s,clock.NowMs());
            Assert.That(expected,Is.GreaterThanOrEqualTo(1));

            int claimed=0;
            for(int guard=0;guard<InboxPolicy.MaxClaimAll;guard++)
            {
                var next=InboxPolicy.NextClaim(s,clock.NowMs(),true);
                if(next==null)break;
                var r=CommandDispatcher.Dispatch(s,next.Claim("claim-"+guard),clock);
                Assert.That(r.Ok,Is.True,next.Kind+" "+next.Id+": "+r.Error);
                s=r.State;claimed++;
            }
            Assert.That(claimed,Is.GreaterThanOrEqualTo(expected),"claims can unlock further claims (chapter chain, daily chest)");
            Assert.That(InboxPolicy.ClaimableCount(s,clock.NowMs()),Is.EqualTo(0));
            Assert.That(s.Expedition,Is.Null);
            Assert.That(InboxPolicy.Summary(claimed,true),Is.EqualTo("Đã nhận "+claimed+" phần thưởng"));
            Assert.That(InboxPolicy.Summary(0,false),Is.EqualTo("Nothing to claim"));
        }

        [Test]
        public void Gift_choices_are_listed_first_and_never_claimed_by_claim_all()
        {
            var s=New();
            string story=RewardChoiceRules.StoryKey("STORY_01_FIRST_HEARTBEAT"),daily=RewardChoiceRules.DailyKey("2026-12-01");
            s.PlayerProgress.RewardChoices.Add(story);s.PlayerProgress.RewardChoices.Add(daily);
            var items=InboxPolicy.Items(s,Now,true);
            Assert.That(items.Take(2).Select(i=>(i.Kind,i.Id,i.Claimable)),Is.EqualTo(new[]{(InboxPolicy.Kind.Choice,story,false),(InboxPolicy.Kind.Choice,daily,false)}));
            Assert.That(items[0].Title,Does.StartWith("Quà chương · "));
            Assert.That(items[1].Title,Is.EqualTo("Quà rương hôm nay"));
            Assert.That(InboxPolicy.NextClaim(s,Now,true)?.Kind,Is.Not.EqualTo(InboxPolicy.Kind.Choice));
            Assert.That(InboxPolicy.AttentionCount(s,Now),Is.EqualTo(InboxPolicy.ClaimableCount(s,Now)+2),"the mail bubble counts gifts to pick too");
            Assert.That(InboxPolicy.ChoiceOptions(daily,true).Select(o=>o.Label),Is.EqualTo(new[]{"30 thức ăn","20 vàng","3 Gỗ + 3 Hạt giống"}));
            Assert.That(InboxPolicy.ChoiceOptions(story,false).Select(o=>o.Label),Is.EqualTo(new[]{"90 food","60 gold","9 wood + 9 seed"}));
            var clock=new FixedClock(Now);
            var r=CommandDispatcher.Dispatch(s,new ChooseRewardCommand("pick",story,RewardChoiceRules.Food),clock);
            Assert.That(r.Ok,Is.True,r.Error?.ToString());
            Assert.That(InboxPolicy.Items(r.State,Now,true).Count(i=>i.Kind==InboxPolicy.Kind.Choice),Is.EqualTo(1));
        }

        [Test]
        public void Eggs_waiting_point_to_the_nest_instead_of_claiming()
        {
            var s=InitialStateFactory.CreateFirstEgg("inbox-egg",Now,Rng.Create(17));
            var egg=InboxPolicy.Items(s,Now,true).Single(i=>i.Kind==InboxPolicy.Kind.Egg);
            Assert.That((egg.Claimable,egg.Claim),Is.EqualTo((false,(System.Func<string,GameCommand>)null)));
            Assert.That(InboxPolicy.NextClaim(s,Now,true)?.Kind,Is.Not.EqualTo(InboxPolicy.Kind.Egg));
        }

        [Test]
        public void Arena_shows_formation_rows_and_why_a_dragon_is_busy()
        {
            Assert.That(BattleUiPolicy.SlotLabel(0,true,true),Is.EqualTo("Trước"));
            Assert.That(BattleUiPolicy.SlotLabel(2,true,false),Is.EqualTo("Back"));
            Assert.That(BattleUiPolicy.SlotLabel(1,false,true),Is.EqualTo("#2"));
            Assert.That(BattleUiPolicy.SlotLabel(-1,true,true),Is.Empty);

            var s=New();var d=s.Dragons[0];
            d.Activity=DragonActivity.Expedition;
            Assert.That(BattleUiPolicy.BusyReason(s,d,true),Is.EqualTo("Đang thám hiểm, chưa thể ra trận"));
            d.Activity=DragonActivity.Breeding;
            Assert.That(BattleUiPolicy.BusyReason(s,d,false),Is.EqualTo("Breeding"));
            d.Activity=DragonActivity.Idle;
            Assert.That(BattleUiPolicy.BusyReason(s,d,true),Is.EqualTo("Đang bận"));
        }
    }
}
