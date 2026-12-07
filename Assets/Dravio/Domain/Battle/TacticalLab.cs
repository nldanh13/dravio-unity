using System;
using System.Collections.Generic;
using Dravio.Domain.Catalog;

namespace Dravio.Domain.Battle
{
    public enum LabSurface { Clear, Fire, Water, Nature, Sky, Astral, Steam, Ice, Lightning, Growth, Ash, Spores }
    public enum LabForm { Bolt, Burst, Chain }
    public enum LabEffect { Push, Weaken, Ward }
    public enum LabActionKind { Move, Cast, Wait, Bond }
    public enum LabRelic { None, WindCompass, ResonanceCrystal, AncientSeed, AstralMirror, CompanionPendant }
    public enum LabOutcome { Ongoing, Won, Lost, Draw }
    public enum LabScenario { MeadowDuel, ShrineGuard, RiverCrossing }
    public enum LabTerrain { Land, DeepWater, Rock }
    [Flags] public enum LabMobility { Walk=1, Swim=2, Fly=4, Burrow=8 }

    public readonly struct LabAction
    {
        public LabAction(int unit,LabActionKind kind,int cell,ElementType element=ElementType.Fire,LabForm form=LabForm.Bolt,LabEffect effect=LabEffect.Push,int partner=-1)
        {Unit=unit;Kind=kind;Cell=cell;Element=element;Form=form;Effect=effect;Partner=partner;}
        public int Unit{get;} public LabActionKind Kind{get;} public int Cell{get;}
        public ElementType Element{get;} public LabForm Form{get;} public LabEffect Effect{get;} public int Partner{get;}
    }

    public sealed class LabDragon
    {
        public LabDragon(string name,IReadOnlyList<ElementType> affinities,LabMobility mobility=LabMobility.Walk)
        {
            if(string.IsNullOrEmpty(name)||affinities==null||affinities.Count<1||affinities.Count>BattleElements.MaxAffinities)throw new ArgumentException("lab dragon");
            var copy=new List<ElementType>();
            foreach(var e in affinities){if(!Enum.IsDefined(typeof(ElementType),e)||copy.Contains(e))throw new ArgumentException("affinity");copy.Add(e);}
            if(mobility==0||(mobility&~(LabMobility.Walk|LabMobility.Swim|LabMobility.Fly|LabMobility.Burrow))!=0)throw new ArgumentException("mobility");
            Name=name;Affinities=copy.AsReadOnly();Mobility=mobility;
        }
        public string Name{get;}
        public LabRelic Relic{get;private set;}
        // Immutable match loadout: equipping returns a new practice dragon.
        public LabDragon WithRelic(LabRelic relic)
        {
            if(!Enum.IsDefined(typeof(LabRelic),relic))throw new ArgumentException("relic");
            return new LabDragon(Name,Affinities,Mobility){Circuits=Circuits,Relic=relic};
        }
        public IReadOnlyList<GeneCircuit> Circuits{get;private set;}
        public bool CircuitMode=>Circuits!=null;
        public IReadOnlyList<ElementType> Affinities{get;}
        public bool Has(ElementType e){foreach(var a in Affinities)if(a==e)return true;return false;}
        public LabMobility Mobility{get;}
        public bool Can(LabMobility mode)=>(Mobility&mode)!=0;
        public bool AllowsCast(ElementType element,LabForm form,LabEffect effect)
        {
            if(!Has(element)||!Enum.IsDefined(typeof(LabForm),form)||!Enum.IsDefined(typeof(LabEffect),effect))return false;
            if(!CircuitMode)return true;
            var requested=new GeneCircuit(element,form,effect);
            foreach(var circuit in Circuits)if(circuit.Equals(requested))return true;
            return false;
        }
        public static LabDragon WithCircuit(string name,GeneCircuitProfile profile,IReadOnlyList<GeneCircuit> circuits)
        {
            if(profile==null||!profile.Valid(circuits))throw new ArgumentException("invalid circuit loadout");
            return new LabDragon(name,profile.Elements,profile.Mobility){Circuits=new List<GeneCircuit>(circuits).AsReadOnly()};
        }
        public static LabMobility MobilityOf(DragonSpecies species)
        {
            LabMobility result=0;
            foreach(var mode in species.Biology.Locomotion)
                switch(mode)
                {
                    case Locomotion.Walk:result|=LabMobility.Walk;break;
                    case Locomotion.Swim:result|=LabMobility.Swim;break;
                    case Locomotion.Fly:result|=LabMobility.Fly;break;
                    case Locomotion.Burrow:result|=LabMobility.Burrow;break;
                }
            return result==0?LabMobility.Walk:result;
        }
        public static LabDragon Sample(string species)
        {
            var sp=SpeciesCatalog.Get(species);
            return new LabDragon(species,BattleElements.Of(sp),MobilityOf(sp));
        }
    }

