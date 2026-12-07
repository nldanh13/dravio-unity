using System.Collections.Generic;
using System.Linq;
using Dravio.Domain;
using Dravio.Domain.Core;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Dragon particles: element auras, moment bursts from Domain events, budgets per quality tier.</summary>
    public sealed class DragonFxPolicyTests
    {
        [Test]
        public void Every_element_has_a_distinct_visible_aura()
        {
            var all=new[]{ElementType.Fire,ElementType.Water,ElementType.Nature,ElementType.Sky,ElementType.Astral}.Select(DragonFxPolicy.AuraFor).ToList();
            Assert.That(all.All(a=>a.Rate>0 && a.Lifetime>0 && a.Size>0 && a.Radius>0 && a.ColourA.A>0),Is.True);
            Assert.That(DragonFxPolicy.AuraFor(ElementType.Fire).Rise,Is.GreaterThan(0),"embers rise");
            Assert.That(DragonFxPolicy.AuraFor(ElementType.Nature).Rise,Is.LessThan(0),"leaves fall");
            Assert.That(DragonFxPolicy.AuraFor(ElementType.Nature).Sprite,Is.EqualTo(DioramaVfxSprite.Petal));
        }

        [Test]
        public void Budgets_scale_with_quality()
        {
            var low=DragonFxPolicy.BudgetFor(DravioQualityTier.Low);
            var mid=DragonFxPolicy.BudgetFor(DravioQualityTier.Medium);
            var high=DragonFxPolicy.BudgetFor(DravioQualityTier.High);
            Assert.That((low.MaxAuras,mid.MaxAuras,high.MaxAuras),Is.EqualTo((0,4,8)));
            Assert.That(DragonFxPolicy.BurstCount(DragonFxPolicy.Burst.LevelUp,low),Is.EqualTo(9));
            Assert.That(DragonFxPolicy.BurstCount(DragonFxPolicy.Burst.LevelUp,high),Is.EqualTo(18));
            Assert.That(DragonFxPolicy.BurstCount(DragonFxPolicy.Burst.Pet,null),Is.EqualTo(0));

            var d=new[]{new KeyValuePair<string,float>("far",30f),new KeyValuePair<string,float>("near",5f),new KeyValuePair<string,float>("mid",12f)};
            Assert.That(DragonFxPolicy.AuraHolders(d,new DragonFxPolicy.Budget{MaxAuras=2}),Is.EquivalentTo(new[]{"near","mid"}));
            Assert.That(DragonFxPolicy.AuraHolders(d,low),Is.Empty);
        }

        [Test]
        public void Bursts_come_from_domain_events_only()
        {
            var events=new List<DomainEvent>
            {
                new DragonPetted("a"),
                new DragonFeedStep("b",3,0,true,false),
                new DragonFeedStep("c",2,1,false,false),
            };
            Assert.That(DragonFxPolicy.FromEvents(events).ToList(),Is.EqualTo(new[]{("a",DragonFxPolicy.Burst.Pet),("b",DragonFxPolicy.Burst.LevelUp)}));
            Assert.That(DragonFxPolicy.FromEvents(null),Is.Empty);
        }
    }
}
