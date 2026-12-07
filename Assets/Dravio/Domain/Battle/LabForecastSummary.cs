using System;

namespace Dravio.Domain.Battle
{
    /// <summary>Plain-language round forecast metrics from the real resolver, not a second damage formula.
    /// Deltas use cumulative counters so simultaneous healing cannot hide damage.</summary>
    public readonly struct LabForecastSummary
    {
        public int EnemyHpLost{get;}
        public int AllyHpLost{get;}
        public int AllyHealing{get;}
        public int AllyKnockouts{get;}
        public int Reactions{get;}
        public int PlannedAllies{get;}
        public int LivingAllies{get;}
        public LabOutcome Outcome{get;}
        public bool Complete=>PlannedAllies==LivingAllies;
        internal LabForecastSummary(int enemy,int ally,int healing,int knockouts,int reactions,int planned,int living,LabOutcome outcome)
        {EnemyHpLost=enemy;AllyHpLost=ally;AllyHealing=healing;AllyKnockouts=knockouts;Reactions=reactions;PlannedAllies=planned;LivingAllies=living;Outcome=outcome;}
        public static LabForecastSummary For(TacticalLab lab)
        {
            if(lab==null)throw new ArgumentNullException(nameof(lab));
            var before=lab.Current;var after=lab.Preview();
            int enemy=0,ally=0,healing=0,knockouts=0,reactions=0,planned=0,living=0;
            for(int i=0;i<before.Units.Count;i++)
            {
                var old=before.Units[i];var next=after.Units[i];
                int lost=next.DamageTaken-old.DamageTaken;
                if(old.Enemy){enemy+=lost;continue;}
                ally+=lost;healing+=next.HealingReceived-old.HealingReceived;
                reactions+=next.Reactions-old.Reactions;
                if(old.Alive&&!next.Alive)knockouts++;
                if(old.Alive){living++;if(lab.HasActed(old.Id))planned++;}
            }
            return new LabForecastSummary(enemy,ally,healing,knockouts,reactions,planned,living,after.Outcome);
        }
    }
}