    public sealed class LabUnit
    {
        internal LabUnit(int id,bool enemy,LabDragon dragon,int cell)
        {Id=id;Enemy=enemy;Dragon=dragon;Cell=cell;Hp=30;}
        public int Id{get;} public bool Enemy{get;} public LabDragon Dragon{get;}
        public int Cell{get;internal set;} public int Hp{get;internal set;}
        public int Shield{get;internal set;} public bool Weakened{get;internal set;}
        public bool Alive=>Hp>0;
        public int DamageDealt{get;internal set;}
        public int DamageTaken{get;internal set;}
        public int ShieldAbsorbed{get;internal set;}
        public int HealingReceived{get;internal set;}
        public int Reactions{get;internal set;}
        public int Actions{get;internal set;}
        public int BondActions{get;internal set;}
        public int RelicUses{get;internal set;}
        internal LabUnit Copy()=>new LabUnit(Id,Enemy,Dragon,Cell){Hp=Hp,Shield=Shield,Weakened=Weakened,
            DamageDealt=DamageDealt,DamageTaken=DamageTaken,ShieldAbsorbed=ShieldAbsorbed,HealingReceived=HealingReceived,
            Reactions=Reactions,Actions=Actions,BondActions=BondActions,RelicUses=RelicUses};
    }

    public readonly struct LabIntent
    {
        internal LabIntent(int unit,int cell,bool attack){Unit=unit;Cell=cell;Attack=attack;}
        public int Unit{get;} public int Cell{get;} public bool Attack{get;}
    }

    /// <summary>Read-only board snapshots are detached from the authoritative practice session.</summary>
    public sealed class LabBoard
    {
        internal LabUnit[] units;
        internal LabSurface[] surfaces=new LabSurface[25];
        internal int[] ttl=new int[25];
        internal LabTerrain[] terrain=new LabTerrain[25];
        internal LabBondLink[] links=Array.Empty<LabBondLink>();
        public IReadOnlyList<LabBondLink> Links=>Array.AsReadOnly(links);
        public int UsedBondMask{get;internal set;}
        public int PracticedPairMask{get;internal set;}
        public LabScenario Scenario{get;internal set;}
        public int ObjectiveCell=>Scenario==LabScenario.ShrineGuard?12:Scenario==LabScenario.RiverCrossing?4:-1;
        public int ObjectiveProgress{get;internal set;}
        public int ObjectiveRequired=>Scenario==LabScenario.ShrineGuard?3:Scenario==LabScenario.RiverCrossing?1:0;
        public LabTerrain Terrain(int cell)=>terrain[cell];
        internal List<string> log=new List<string>();
        public IReadOnlyList<LabUnit> Units=>Array.AsReadOnly(units);
        public IReadOnlyList<string> Log=>log.AsReadOnly();
        public int Round{get;internal set;}=1;
        public LabOutcome Outcome{get;internal set;}
        public LabSurface Surface(int cell)=>surfaces[cell];
        public int Remaining(int cell)=>ttl[cell];
        public LabUnit At(int cell){foreach(var u in units)if(u.Alive&&u.Cell==cell)return u;return null;}
        internal LabBoard Copy()
        {
            var b=new LabBoard{units=new LabUnit[units.Length],surfaces=(LabSurface[])surfaces.Clone(),ttl=(int[])ttl.Clone(),terrain=(LabTerrain[])terrain.Clone(),links=(LabBondLink[])links.Clone(),UsedBondMask=UsedBondMask,PracticedPairMask=PracticedPairMask,Scenario=Scenario,ObjectiveProgress=ObjectiveProgress,log=new List<string>(log),Round=Round,Outcome=Outcome};
            for(int i=0;i<units.Length;i++)b.units[i]=units[i].Copy();return b;
        }
    }

