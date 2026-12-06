using NUnit.Framework;
using Dravio.EditorTools;
using Kind=Dravio.EditorTools.MobileAssetBudget.Kind;

namespace Dravio.Tests
{
    public sealed class MobileAssetBudgetTests
    {
        [TestCase("CherrySourceGLB_v8",Kind.Cherry)]
        [TestCase("PF_PlazaLantern",Kind.Lantern)]
        [TestCase("DRG_emberling_Adult",Kind.DragonAdult)]
        [TestCase("DRG_emberling_Unstaged",Kind.Unknown)]
        [TestCase("Cliff_01",Kind.Unknown)]
        public void NamesAreHints(string name,Kind expected)=>Assert.That(MobileAssetBudget.Guess(name),Is.EqualTo(expected));
        [Test] public void LimitsAreInclusive()
        {
            Assert.That(MobileAssetBudget.Over(Kind.Tree,1,480),Is.False);
            Assert.That(MobileAssetBudget.Over(Kind.Tree,1,481),Is.True);
            Assert.That(MobileAssetBudget.Over(Kind.Unknown,0,999999),Is.False);
            Assert.That(MobileAssetBudget.Over(Kind.Grass,2,1),Is.True);
        }
        [Test] public void LodNeedsAndReduction()
        {
            Assert.That(MobileAssetBudget.NeedsLod(400,1),Is.True);
            Assert.That(MobileAssetBudget.NeedsLod(400,2),Is.False);
            Assert.That(MobileAssetBudget.GoodReduction(100,80),Is.True);
            Assert.That(MobileAssetBudget.GoodReduction(100,81),Is.False);
            Assert.That(MobileAssetBudget.GoodReduction(100,0),Is.False);
        }
        [Test] public void SharedRendererCountedAtEachLevel()
        {
            Assert.That(MobileAssetBudget.SumUnique(new[]{1,1,2},x=>x*100),Is.EqualTo(300));
            Assert.That(MobileAssetBudget.SumUnique(new[]{1,3},x=>x*100),Is.EqualTo(400));
        }
    }
}
