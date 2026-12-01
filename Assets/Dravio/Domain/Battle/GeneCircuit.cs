using System;
using System.Collections.Generic;
using System.Globalization;
using Dravio.Domain.Catalog;

namespace Dravio.Domain.Battle
{
    public readonly struct GeneCircuit : IEquatable<GeneCircuit>
    {
        public GeneCircuit(ElementType element,LabForm form,LabEffect effect)
        {Element=element;Form=form;Effect=effect;}
        public ElementType Element{get;}
        public LabForm Form{get;}
        public LabEffect Effect{get;}
        public int Cost=> (Form==LabForm.Bolt?1:Form==LabForm.Burst?2:3)+(Effect==LabEffect.Push?1:2);
        public bool Equals(GeneCircuit other)=>Element==other.Element&&Form==other.Form&&Effect==other.Effect;
        public override bool Equals(object obj)=>obj is GeneCircuit other&&Equals(other);
        public override int GetHashCode()=>((int)Element*31+(int)Form)*31+(int)Effect;
        public override string ToString()=>((int)Element).ToString(CultureInfo.InvariantCulture)+","+((int)Form).ToString(CultureInfo.InvariantCulture)+","+((int)Effect).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Practice-only module access derived from canonical native and inherited skills.
    /// No mutable genes, new inheritance rolls, or progression rewards.</summary>
    public sealed class GeneCircuitProfile
    {
        public const int MaxSlots=2, Budget=6;
        readonly List<ElementType> elements=new List<ElementType>();
        readonly List<LabForm> forms=new List<LabForm>{LabForm.Bolt};
        readonly List<LabEffect> effects=new List<LabEffect>{LabEffect.Push};
        public IReadOnlyList<ElementType> Elements=>elements.AsReadOnly();
        public IReadOnlyList<LabForm> Forms=>forms.AsReadOnly();
        public IReadOnlyList<LabEffect> Effects=>effects.AsReadOnly();
        public LabMobility Mobility{get;}
        public string InheritedSkillId{get;}
        public int Level{get;}
        public bool InheritanceUnlocked=>InheritedSkillId!=null&&Level>=DragonSkillCatalog.UnlockLevel(DragonSkillSlot.Elemental);
        GeneCircuitProfile(DragonSpecies species,int level,DragonSkillState state)
        {
            Level=level;Mobility=LabDragon.MobilityOf(species);
            elements.AddRange(BattleElements.Of(species));
            if(state?.InheritedElemental!=null&&DragonSkillCatalog.TryGet(state.InheritedElemental,out var inherited)&&
                inherited.Slot==DragonSkillSlot.Elemental&&inherited!=DragonSkillCatalog.NativeSkill(species,DragonSkillSlot.Elemental))
                InheritedSkillId=inherited.SkillId;
            if(level>=DragonSkillCatalog.UnlockLevel(DragonSkillSlot.Elemental))
            {
                AddModules(DragonSkillCatalog.NativeSkill(species,DragonSkillSlot.Elemental).Element);
                if(InheritanceUnlocked)
                {
                    var skill=DragonSkillCatalog.Get(InheritedSkillId);
                    if(!elements.Contains(skill.Element)&&elements.Count<BattleElements.MaxAffinities)elements.Add(skill.Element);
                    AddModules(skill.Element);
                }
            }
            // Signature training gives every species a second area option, not higher stats.
            if(level>=DragonSkillCatalog.UnlockLevel(DragonSkillSlot.Signature))AddUnique(forms,LabForm.Burst);
        }
        public static GeneCircuitProfile From(DragonSpecies species,int level,DragonSkillState state=null)
        {
            if(species==null)throw new ArgumentNullException(nameof(species));
            return new GeneCircuitProfile(species,Math.Max(1,level),state);
        }
        public static GeneCircuitProfile From(GameState state,DragonState dragon)
            =>From(SpeciesCatalog.Get(dragon.SpeciesId),BattleLevels.LevelOf(state,dragon),DragonSkillProgress.Of(state,dragon.Uid));
        static void AddUnique<T>(List<T> list,T item){if(!list.Contains(item))list.Add(item);}
        void AddModules(ElementType element)
        {
            switch(element)
            {
                case ElementType.Fire:AddUnique(effects,LabEffect.Weaken);break;
                case ElementType.Water:AddUnique(forms,LabForm.Burst);AddUnique(effects,LabEffect.Ward);break;
                case ElementType.Nature:AddUnique(forms,LabForm.Burst);AddUnique(effects,LabEffect.Weaken);break;
                case ElementType.Sky:AddUnique(forms,LabForm.Chain);break;
                case ElementType.Astral:AddUnique(forms,LabForm.Chain);AddUnique(effects,LabEffect.Weaken);break;
            }
        }
        public bool Allows(GeneCircuit circuit)=>elements.Contains(circuit.Element)&&forms.Contains(circuit.Form)&&effects.Contains(circuit.Effect);
        public bool Valid(IReadOnlyList<GeneCircuit> circuits)
        {
            if(circuits==null||circuits.Count<1||circuits.Count>MaxSlots)return false;
            int cost=0;var seen=new HashSet<GeneCircuit>();
            foreach(var circuit in circuits)
            {
                if(!Allows(circuit)||!seen.Add(circuit))return false;
                cost+=circuit.Cost;
            }
            return cost<=Budget;
        }
        public static int Cost(IReadOnlyList<GeneCircuit> circuits)
        {int total=0;if(circuits!=null)foreach(var circuit in circuits)total+=circuit.Cost;return total;}
        public IReadOnlyList<GeneCircuit> Default()
        {
            var first=new GeneCircuit(elements[0],LabForm.Bolt,LabEffect.Push);
            var list=new List<GeneCircuit>{first};
            // Prefer a different element, otherwise a different unlocked module.
            foreach(var e in elements)
            {
                if(e==first.Element)continue;
                list.Add(new GeneCircuit(e,LabForm.Bolt,LabEffect.Push));return list.AsReadOnly();
            }
            foreach(var e in elements)foreach(var f in forms)foreach(var fx in effects)
            {
                var second=new GeneCircuit(e,f,fx);
                if(second.Equals(first)||first.Cost+second.Cost>Budget)continue;
                list.Add(second);return list.AsReadOnly();
            }
            return list.AsReadOnly();
        }
        public static string Encode(IReadOnlyList<GeneCircuit> circuits)
            =>circuits==null?"":string.Join(";",circuits);
        public bool TryDecode(string text,out IReadOnlyList<GeneCircuit> circuits)
        {
            circuits=null;if(string.IsNullOrEmpty(text)||text.Length>64)return false;
            var parts=text.Split(';');if(parts.Length<1||parts.Length>MaxSlots)return false;
            var parsed=new List<GeneCircuit>();
            foreach(var part in parts)
            {
                var values=part.Split(',');
                if(values.Length!=3||!int.TryParse(values[0],NumberStyles.None,CultureInfo.InvariantCulture,out int e)
                    ||!int.TryParse(values[1],NumberStyles.None,CultureInfo.InvariantCulture,out int f)
                    ||!int.TryParse(values[2],NumberStyles.None,CultureInfo.InvariantCulture,out int fx))return false;
                parsed.Add(new GeneCircuit((ElementType)e,(LabForm)f,(LabEffect)fx));
            }
            if(!Valid(parsed))return false;
            circuits=parsed.AsReadOnly();return true;
        }
    }
}