    /// <summary>Independent, deterministic, reward-free tactical prototype.
    /// One action per living allied dragon per round. All player actions resolve in chosen order,
    /// then fixed enemy intents. Preview and commit share exactly the same resolver.
    /// No GameState mutation, RNG, inventory, economy, save or claim commands.</summary>
    public sealed class TacticalLab
    {
        public const int Size=5, MaxRounds=12;
        private LabBoard board;
        private LabBoard cachedDraft,cachedPreview;
        private void InvalidatePlan(){cachedDraft=null;cachedPreview=null;}
        private readonly List<LabAction> plan=new List<LabAction>();
        private List<LabIntent> intents;
        public TacticalLab(IReadOnlyList<LabDragon> team,LabScenario scenario=LabScenario.MeadowDuel,IReadOnlyList<LabBondLink> bonds=null)
        {
            if(team==null||team.Count<1||team.Count>3)throw new ArgumentException("team");
            var units=new List<LabUnit>();int[] start={5,10,15};
            for(int i=0;i<team.Count;i++)units.Add(new LabUnit(i,false,team[i]??throw new ArgumentNullException(nameof(team)),start[i]));
            units.Add(new LabUnit(team.Count,true,LabDragon.Sample("sprout"),9));
            units.Add(new LabUnit(team.Count+1,true,LabDragon.Sample("emberling"),14));
            units.Add(new LabUnit(team.Count+2,true,LabDragon.Sample("droplet"),19));
            if(!Enum.IsDefined(typeof(LabScenario),scenario))throw new ArgumentException("scenario");
            var links=new List<LabBondLink>();int mask=0;
            if(bonds!=null)foreach(var link in bonds)
            {
                if(link==null||link.Second>=team.Count||(mask&link.Mask)!=0)throw new ArgumentException("invalid practice bonds");
                if(link.Kind==LabBondKind.Confluence)
                {
                    bool possible=false;
                    foreach(var x in team[link.First].Affinities)foreach(var y in team[link.Second].Affinities)
                        if(React(ElementSurface(x),y)==link.Surface)possible=true;
                    if(!possible)throw new ArgumentException("unavailable bond reaction");
                }
                links.Add(link);mask|=link.Mask;
            }
            board=new LabBoard{units=units.ToArray(),Scenario=scenario,links=links.ToArray()};
            if(scenario==LabScenario.ShrineGuard)
            {
                board.terrain[7]=board.terrain[17]=LabTerrain.Rock;
                Paint(board,11,LabSurface.Nature,3);Paint(board,13,LabSurface.Water,3);
            }
            else if(scenario==LabScenario.RiverCrossing)
            {
                foreach(int cell in new[]{2,7,12,17})board.terrain[cell]=LabTerrain.DeepWater;
                board.terrain[1]=board.terrain[18]=LabTerrain.Rock;
                Paint(board,11,LabSurface.Water,3);Paint(board,16,LabSurface.Nature,3);
            }
            else{Paint(board,11,LabSurface.Water,3);Paint(board,12,LabSurface.Water,3);Paint(board,17,LabSurface.Nature,3);}
            intents=MakeIntents(board);
        }
        public LabBoard Current=>board.Copy();
        public IReadOnlyList<LabAction> Plan=>plan.AsReadOnly();
        public IReadOnlyList<LabIntent> Intents=>intents.AsReadOnly();
        public bool HasActed(int id){foreach(var a in plan)if(a.Unit==id||(a.Kind==LabActionKind.Bond&&a.Partner==id))return true;return false;}
        public bool Ready
        {
            get
            {
                if(board.Outcome!=LabOutcome.Ongoing)return false;
                var draft=DraftInternal();
                foreach(var u in draft.units)if(!u.Enemy&&u.Alive&&!HasActed(u.Id))return false;
                return true;
            }
        }
        public static bool ValidCell(int cell)=>cell>=0&&cell<25;
        public static int Distance(int a,int b)=>Math.Abs(a%5-b%5)+Math.Abs(a/5-b/5);
        public static LabSurface ElementSurface(ElementType e)=>e switch
        {
            ElementType.Fire=>LabSurface.Fire,ElementType.Water=>LabSurface.Water,ElementType.Nature=>LabSurface.Nature,
            ElementType.Sky=>LabSurface.Sky,_=>LabSurface.Astral
        };
        public static LabSurface React(LabSurface old,ElementType element)
        {
            var next=ElementSurface(element);
            bool Pair(LabSurface a,LabSurface b)=>(old==a&&next==b)||(old==b&&next==a);
            if(Pair(LabSurface.Fire,LabSurface.Water))return LabSurface.Steam;
            if(Pair(LabSurface.Water,LabSurface.Sky))return LabSurface.Ice;
            if(Pair(LabSurface.Fire,LabSurface.Sky))return LabSurface.Lightning;
            if(Pair(LabSurface.Water,LabSurface.Nature))return LabSurface.Growth;
            if(Pair(LabSurface.Fire,LabSurface.Nature))return LabSurface.Ash;
            if(Pair(LabSurface.Nature,LabSurface.Sky))return LabSurface.Spores;
            return next;
        }
        private static void Paint(LabBoard b,int cell,LabSurface surface,int turns=2){b.surfaces[cell]=surface;b.ttl[cell]=turns;}
        private static bool Landable(LabBoard b,LabUnit u,int cell,bool ignoreOccupancy=false)
        {
            if(!ValidCell(cell)||(!ignoreOccupancy&&b.At(cell)!=null)||b.Terrain(cell)==LabTerrain.Rock)return false;
            if(b.Terrain(cell)==LabTerrain.DeepWater&&!u.Dragon.Can(LabMobility.Swim)&&!u.Dragon.Can(LabMobility.Fly))return false;
            return b.Surface(cell)!=LabSurface.Ice||u.Dragon.Can(LabMobility.Fly)||(b.Scenario==LabScenario.MeadowDuel&&u.Dragon.Has(ElementType.Sky));
        }

