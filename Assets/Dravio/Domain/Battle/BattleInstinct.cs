using System;
using System.Collections.Generic;

namespace Dravio.Domain.Battle
{
    public enum InstinctFocus { Balanced, Assault, Survival, Elemental, Objective }
    public enum InstinctBond { Never, Emergency, Allowed }
    public readonly struct InstinctProfile
    {
        public InstinctProfile(InstinctFocus focus,InstinctBond bond=InstinctBond.Emergency)
        {Focus=focus;Bond=bond;}
        public InstinctFocus Focus{get;}
        public InstinctBond Bond{get;}
        public static InstinctProfile Default=>new InstinctProfile(InstinctFocus.Balanced,InstinctBond.Emergency);
    }
    public readonly struct InstinctSuggestion
    {
        public InstinctSuggestion(LabAction action,int score,int evaluated=0){Action=action;Score=score;Evaluated=evaluated;}
        public LabAction Action{get;} public int Score{get;} public int Evaluated{get;}
    }

    /// <summary>Bounded greedy one-action lookahead, using exact T01–T04 combat resolution.
    /// Existing planned actions remain in place. Never commits, uses RNG or changes progression.</summary>
    public static class BattleInstinct
    {
        static InstinctProfile Profile(IReadOnlyList<InstinctProfile> profiles,int id)
            =>profiles!=null&&id>=0&&id<profiles.Count?profiles[id]:InstinctProfile.Default;
        static int NearestEnemy(LabBoard board,LabUnit actor)
        {
            int best=8;foreach(var u in board.Units)
                if(u.Alive&&u.Enemy!=actor.Enemy)best=Math.Min(best,TacticalLab.Distance(actor.Cell,u.Cell));
            return best;
        }
        static int GoalDistance(LabBoard board)
        {
            if(board.ObjectiveCell<0)return 0;
            int best=10;foreach(var u in board.Units)
                if(u.Alive&&!u.Enemy)best=Math.Min(best,TacticalLab.Distance(u.Cell,board.ObjectiveCell));
            return best;
        }
        // River guidance uses static terrain and anatomy only. Occupancy, transient ice and
        // one-use compass are left to the exact legal-action resolver. Build once per suggestion.
        const int Unreachable=26;
        static bool RiverLand(LabBoard b,LabDragon dragon,int cell)
            =>b.Terrain(cell)!=LabTerrain.Rock&&(b.Terrain(cell)!=LabTerrain.DeepWater||dragon.Can(LabMobility.Swim)||dragon.Can(LabMobility.Fly));
        static bool RiverStep(LabBoard b,LabDragon dragon,int from,int to)
        {
            if(!RiverLand(b,dragon,from)||!RiverLand(b,dragon,to))return false;
            int distance=TacticalLab.Distance(from,to);
            if(distance==1)return true;
            if(distance!=2)return false;
            if(dragon.Can(LabMobility.Fly))return true;
            for(int middle=0;middle<25;middle++)
            {
                if(TacticalLab.Distance(from,middle)!=1||TacticalLab.Distance(middle,to)!=1)continue;
                if(dragon.Can(LabMobility.Burrow)&&b.Terrain(middle)==LabTerrain.Rock&&b.Terrain(to)==LabTerrain.Land)return true;
                if(dragon.Can(LabMobility.Swim)&&b.Terrain(middle)==LabTerrain.DeepWater)return true;
            }
            return false;
        }
        static int[] RiverDistances(LabBoard b,LabDragon dragon)
        {
            var distance=new int[25];for(int i=0;i<25;i++)distance[i]=Unreachable;
            int goal=b.ObjectiveCell;if(!RiverLand(b,dragon,goal))return distance;
            var queue=new Queue<int>();distance[goal]=0;queue.Enqueue(goal);
            // Reverse edges: swimming/burrowing may have directional landing constraints.
            while(queue.Count>0)
            {
                int to=queue.Dequeue();
                for(int from=0;from<25;from++)
                    if(distance[from]==Unreachable&&RiverStep(b,dragon,from,to))
                    {distance[from]=distance[to]+1;queue.Enqueue(from);}
            }
            return distance;
        }
        static int[][] RiverRoutes(LabBoard b)
        {
            if(b.Scenario!=LabScenario.RiverCrossing)return null;
            var routes=new int[b.Units.Count][];
            foreach(var u in b.Units)if(!u.Enemy&&u.Alive)routes[u.Id]=RiverDistances(b,u.Dragon);
            return routes;
        }
        static int BestRiverDistance(LabBoard b,int[][] routes)
        {
            int best=Unreachable;
            foreach(var u in b.Units)
                if(u.Alive&&!u.Enemy&&routes[u.Id]!=null)best=Math.Min(best,routes[u.Id][u.Cell]);
            return best;
        }
        static bool EnemiesRemain(LabBoard b)
        {foreach(var u in b.Units)if(u.Enemy&&u.Alive)return true;return false;}
        static int Threatened(LabBoard board,IReadOnlyList<LabIntent> intents,int id)
        {
            var u=board.Units[id];int count=0;
            foreach(var intent in intents)
                if(intent.Attack&&intent.Cell==u.Cell&&board.Units[intent.Unit].Alive)count++;
            return count;
        }
        public static bool AllowsBond(InstinctProfile first,InstinctProfile second,int hpFirst,int hpSecond,int forecastFirst,int forecastSecond)
        {
            if(first.Bond==InstinctBond.Never||second.Bond==InstinctBond.Never)return false;
            if(first.Bond==InstinctBond.Allowed&&second.Bond==InstinctBond.Allowed)return true;
            return hpFirst<=12||hpSecond<=12||forecastFirst<=12||forecastSecond<=12;
        }
        static IEnumerable<LabAction> Candidates(LabBoard board,LabUnit u,IReadOnlyList<InstinctProfile> profiles,LabBoard baseline)
        {
            yield return new LabAction(u.Id,LabActionKind.Wait,u.Cell);
            for(int cell=0;cell<25;cell++)
            {
                if(TacticalLab.CanMove(board,u,cell))yield return new LabAction(u.Id,LabActionKind.Move,cell);
                if(u.Dragon.CircuitMode)
                {
                    foreach(var circuit in u.Dragon.Circuits)
                        if(TacticalLab.Distance(u.Cell,cell)<=(circuit.Form==LabForm.Burst?2:3))
                            yield return new LabAction(u.Id,LabActionKind.Cast,cell,circuit.Element,circuit.Form,circuit.Effect);
                }
                else
                    foreach(var element in u.Dragon.Affinities)
                        for(int f=0;f<3;f++)for(int e=0;e<3;e++)
                            if(TacticalLab.Distance(u.Cell,cell)<=(f==(int)LabForm.Burst?2:3))
                                yield return new LabAction(u.Id,LabActionKind.Cast,cell,element,(LabForm)f,(LabEffect)e);
                foreach(var link in board.Links)
                {
                    int partner=link.Other(u.Id);
                    if(partner<0||(board.UsedBondMask&link.Mask)!=0)continue;
                    var first=Profile(profiles,u.Id);var second=Profile(profiles,partner);
                    if(!AllowsBond(first,second,u.Hp,board.Units[partner].Hp,baseline.Units[u.Id].Hp,baseline.Units[partner].Hp))continue;
                    if(link.Kind!=LabBondKind.Confluence&&cell!=board.Units[partner].Cell)continue;
                    yield return new LabAction(u.Id,LabActionKind.Bond,cell,partner:partner);
                }
            }
        }
        static int Score(LabBoard baseline,LabBoard result,LabAction action,InstinctProfile profile,IReadOnlyList<LabIntent> intents,int[][] routes)
        {
            int damage=0,safety=0,reactions=0,control=0;
            for(int i=0;i<result.Units.Count;i++)
            {
                var old=baseline.Units[i];var now=result.Units[i];
                if(now.Enemy)
                {
                    damage+=old.Hp-now.Hp+(old.Alive&&!now.Alive?12:0);
                    if(now.Weakened&&!old.Weakened)control+=2;
                }
                else
                {
                    safety+=(now.Hp-old.Hp)*2+now.Shield-old.Shield+(now.Alive&&!old.Alive?30:old.Alive&&!now.Alive?-30:0);
                    reactions+=now.Reactions-old.Reactions;
                }
            }
            int terrainValue=0;
            for(int cell=0;cell<25;cell++)
            {
                if(result.Surface(cell)==LabSurface.Growth&&result.Remaining(cell)>baseline.Remaining(cell))
                {var occupant=result.At(cell);if(occupant!=null&&!occupant.Enemy)terrainValue++;}
            }
            int objective=(result.ObjectiveProgress-baseline.ObjectiveProgress)*14+(GoalDistance(baseline)-GoalDistance(result))*3;
            int approach=NearestEnemy(baseline,baseline.Units[action.Unit])-NearestEnemy(result,result.Units[action.Unit]);
            int evade=Threatened(baseline,intents,action.Unit)-Threatened(result,intents,action.Unit);
            int score=profile.Focus switch
            {
                InstinctFocus.Assault=>damage*6+safety*2+reactions+control*2+objective*2+approach*4+evade,
                InstinctFocus.Survival=>damage*2+safety*6+reactions+control*3+objective*2+approach+evade*4,
                InstinctFocus.Elemental=>damage*3+safety*3+reactions*14+terrainValue*2+control*2+objective*2+approach*2+evade,
                InstinctFocus.Objective=>damage*2+safety*3+reactions*2+control+objective*7+approach+evade*2,
                _=>damage*4+safety*4+reactions*4+control*2+objective*4+approach*2+evade*2
            };
            if(routes!=null)
            {
                int progress=BestRiverDistance(baseline,routes)-BestRiverDistance(result,routes);
                var oldActor=baseline.Units[action.Unit];var newActor=result.Units[action.Unit];
                var actorRoute=routes[action.Unit];
                int personal=actorRoute!=null&&oldActor.Alive&&newActor.Alive?actorRoute[oldActor.Cell]-actorRoute[newActor.Cell]:0;
                // Mission progress matters even when focus is Assault or Elemental.
                // Survival and terminal penalties remain in effect.
                score+=progress*64+personal*12;
                if(!EnemiesRemain(baseline))
                {
                    // No farming reactions, shields or healing in an empty arena.
                    // Let a dragon move out of a blocking ally's way even on a neutral step.
                    score=progress*100+personal*24+safety*2;
                    if(action.Kind==LabActionKind.Move)score+=2;
                }
            }
            if(result.Outcome==LabOutcome.Won&&baseline.Outcome!=LabOutcome.Won)score+=10000;
            if(result.Outcome==LabOutcome.Lost&&baseline.Outcome!=LabOutcome.Lost)score-=10000;
            // Joint moves spend two actions. Avoid wasting them on negligible gains.
            if(action.Kind==LabActionKind.Bond)score-=10;
            if(action.Kind==LabActionKind.Wait)score-=1;
            return score;
        }
        public static bool TrySuggest(TacticalLab lab,int actor,IReadOnlyList<InstinctProfile> profiles,out InstinctSuggestion suggestion)
        {
            suggestion=default;
            if(lab==null||lab.Current.Outcome!=LabOutcome.Ongoing)return false;
            var draft=lab.Draft;
            if(actor<0||actor>=draft.Units.Count||draft.Units[actor].Enemy||!draft.Units[actor].Alive||lab.HasActed(actor))return false;
            var baseline=lab.Preview();var profile=Profile(profiles,actor);
            int best=int.MinValue,evaluated=0;bool found=false;LabAction selected=default;
            var intents=lab.Intents;var routes=RiverRoutes(draft);
            foreach(var action in Candidates(draft,draft.Units[actor],profiles,baseline))
            {
                if(!lab.TryForecast(action,out var forecast))continue;
                evaluated++;
                int score=Score(baseline,forecast,action,profile,intents,routes);
                if(found&&score<=best)continue;
                best=score;found=true;selected=action;
            }
            if(found)suggestion=new InstinctSuggestion(selected,best,evaluated);
            return found;
        }
        public static int FillPlan(TacticalLab lab,IReadOnlyList<InstinctProfile> profiles)
        {
            if(lab==null||lab.Current.Outcome!=LabOutcome.Ongoing)return 0;
            int count=0;
            // At most three allied slots; current draft is refreshed after each addition.
            for(int actor=0;actor<3;actor++)
                if(TrySuggest(lab,actor,profiles,out var choice)&&lab.TryPlan(choice.Action))count++;
            return count;
        }
    }
}
