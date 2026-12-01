using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio.EnvironmentArt.EditorTools
{
    /// <summary>
    /// Island polish v20 (Docs/ORIGIN_ISLAND_PLAN_V18.md, "v20"): one-time pass after v19 on an already migrated scene.
    /// 1. The v12 stone steps from the main plateau down to the sand terrace were 2.1 m wide and grey under the warm-rock
    ///    shader, so they read as a thin metal ladder: rebuild them 3.2 m wide in a light sandstone, same landing points.
    /// 2. The uploaded coral clusters stand on a grey rock base that sat on the water like a placeholder stand: sink each
    ///    cluster by 35% of its height so the base goes under the water and only the coral shows.
    /// </summary>
    public static partial class TerrainBeautyPass
    {
        const string PolishMarkerV20="IslandPolish_v20";

        public static bool ApplyIslandPolishV20(Scene scene)
        {
            if(!ReadabilitySceneV15(scene) || !SectCompoundScene.IsApplied(scene))return false;
            var meadow=SectCompoundScene.Root(scene,SectCompoundScene.Zones[0]);
            var ocean=SectCompoundScene.Root(scene,SectCompoundScene.Zones[1]);
            if(meadow==null || ocean==null || meadow.Find(PolishMarkerV20)!=null)return false;
            Undo.IncrementCurrentGroup();Undo.SetCurrentGroupName("Island polish v20");
            var created=new List<string>();
            bool stairs=false;
            try{stairs=WideStairsV20(meadow,ocean,created);}
            catch(Exception ex){Debug.LogWarning("[Dravio v20] Sand-terrace steps kept: "+ex.Message);}
            int corals=SinkCoralsV20(ocean);
            Group(meadow,PolishMarkerV20);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Dravio v20] Island polish: sand-terrace steps {(stairs?"rebuilt 3.2 m wide":"kept")}, {corals} coral clusters sunk.");
            return true;
        }

        static bool WideStairsV20(Transform meadow,Transform ocean,List<string> created)
        {
            var old=ocean.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r=>r.name=="StoneStepsToSandTerrace" && r.enabled);
            var main=meadow.Find("Main_Plateau");var terrace=ocean.Find("Coastal_Terrace");
            var source=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_V3_WarmRock.mat");
            if(old==null || main==null || terrace==null || source==null)return false;
            SectLanding(new Cap(main),new Cap(terrace),out var p0,out var p1);
            var steps=new SectMesh();SectSteps(steps,p0,p1,3.2f);
            var stone=SectMaterial("SandstoneStepsV20",source,created,"#E6D6AF");
            SetV4(stone,"_MossCoverage",0);EditorUtility.SetDirty(stone);
            var r=SectSave(old.transform.parent,"StoneStepsToSandTerrace_v20",steps,stone,created);
            if(r==null)return false;
            HideArt(old);
            return true;
        }

        static int SinkCoralsV20(Transform ocean)
        {
            int count=0;
            foreach(var t in FindTopV19(ocean,x=>x.name.StartsWith("SM_Coral_Cluster",StringComparison.Ordinal)))
            {
                if(!SectBounds(t,out var b,true) || b.size.y<.2f)continue;
                SectMove(t,Vector3.down*(b.size.y*.35f));count++;
            }
            return count;
        }
    }
}
