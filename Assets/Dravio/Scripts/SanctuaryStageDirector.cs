using Dravio.Domain.Core;
using Dravio.Platform.Unity;
using UnityEngine;

namespace Dravio
{
    /// <summary>
    /// Feeds <see cref="SanctuaryVisualStage.Current"/> from the live session twice a second (cleared veils come from the save). Put one in a game scene
    /// with the diorama; without it the diorama shows the full world (Act6). Presentation: reads GameState; the only
    /// command it sends is ClearVeilGateCommand when the player clears a veil.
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
            // Cleared veils live in the save (playerProgress.clearedVeils): a restart keeps the opened realms.
            var saved=state.PlayerProgress?.ClearedVeils;
            if(saved!=null)foreach(var g in saved)SanctuaryVisualStage.ClearedGates.Add(g);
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
            string gate=SanctuaryStageEvaluator.GateId(stage);
            // Saved through the command bus; a read-only session still opens the veil for this run.
            var err=host.Session.Send(id=>new ClearVeilGateCommand(id,gate));
            if(err!=null && err.Code!=DomainErrorCode.VeilGateCleared)Debug.LogWarning("Dravio veil "+gate+" not saved: "+err.WireCode);
            SanctuaryVisualStage.ClearedGates.Add(gate);
            next=0f;
            return stage;
        }

        void OnDisable(){if(SanctuaryVisualStage.DebugOverride==null)SanctuaryVisualStage.Current=SanctuaryStageEvaluator.Last;}
    }
}
