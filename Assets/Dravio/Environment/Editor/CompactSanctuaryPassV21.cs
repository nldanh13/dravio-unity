using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Dravio.EnvironmentArt.EditorTools
{
    /// <summary>Compact sanctuary v21: a conservative art pass inspired by the approved island concept.
    /// Keeps plot IDs, positions, collision/navigation data, terrain and pond/waterfall chain intact.
    /// Opt-in comparison on a separate v20 preview scene only; never runs on canonical gameplay/Online. No runtime generation or extra lights.</summary>
    public static partial class TerrainBeautyPass
    {
        const string CompactPreviewSceneV21="Assets/Dravio/Scenes/OriginCompactPreview.unity";
        const string CompactMarkerV21="CompactSanctuary_v21";

        [MenuItem("Dravio/Công cụ/Art/Preview Compact Sanctuary v21 (v20 copy only)")]
        static void PreviewCompactSanctuaryV21()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=CompactPreviewSceneV21)
            {
                Debug.LogWarning("[Dravio] Open a separate v20 scene copy at "+CompactPreviewSceneV21+". Canonical Origin is not modified.");
                return;
            }
            if(EditorUtility.DisplayDialog("Compact Sanctuary preview","Apply alternate compact dressing to the v20 preview scene only? The tropical v21 canonical world is not changed.","Preview","Cancel"))
                ApplyCompactSanctuaryV21(scene);
        }

        static bool CompactTileV21(Cap cap,List<SectFoot> feet,Vector2 centre,float angle,float halfX,float halfZ,SectMesh mesh)
        {
            var axis=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            var side=new Vector2(-axis.y,axis.x);
            var corners=new[]{centre-axis*halfX-side*halfZ,centre-axis*halfX+side*halfZ,
                centre+axis*halfX+side*halfZ,centre+axis*halfX-side*halfZ};
            var points=new List<Vector3>();
            if(!cap.Height(centre,out float ground))return false;
            foreach(var q in corners.Concat(new[]{centre}))
            {
                var p=new Vector3(q.x,0,q.y);
                if(feet.Any(f=>f.Contains(p,.18f))||InYardV19(p,.12f)||
                    !cap.Height(q,out float h)||Mathf.Abs(h-ground)>.18f)return false;
                points.Add(new Vector3(q.x,h+.035f,q.y));
            }
            int n=mesh.V.Count;
            for(int i=0;i<4;i++)mesh.Add(points[i]);
            mesh.Quad(n,n+1,n+2,n+3); // up-facing, no collider and no shadow caster
            return true;
        }

        static int CompactPaversV21(Transform meadow,Transform group,Cap cap,Material stone,List<string> created)
        {
            // Soft arc on the OUTSIDE of the gameplay court. Two rows of staggered tiles.
            // The existing plot and landmark footprints, pond and cliff are excluded per tile.
            var feet=SectMeadowFeet(meadow);
            foreach(var t in FindTopV19(meadow,PlanTreeV18))
                if(SectBounds(t,out var b,true))
                    feet.Add(new SectFoot(t,t.position,new Vector3(Mathf.Max(.5f,b.extents.x*.30f),0,Mathf.Max(.5f,b.extents.z*.30f))));
            var mesh=new SectMesh();int count=0;
            var c=DragonYardV18.center;
            // Upper courtyard arc then short wings towards the existing side clusters.
            // A continuous sweep is only drawn where the original plateau and footprints allow.
            for(int row=0;row<2;row++)
            {
                float rx=DragonYardV18.width*.5f+1.15f+row*.66f;
                float rz=DragonYardV18.height*.5f+1.15f+row*.66f;
                const int steps=55;
                for(int i=0;i<steps;i++)
                {
                    float a=Mathf.Lerp(-.16f,Mathf.PI+.16f,(i+.5f+(row==1?.23f:0))/steps);
                    var p=c+new Vector2(rx*Mathf.Cos(a),rz*Mathf.Sin(a));
                    float tangent=Mathf.Atan2(rz*Mathf.Cos(a),-rx*Mathf.Sin(a));
                    if(CompactTileV21(cap,feet,p,tangent,.27f,.29f,mesh))count++;
                }
            }
            // Small approach stones at the southern arch, without filling the central lawn.
            var arch=SectVisual(meadow,"LM_SunArchway");
            if(SectBounds(arch,out var ab,true))
            {
                var start=new Vector2(ab.center.x,ab.center.z);var toward=(c-start).normalized;
                for(int i=1;i<=7;i++)
                    if(CompactTileV21(cap,feet,start+toward*(i*.78f),Mathf.Atan2(toward.y,toward.x),.32f,.39f,mesh))count++;
            }
            if(count<20)return 0;
            var renderer=SectSave(group,"CompactCourtyardPavers_v21",mesh,stone,created);
            if(renderer==null)return 0;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            return count;
        }

        static bool CompactShrinkV21(Transform t,float factor)
        {
            if(t==null||!SectBounds(t,out var b,true))return false;
            // Avoid adjusting interaction-bearing/collision-bearing objects in this pass.
            if(t.GetComponentsInChildren<Collider>(true).Length!=0||
                t.GetComponentsInChildren<MonoBehaviour>(true).Length!=0)return false;
            var foot=new Vector3(b.center.x,b.min.y,b.center.z);
            PlanCarryV18(t,foot,foot,factor,true);
            if(SectBounds(t,out var after,true))
                SectMove(t,foot-new Vector3(after.center.x,after.min.y,after.center.z));
            return true;
        }

        static bool ApplyCompactSanctuaryV21(Scene scene)
        {
            if(!scene.IsValid()||!scene.isLoaded||scene.path!=CompactPreviewSceneV21||EditorApplication.isPlayingOrWillChangePlaymode||!SectCompoundScene.IsApplied(scene))return false;
            var meadow=SectCompoundScene.Root(scene,SectCompoundScene.Zones[0]);
            if(meadow==null||meadow.Find(PolishMarkerV20)==null||meadow.Find(CompactMarkerV21)!=null||meadow.Find("OriginTropicalReference_v21")!=null)return false;
            var ground=meadow.Find("Main_Plateau");
            var source=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_V3_WarmRock.mat");
            if(ground==null||ground.GetComponent<MeshFilter>()==null||source==null)return false;
            var cap=new Cap(ground);
            var created=new List<string>();
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Compact sanctuary v21");
            try
            {
                // Retain all functional locations and the iconic tree. Reduce only pure-art silhouettes.
                int scaled=0;
                var cherry=SectVisual(meadow,CherryIdV8);
                if(CompactShrinkV21(cherry,.88f))scaled++;
                foreach(var t in FindTopV19(meadow,PlanTreeV18))
                {
                    if(t==cherry||(cherry!=null&&(t.IsChildOf(cherry)||cherry.IsChildOf(t))))continue;
                    if(CompactShrinkV21(t,.86f))scaled++;
                }
                foreach(var id in new[]{"LM_SanctuaryCottage","LM_GreenhouseTower","SM_Prop_MarketStall","LM_SunArchway","LM_DragonNest"})
                    if(CompactShrinkV21(SectVisual(meadow,id),.88f))scaled++;
                var group=Group(meadow,CompactMarkerV21);
                var stone=FusionMatV14("V21_CompactSandstone",source,created,m=>
                    {ColorV4(m,"_BaseColor",Hex("#E4D4AD"));SetV4(m,"_MossCoverage",0);SetV4(m,"_Cull",0);});
                int tiles=CompactPaversV21(meadow,group,cap,stone,created);
                if(tiles==0)throw new InvalidOperationException("Not enough clear courtyard tiles; keep the previous layout.");
                // Replace old path renderers only after the new geometry is ready.
                var names=new[]{"PrimaryCourtyardRoad","SecondaryFootpaths","OpenDragonCourtBorder","ClosedSteppingStoneNetwork","SunArch_SteppingStones"};
                foreach(var t in FindTopV19(meadow,t=>Array.IndexOf(names,t.name)>=0))
                    if(!t.IsChildOf(group))HideAllV19(t);
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
                Debug.Log("[Dravio v21] Compact sanctuary: "+scaled+" pure-art models reduced; "+tiles+" courtyard tiles; plot anchors and navigation unchanged.");
                return true;
            }
            catch(Exception ex)
            {
                Undo.RevertAllDownToGroup(undo);
                foreach(string path in created)AssetDatabase.DeleteAsset(path);
                Debug.LogWarning("[Dravio v21] Previous island retained: "+ex.Message);
                return false;
            }
        }
    }
}