        static bool NaturalMove(LabBoard b,LabUnit u,int cell)
        {
            if(b==null||u==null||!u.Alive||!Landable(b,u,cell))return false;
            int dist=Distance(u.Cell,cell);
            if(dist==1)return true;
            if(dist!=2||b.Scenario==LabScenario.MeadowDuel)return false;
            if(u.Dragon.Can(LabMobility.Fly))return true;
            for(int middle=0;middle<25;middle++)
            {
                if(Distance(u.Cell,middle)!=1||Distance(middle,cell)!=1)continue;
                if(u.Dragon.Can(LabMobility.Burrow)&&b.Terrain(middle)==LabTerrain.Rock&&b.Terrain(cell)==LabTerrain.Land)return true;
                if(u.Dragon.Can(LabMobility.Swim)&&b.Terrain(middle)==LabTerrain.DeepWater&&Landable(b,u,middle))return true;
            }
            return false;
        }
        // Compass provides one extra two-step dry-land move per match. It does not grant flight,
        // bypass an occupied tile, or change push/relay landing legality.
        static bool CompassMove(LabBoard b,LabUnit u,int cell)
        {
            if(b==null||u==null||!u.Alive||u.Dragon.Relic!=LabRelic.WindCompass||u.RelicUses!=0||
                !Landable(b,u,cell)||b.Terrain(u.Cell)!=LabTerrain.Land||b.Terrain(cell)!=LabTerrain.Land||
                Distance(u.Cell,cell)!=2)return false;
            for(int middle=0;middle<25;middle++)
                if(Distance(u.Cell,middle)==1&&Distance(middle,cell)==1&&b.Terrain(middle)==LabTerrain.Land&&Landable(b,u,middle))return true;
            return false;
        }
        public static bool CanMove(LabBoard b,LabUnit u,int cell)=>NaturalMove(b,u,cell)||CompassMove(b,u,cell);
        private static bool MoveLegal(LabBoard b,LabUnit u,int cell)=>CanMove(b,u,cell);
        static void RelicUsed(LabBoard b,LabUnit u)
        {
            u.RelicUses++;b.log.Add("Relic "+u.Dragon.Relic+" · "+u.Dragon.Name);
        }
        // Private memoized snapshots never escape to callers or candidate resolvers.
        // Invalidate on each successful edit, clear or commit; failed actions are read-only.
        private LabBoard DraftInternal()
        {
            if(cachedDraft!=null)return cachedDraft;
            var b=board.Copy();
            if(plan.Count>0){b.log.Clear();foreach(var a in plan)Apply(b,a);}
            cachedDraft=b;return b;
        }
        public LabBoard Draft=>DraftInternal().Copy();
        public bool CanPlan(LabAction a)
        {
            if(board.Outcome!=LabOutcome.Ongoing||a.Unit<0||a.Unit>=board.units.Length||HasActed(a.Unit)||!ValidCell(a.Cell))return false;
            var b=DraftInternal();var u=b.units[a.Unit];
            if(!u.Alive||u.Enemy)return false;
            if(a.Kind==LabActionKind.Bond)return CanBond(b,u,a);
            if(a.Partner!=-1)return false;
            if(a.Kind==LabActionKind.Wait)return a.Cell==u.Cell;
            if(a.Kind==LabActionKind.Move)return MoveLegal(b,u,a.Cell);
            if(a.Kind!=LabActionKind.Cast||!u.Dragon.AllowsCast(a.Element,a.Form,a.Effect))return false;
            int range=a.Form==LabForm.Burst?2:3;
            return Distance(u.Cell,a.Cell)<=range;
        }
        public static LabBondLink Link(LabBoard b,int first,int second)
        {
            foreach(var link in b.Links)if(link.Includes(first)&&link.Other(first)==second)return link;
            return null;
        }
        bool CanBond(LabBoard b,LabUnit u,LabAction a)
        {
            if(a.Partner<0||a.Partner>=b.units.Length||a.Partner==u.Id||HasActed(a.Partner))return false;
            var ally=b.units[a.Partner];
            int range=u.Dragon.Relic==LabRelic.CompanionPendant||ally.Dragon.Relic==LabRelic.CompanionPendant?3:2;
            if(!ally.Alive||ally.Enemy||Distance(u.Cell,ally.Cell)>range)return false;
            var link=Link(b,u.Id,ally.Id);
            if(link==null||(b.UsedBondMask&link.Mask)!=0)return false;
            if(link.Kind==LabBondKind.Confluence)
                return Distance(u.Cell,a.Cell)<=2&&Distance(ally.Cell,a.Cell)<=2&&b.Terrain(a.Cell)!=LabTerrain.Rock;
            if(a.Cell!=ally.Cell)return false;
            return link.Kind!=LabBondKind.Relay||(Landable(b,u,ally.Cell,true)&&Landable(b,ally,u.Cell,true));
        }
        static void ApplyBond(LabBoard b,LabUnit u,LabAction a)
        {
            var ally=b.units[a.Partner];var link=Link(b,u.Id,ally.Id);
            b.UsedBondMask|=link.Mask;
            if(Distance(u.Cell,ally.Cell)>2)
                RelicUsed(b,u.Dragon.Relic==LabRelic.CompanionPendant?u:ally);
            ally.Actions++;u.BondActions++;ally.BondActions++;
            switch(link.Kind)
            {
                case LabBondKind.Guard:
                    u.Shield=Math.Max(u.Shield,7);ally.Shield=Math.Max(ally.Shield,7);
                    u.Weakened=ally.Weakened=false;break;
                case LabBondKind.Relay:
                    int cell=u.Cell;u.Cell=ally.Cell;ally.Cell=cell;
                    u.Shield=Math.Max(u.Shield,4);ally.Shield=Math.Max(ally.Shield,4);break;
                case LabBondKind.Confluence:
                    Paint(b,a.Cell,link.Surface,3);break;
            }
            b.log.Add("Bond "+link.Kind+" · "+u.Dragon.Name+" + "+ally.Dragon.Name+
                (link.Kind==LabBondKind.Confluence?" · "+link.Surface:""));
        }
        // Evaluate a legal extension without changing the authoritative board or current plan.
        public bool TryForecast(LabAction action,out LabBoard forecast)
        {
            forecast=null;if(!CanPlan(action))return false;
            var b=DraftInternal().Copy();if(plan.Count==0)b.log.Clear();Apply(b,action);
            var actions=new List<LabAction>(plan){action};forecast=ResolveForecast(b,actions);return true;
        }
        public bool TryPlan(LabAction a){if(!CanPlan(a))return false;plan.Add(a);InvalidatePlan();return true;}
        public bool Undo(){if(plan.Count==0)return false;plan.RemoveAt(plan.Count-1);InvalidatePlan();return true;}
        public void ClearPlan(){if(plan.Count>0){plan.Clear();InvalidatePlan();}}
        private static void Damage(LabBoard b,LabUnit u,int amount,LabUnit source=null)
        {
            if(!u.Alive||amount<=0)return;
            int absorbed=Math.Min(u.Shield,amount);u.Shield-=absorbed;
            int lost=Math.Min(u.Hp,amount-absorbed);u.Hp-=lost;
            u.DamageTaken+=lost;u.ShieldAbsorbed+=absorbed;if(source!=null)source.DamageDealt+=lost;
            b.log.Add(u.Dragon.Name+" #"+(u.Id+1)+" -"+lost+" HP"+(absorbed>0?" ("+absorbed+" shield)":""));
        }
        private static void Push(LabBoard b,LabUnit caster,LabUnit target)
        {
            int dx=target.Cell%5-caster.Cell%5,dy=target.Cell/5-caster.Cell/5;
            if(dx==0&&dy==0)return;
            int x=target.Cell%5,y=target.Cell/5;
            if(Math.Abs(dx)>=Math.Abs(dy))x+=Math.Sign(dx);else y+=Math.Sign(dy);
            if(x<0||x>=5||y<0||y>=5)return;
            int dest=y*5+x;if(Landable(b,target,dest))target.Cell=dest;
        }
        private static void Apply(LabBoard b,LabAction a)
        {
            var u=b.units[a.Unit];if(!u.Alive)return;
            u.Actions++;
            if(a.Kind==LabActionKind.Bond){ApplyBond(b,u,a);return;}
            if(a.Kind==LabActionKind.Move){if(!NaturalMove(b,u,a.Cell)&&CompassMove(b,u,a.Cell))RelicUsed(b,u);u.Cell=a.Cell;b.log.Add(u.Dragon.Name+" → "+(a.Cell%5+1)+","+(a.Cell/5+1));return;}
            if(a.Kind==LabActionKind.Wait){b.log.Add(u.Dragon.Name+" wait");return;}
            var cells=new List<int>{a.Cell};
            if(a.Form==LabForm.Burst)
            {for(int i=0;i<25;i++)if(Distance(a.Cell,i)==1)cells.Add(i);}
            else if(a.Form==LabForm.Chain)
            {
                foreach(var target in b.units)
                    if(target.Alive&&target.Enemy!=u.Enemy&&target.Cell!=a.Cell&&Distance(target.Cell,a.Cell)<=2){cells.Add(target.Cell);break;}
            }
            // Snapshot original targets so push never causes a second direct hit.
            var targets=new List<LabUnit>();foreach(int cell in cells){var t=b.At(cell);if(t!=null&&t.Enemy!=u.Enemy)targets.Add(t);}
            int power=a.Form==LabForm.Bolt?10:a.Form==LabForm.Burst?5:6;
            if(u.Weakened){power=Math.Max(1,power-3);u.Weakened=false;}
            foreach(var target in targets)
            {
                int dmg=b.Surface(target.Cell)==LabSurface.Steam?Math.Max(1,power/2):power;
                Damage(b,target,dmg,u);
                if(target.Alive&&a.Effect==LabEffect.Push)Push(b,u,target);
                if(target.Alive&&a.Effect==LabEffect.Weaken)target.Weakened=true;
            }
            if(a.Effect==LabEffect.Ward)u.Shield=Math.Max(u.Shield,4);
            // The mirror adds paint, not another direct hit. Extend away from caster.
            if(a.Form==LabForm.Bolt&&u.Dragon.Relic==LabRelic.AstralMirror)
            {
                int dx=a.Cell%5-u.Cell%5,dy=a.Cell/5-u.Cell/5;
                int x=a.Cell%5,y=a.Cell/5;
                if(dx!=0||dy!=0)
                {
                    if(Math.Abs(dx)>=Math.Abs(dy))x+=Math.Sign(dx);else y+=Math.Sign(dy);
                    if(x>=0&&x<5&&y>=0&&y<5&&b.Terrain(y*5+x)!=LabTerrain.Rock){cells.Add(y*5+x);RelicUsed(b,u);}
                }
            }
            // Resolve reactions after direct effects. One reaction per painted tile.
            bool seedUsed=false,crystalUsed=false;
            var lightning=new HashSet<int>();var spores=new List<int>();var beforeSurfaces=(LabSurface[])b.surfaces.Clone();
            foreach(int cell in cells)
            {
                var old=b.Surface(cell);var next=React(old,a.Element);
                bool seed=next==LabSurface.Growth&&u.Dragon.Relic==LabRelic.AncientSeed;
                Paint(b,cell,next,seed?3:2);seedUsed|=seed;
                if(next!=ElementSurface(a.Element)){u.Reactions++;b.log.Add(next+" @"+(cell%5+1)+","+(cell/5+1));}
                if(next==LabSurface.Lightning)
                    for(int i=0;i<25;i++)
                    {
                        int distance=Distance(cell,i);
                        if(distance==0||beforeSurfaces[i]!=LabSurface.Water)continue;
                        if(distance==1||(distance==2&&u.Dragon.Relic==LabRelic.ResonanceCrystal))
                        {lightning.Add(i);if(distance==2)crystalUsed=true;}
                    }
                if(next==LabSurface.Spores)spores.Add(cell);
            }
            if(seedUsed||crystalUsed)RelicUsed(b,u);
            // Stable cell order and at most one chain hit per tile per cast.
            for(int i=0;i<25;i++)if(lightning.Contains(i))
            {var t=b.At(i);if(t!=null&&t.Enemy!=u.Enemy)Damage(b,t,4,u);}
            foreach(int cell in spores)
                for(int i=0;i<25;i++)if(Distance(cell,i)==1&&b.Surface(i)==LabSurface.Clear)Paint(b,i,LabSurface.Nature);
        }
        private static List<LabIntent> MakeIntents(LabBoard b)
        {
            var list=new List<LabIntent>();
            foreach(var enemy in b.units)
            {
                if(!enemy.Alive||!enemy.Enemy)continue;
                LabUnit target=null;int nearest=int.MaxValue;
                foreach(var ally in b.units)
                    if(ally.Alive&&!ally.Enemy&&Distance(ally.Cell,enemy.Cell)<nearest){target=ally;nearest=Distance(ally.Cell,enemy.Cell);}
                if(target==null)continue;
                if(nearest<=3){list.Add(new LabIntent(enemy.Id,target.Cell,true));continue;}
                int next=enemy.Cell,best=nearest;
                for(int i=0;i<25;i++)if(MoveLegal(b,enemy,i)&&Distance(i,target.Cell)<best){next=i;best=Distance(i,target.Cell);}
                list.Add(new LabIntent(enemy.Id,next,false));
            }
            return list;
        }
        private static void FinishRound(LabBoard b,List<LabIntent> fixedIntents)
        {
            foreach(var intent in fixedIntents)
            {
                var enemy=b.units[intent.Unit];if(!enemy.Alive)continue;
                if(!intent.Attack){if(MoveLegal(b,enemy,intent.Cell))enemy.Cell=intent.Cell;continue;}
                if(Distance(enemy.Cell,intent.Cell)>3)continue;
                var target=b.At(intent.Cell);int power=enemy.Weakened?4:7;enemy.Weakened=false;
                if(target!=null&&!target.Enemy)Damage(b,target,b.Surface(target.Cell)==LabSurface.Steam?Math.Max(1,power/2):power,enemy);
            }
            foreach(var u in b.units)if(u.Alive)
            {
                if(b.Surface(u.Cell)==LabSurface.Growth){int heal=Math.Min(30-u.Hp,3);u.Hp+=heal;u.HealingReceived+=heal;}
                if(b.Surface(u.Cell)==LabSurface.Ash)Damage(b,u,3);
            }
            for(int i=0;i<25;i++)if(b.ttl[i]>0&&--b.ttl[i]==0)b.surfaces[i]=LabSurface.Clear;
            bool allies=false,enemies=false;
            foreach(var u in b.units)if(u.Alive){if(u.Enemy)enemies=true;else allies=true;}
            if(b.Scenario==LabScenario.MeadowDuel)
            {
                if(!allies&&!enemies)b.Outcome=LabOutcome.Draw;
                else if(!enemies)b.Outcome=LabOutcome.Won;
                else if(!allies)b.Outcome=LabOutcome.Lost;
                else if(b.Round>=MaxRounds)b.Outcome=LabOutcome.Draw;
                else b.Round++;
                return;
            }
            // Objectives count only after enemy intents and surface damage.
            var occupant=b.At(b.ObjectiveCell);
            if(occupant!=null&&!occupant.Enemy)b.ObjectiveProgress++;
            else if(b.Scenario==LabScenario.ShrineGuard)b.ObjectiveProgress=0;
            if(!allies)b.Outcome=LabOutcome.Lost;
            else if(b.ObjectiveProgress>=b.ObjectiveRequired)b.Outcome=LabOutcome.Won;
            else if(b.Round>=MaxRounds)b.Outcome=LabOutcome.Lost;
            else b.Round++;
        }
        private LabBoard ResolveForecast(LabBoard b,IReadOnlyList<LabAction> actions)
        {
            if(b.Outcome==LabOutcome.Ongoing)
            {
                FinishRound(b,intents);
                int activeMask=0;
                foreach(var action in actions)if(action.Kind!=LabActionKind.Wait)
                {activeMask|=1<<action.Unit;if(action.Kind==LabActionKind.Bond)activeMask|=1<<action.Partner;}
                for(int a=0;a<3&&a<b.units.Length&&!b.units[a].Enemy;a++)
                    for(int other=a+1;other<3&&other<b.units.Length&&!b.units[other].Enemy;other++)
                    {
                        var u=b.units[a];var v=b.units[other];
                        if((activeMask&(1<<a))!=0&&(activeMask&(1<<other))!=0&&u.Alive&&v.Alive&&Distance(u.Cell,v.Cell)<=1)
                            b.PracticedPairMask|=LabBondRules.PairMask(a,other);
                    }
            }
            return b;
        }
        private LabBoard PreviewInternal()
        {
            if(cachedPreview!=null)return cachedPreview;
            var b=DraftInternal().Copy();if(b.Outcome==LabOutcome.Ongoing&&plan.Count==0)b.log.Clear();
            cachedPreview=ResolveForecast(b,plan);return cachedPreview;
        }
        public LabBoard Preview()=>PreviewInternal().Copy();
        public bool Commit()
        {
            if(!Ready)return false;
            board=PreviewInternal();plan.Clear();InvalidatePlan();
            intents=board.Outcome==LabOutcome.Ongoing?MakeIntents(board):new List<LabIntent>();
            return true;
        }
    }
}
