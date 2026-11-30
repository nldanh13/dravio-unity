using System.Collections.Generic;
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
    [DefaultExecutionOrder(-100), DisallowMultipleComponent]
    public sealed class SanctuaryStageDirector : MonoBehaviour
    {
        public DravioSessionHost host;
        float next;
        string saveId;
        SanctuaryStage? appliedArt;
        readonly GameplayNestDisplay nestDisplay=new GameplayNestDisplay();
        readonly List<(GameObject go, SanctuaryStage required)> stagedArt = new List<(GameObject, SanctuaryStage)>();

        void Start()
        {
            // Overrides belong to the authoring preview, not to a newly loaded game.
            SanctuaryVisualStage.DebugOverride=null;
            SanctuaryVisualStage.ClearedGates.Clear();
            var meadow= SectCompoundScene.Root(gameObject.scene,SectCompoundScene.Zones[0]);
            if(meadow!=null)
            {
                nestDisplay.Bind(meadow);
                foreach(var t in meadow.GetComponentsInChildren<Transform>(true))
                {
                    if(t.name=="LM_GreenhouseTower" && t.gameObject.activeSelf)stagedArt.Add((t.gameObject,SanctuaryStage.Act1B_Greenhouse));
                    else if((t.name=="SM_Prop_MarketStall" || t.name=="SM_Prop_PondPierPavilion" || t.name=="LotusShoreDeck") && t.gameObject.activeSelf)
                        stagedArt.Add((t.gameObject,SanctuaryStage.Act1A_MeadowCompanion));
                }
                // These are static hero art, never a canonical resident.
                foreach(var root in gameObject.scene.GetRootGameObjects())
                    foreach(var t in root.GetComponentsInChildren<Transform>(true))
                        if(t.name=="SK_Emberling_Red" || t.name=="SK_Dragon_AzureBaby" || t.name=="SK_Dragon_WaterAbyss")
                            t.gameObject.SetActive(false);
            }
            Update();
        }

        void Update()
        {
            if(Time.unscaledTime<next)return;
            next=Time.unscaledTime+.5f;
            if(host==null)host=FindAnyObjectByType<DravioSessionHost>();
            var state=host!=null && host.Session!=null?host.Session.State:null;
            if(state==null)return;
            nestDisplay.Refresh(state);
            // Cleared veils live in the save (playerProgress.clearedVeils): a restart keeps the opened realms.
            if(saveId!=state.SaveId)
            {
                saveId=state.SaveId;
                SanctuaryVisualStage.DebugOverride=null;
                appliedArt=null;
            }
            SanctuaryVisualStage.ClearedGates.Clear();
            var saved=state.PlayerProgress?.ClearedVeils;
            if(saved!=null)foreach(var g in saved)SanctuaryVisualStage.ClearedGates.Add(g);
            SanctuaryVisualStage.Current=SanctuaryProgressSource.StageOf(state,SanctuaryVisualStage.ClearedGates);
            var stage=SanctuaryVisualStage.Effective;
            if(appliedArt!=stage)
            {
                appliedArt=stage;
                foreach(var item in stagedArt)if(item.go!=null)item.go.SetActive(stage>=item.required);
            }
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
            if(err!=null && err.Code!=DomainErrorCode.VeilGateCleared)
            {Debug.LogWarning("Dravio veil "+gate+" not saved: "+err.WireCode);return null;}
            SanctuaryVisualStage.ClearedGates.Add(gate);
            next=0f;
            return stage;
        }

        void OnDisable(){if(SanctuaryVisualStage.DebugOverride==null)SanctuaryVisualStage.Current=SanctuaryStageEvaluator.Last;}
    }
}
