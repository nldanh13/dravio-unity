using Dravio.Platform.Unity;
using UnityEngine;

namespace Dravio
{
    /// <summary>
    /// Feeds <see cref="SanctuaryVisualStage.Current"/> from the live session twice a second. Put one in a game scene
    /// with the diorama; without it the diorama shows the full world (Act6). Presentation only: reads GameState, never
    /// sends a command.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SanctuaryStageDirector : MonoBehaviour
    {
        public DravioSessionHost host;
        float next;

        void Update()
        {
            if(Time.unscaledTime<next)return;
            next=Time.unscaledTime+.5f;
            if(host==null)host=FindAnyObjectByType<DravioSessionHost>();
            var state=host!=null && host.Session!=null?host.Session.State:null;
            if(state==null)return;
            SanctuaryVisualStage.Current=SanctuaryProgressSource.StageOf(state,SanctuaryVisualStage.ClearedGates);
        }

        /// <summary>
        /// The player pressed "Khơi thông / Vén mây": records the next stage's gate if its prerequisites are met.
        /// Returns the stage that opened, or null when it is not ready.
        /// </summary>
        public SanctuaryStage? ClearNextGate()
        {
            var state=host!=null && host.Session!=null?host.Session.State:null;
            if(state==null)return null;
            var snapshot=SanctuaryProgressSource.FromState(state,SanctuaryVisualStage.ClearedGates);
            if(!SanctuaryStageEvaluator.CanUnlockNext(snapshot,out var stage))return null;
            SanctuaryVisualStage.ClearedGates.Add(SanctuaryStageEvaluator.GateId(stage));
            next=0f;
            return stage;
        }

        void OnDisable(){if(SanctuaryVisualStage.DebugOverride==null)SanctuaryVisualStage.Current=SanctuaryStageEvaluator.Last;}
    }
}
