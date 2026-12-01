using System;
using System.Linq;
using System.Collections.Generic;
using Dravio.Domain.Battle;
using Dravio.Domain.Catalog;
using NUnit.Framework;

namespace Dravio.Domain.Tests
{
    public sealed class GeneCircuitTests
    {
        static GeneCircuitProfile Fire(int level,string inherited=null)=>GeneCircuitProfile.From(
            SpeciesCatalog.Get("emberling"),level,new DragonSkillState{InheritedElemental=inherited});
        static GeneCircuit C(ElementType e,LabForm f=LabForm.Bolt,LabEffect fx=LabEffect.Push)=>new GeneCircuit(e,f,fx);

        [Test]
        public void LevelAndInheritedSkillUnlockDistinctModulesWithoutChangingNativeSpecies()
        {
            var baby=Fire(1,"crystal_shield");var native=Fire(5);var inherited=Fire(5,"crystal_shield");
            Assert.That(baby.InheritanceUnlocked,Is.False);
            Assert.That(baby.Elements,Is.EqualTo(new[]{ElementType.Fire}));
            Assert.That(baby.Forms,Is.EqualTo(new[]{LabForm.Bolt}));
            Assert.That(baby.Effects,Is.EqualTo(new[]{LabEffect.Push}));
            Assert.That(native.Allows(C(ElementType.Fire,LabForm.Bolt,LabEffect.Weaken)),Is.True);
            Assert.That(native.Allows(C(ElementType.Fire,LabForm.Burst,LabEffect.Ward)),Is.False);
            Assert.That(inherited.InheritanceUnlocked,Is.True);
            Assert.That(inherited.Elements,Is.EqualTo(new[]{ElementType.Fire,ElementType.Water}));
            Assert.That(inherited.Allows(C(ElementType.Fire,LabForm.Burst,LabEffect.Ward)),Is.True);
            Assert.That(inherited.Allows(C(ElementType.Water)),Is.True);
            Assert.That(Fire(10).Forms,Does.Contain(LabForm.Burst));
            Assert.That(SpeciesCatalog.Get("emberling").Elements,Is.EqualTo(new[]{ElementType.Fire}));
        }

        [Test]
        public void CelestialInheritanceCapsAtFourAndUsesActualInheritedSkill()
        {
            var profile=GeneCircuitProfile.From(SpeciesCatalog.Get("celestia"),5,new DragonSkillState{InheritedElemental="crystal_shield"});
            Assert.That(profile.Elements.Count,Is.EqualTo(4));
            Assert.That(profile.Elements.Distinct().Count(),Is.EqualTo(4));
            Assert.That(profile.Allows(C(ElementType.Water,LabForm.Chain,LabEffect.Ward)),Is.True);
            Assert.That(GeneCircuitProfile.From(SpeciesCatalog.Get("celestia"),5,new DragonSkillState{InheritedElemental="jade_wave"}).Elements.Count,Is.EqualTo(3));
        }

        [Test]
        public void BudgetRejectsDuplicateLockedAndExcessSlots()
        {
            var p=GeneCircuitProfile.From(SpeciesCatalog.Get("celestia"),10,new DragonSkillState{InheritedElemental="crystal_shield"});
            var cheap=C(ElementType.Fire);var ward=C(ElementType.Water,LabForm.Burst,LabEffect.Ward);
            var heavy=C(ElementType.Astral,LabForm.Chain,LabEffect.Weaken);
            Assert.That(GeneCircuitProfile.Cost(new[]{cheap,ward}),Is.EqualTo(6));
            Assert.That(p.Valid(new[]{cheap,ward}),Is.True);
            Assert.That(p.Valid(new[]{cheap,heavy}),Is.False);
            Assert.That(p.Valid(new[]{cheap,cheap}),Is.False);
            Assert.That(p.Valid(new[]{cheap,ward,C(ElementType.Sky)}),Is.False);
            Assert.That(p.Valid(new[]{C(ElementType.Nature)}),Is.False);
            Assert.That(p.Valid(Array.Empty<GeneCircuit>()),Is.False);
            Assert.That(p.Valid(new[]{C(ElementType.Fire,(LabForm)99)}),Is.False);
        }

        [Test]
        public void PresetCodecRejectsInvalidAndStaleData()
        {
            var p=Fire(5,"crystal_shield");
            var circuits=new[]{C(ElementType.Fire),C(ElementType.Water,LabForm.Burst,LabEffect.Ward)};
            string encoded=GeneCircuitProfile.Encode(circuits);
            Assert.That(p.TryDecode(encoded,out var decoded),Is.True);
            Assert.That(decoded,Is.EqualTo(circuits));
            Assert.That(Fire(5).TryDecode(encoded,out _),Is.False);
            foreach(string bad in new[]{"",null,"0,0,0;0,0,0","99,0,0","0,0,99","0,0,0;","0,0","-1,0,0","0,0,0;1,0,0;2,0,0",new string('1',65)})
                Assert.That(p.TryDecode(bad,out _),Is.False,bad);
        }

        [Test]
        public void EverySpeciesHasValidDefaultForAllUnlockStages()
        {
            foreach(var sp in SpeciesCatalog.All)
                foreach(int level in new[]{1,5,10,20,30})
                    foreach(var inherited in new[]{null,"ember_breath","crystal_shield","gentle_breeze","thorn_bind","astral_vortex"})
                    {
                        var p=GeneCircuitProfile.From(sp,level,new DragonSkillState{InheritedElemental=inherited});
                        var defaults=p.Default();
                        Assert.That(p.Valid(defaults),Is.True,sp.Id+"/"+level+"/"+inherited);
                        Assert.That(p.Elements.Count,Is.InRange(1,4));
                        Assert.That(p.TryDecode(GeneCircuitProfile.Encode(defaults),out var decoded),Is.True);
                        Assert.That(decoded,Is.EqualTo(defaults));
                    }
        }

        [Test]
        public void EquippedCircuitEnforcedAndFrozenInPracticeSession()
        {
            var p=Fire(5,"crystal_shield");
            var selected=C(ElementType.Fire,LabForm.Bolt,LabEffect.Ward);
            var mutable=new List<GeneCircuit>{selected};
            var dragon=LabDragon.WithCircuit("test",p,mutable);
            mutable[0]=C(ElementType.Water);
            var lab=new TacticalLab(new[]{dragon});
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Cast,11,ElementType.Water)),Is.False);
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Cast,11,ElementType.Fire,LabForm.Bolt,LabEffect.Push)),Is.False);
            Assert.That(lab.TryPlan(new LabAction(0,LabActionKind.Cast,11,selected.Element,selected.Form,selected.Effect)),Is.True);
            Assert.That(lab.Current.Units[0].Shield,Is.Zero);
            Assert.That(lab.Draft.Units[0].Shield,Is.EqualTo(4));
            Assert.That(lab.Draft.Surface(11),Is.EqualTo(LabSurface.Steam));
            var expected=lab.Preview();
            Assert.That(lab.Commit(),Is.True);
            Assert.That(lab.Current.Units[0].Shield,Is.EqualTo(expected.Units[0].Shield));
            Assert.That(lab.Current.Surface(11),Is.EqualTo(expected.Surface(11)));
            Assert.That(dragon.Circuits.Single(),Is.EqualTo(selected));
            var sandbox=new TacticalLab(new[]{LabDragon.Sample("emberling")});
            Assert.That(sandbox.TryPlan(new LabAction(0,LabActionKind.Cast,11,ElementType.Fire,LabForm.Chain,LabEffect.Ward)),Is.True);
        }
    }
}
