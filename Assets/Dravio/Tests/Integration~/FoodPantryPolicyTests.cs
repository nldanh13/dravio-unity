using System.Collections.Generic;
using Dravio.Domain;
using Dravio.Domain.Core;
using Dravio.Domain.Progression;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>U8.2 food pantry on the Care page: status text, short-of-food hint, market label and event detection.</summary>
    public sealed class FoodPantryPolicyTests
    {
        const long T0=1_793_520_000_000;
        static GameState Fresh()=>InitialStateFactory.Create("pantry",T0,Rng.Create(3));

        [Test]
        public void Status_shows_stock_level_step_and_next_cost_of_the_focused_dragon()
        {
            var s=Fresh();
            string uid=FoodPantryPolicy.FocusUid(s,null);
            Assert.That(uid,Is.EqualTo(s.Dragons[0].Uid),"nothing selected: first dragon in a habitat");
            Assert.That(FoodPantryPolicy.NextStepCost(s,uid),Is.EqualTo(10));
            Assert.That(FoodPantryPolicy.Status(s,uid,true),Does.StartWith("Kho thức ăn: 60").And.Contain("Lv 1 (0/4)").And.EndWith("nấc tiếp tốn 10"));
            Assert.That(FoodPantryPolicy.Status(s,uid,false),Does.StartWith("Food: 60").And.EndWith("next step costs 10"));
            Assert.That(FoodPantryPolicy.Status(s,null,false),Is.EqualTo("Food: 60"));
            Assert.That(FoodPantryPolicy.FocusUid(s,"ghost"),Is.EqualTo(uid));
        }

        [Test]
        public void Short_of_food_and_level_cap_are_reported()
        {
            var s=Fresh();
            string uid=s.Dragons[0].Uid;
            s.PlayerProgress.Food=9;
            Assert.That(FoodPantryPolicy.IsShort(s,uid),Is.True);
            s.PlayerProgress.Food=10;
            Assert.That(FoodPantryPolicy.IsShort(s,uid),Is.False);
            // Player Lv 1 caps dragons at Lv 4 with 3/4 steps: no cost, not "short".
            s.PlayerProgress.Dragons[uid]=new DragonLevelState{Level=4,FeedStep=3};
            s.PlayerProgress.Food=0;
            Assert.That(FoodPantryPolicy.NextStepCost(s,uid),Is.Null);
            Assert.That(FoodPantryPolicy.IsShort(s,uid),Is.False);
            Assert.That(FoodPantryPolicy.Status(s,uid,true),Does.Contain("trần cấp"));
        }

        [Test]
        public void Market_label_and_affordability_follow_the_domain_price()
        {
            var s=Fresh();
            Assert.That(FoodPantryPolicy.BuyLabel(true),Is.EqualTo("Sạp chợ: mua 15 thức ăn · 10 G"));
            Assert.That(FoodPantryPolicy.BuyLabel(false),Is.EqualTo("Market: buy 15 food · 10 G"));
            Assert.That(FoodPantryPolicy.CanBuy(s),Is.True);
            s.Player.Gold=MicroGold.FromWholeGold(9);
            Assert.That(FoodPantryPolicy.CanBuy(s),Is.False);
            Assert.That(FoodPantryPolicy.CanBuy(null),Is.False);
        }

        [Test]
        public void Out_of_food_and_purchase_events_are_found_in_a_batch()
        {
            var events=new List<DomainEvent>{new DragonFeedStep("a",1,2,false,false),new DragonFeedStep("b",1,0,false,false,0,outOfFood:true)};
            Assert.That(FoodPantryPolicy.OutOfFood(events).DragonUid,Is.EqualTo("b"));
            Assert.That(FoodPantryPolicy.OutOfFood(new List<DomainEvent>{new DragonFeedStep("a",1,2,false,true)}),Is.Null,"capped is not out of food");
            var bought=new FoodPurchased(1,10_000_000,15,75);
            Assert.That(FoodPantryPolicy.Purchase(new List<DomainEvent>{bought}),Is.SameAs(bought));
            Assert.That(FoodPantryPolicy.BoughtNotice(bought,true),Is.EqualTo("Đã mua 15 thức ăn (còn 75)."));
            Assert.That(FoodPantryPolicy.OutOfFood(null),Is.Null);
        }

        [Test]
        public void Buying_through_the_dispatcher_matches_the_label()
        {
            var s=Fresh();
            var r=CommandDispatcher.Dispatch(s,new BuyFoodCommand("buy-1",1),new FixedClock(T0));
            Assert.That(r.Ok,Is.True);
            Assert.That(FoodPantryPolicy.Purchase(r.Events).Food,Is.EqualTo(FoodRules.PackFood));
            Assert.That(FoodRules.FoodOf(r.State),Is.EqualTo(FoodRules.StarterFood+FoodRules.PackFood));
        }
    }
}
