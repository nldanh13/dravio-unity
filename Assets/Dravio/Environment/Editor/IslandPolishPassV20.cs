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
    /// 3. Waterfalls (lotus spillway and the aquatic cascades) were single flat ribbons: rebuild each as two curved layers
    ///    (an outer sheet that bulges away from the cliff and a narrower core with offset streaks) and, where a fall lands on
    ///    a terrace, a foam ring with low splash cards at its foot.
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
            int falls=0;
            try{falls=FallVolumeV20(scene,new[]{meadow,ocean},created);}
            catch(Exception ex){Debug.LogWarning("[Dravio v20] Waterfalls kept flat: "+ex.Message);}
            Group(meadow,PolishMarkerV20);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Dravio v20] Island polish: sand-terrace steps {(stairs?"rebuilt 3.2 m wide":"kept")}, {corals} coral clusters sunk, {falls} waterfalls given volume.");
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
    
        const int FallRowsV20=24,FallColsV20=6;

        /// <summary>Every enabled v12/v14 water ribbon (SectWaterMesh: 25 rows x 7 columns per strip) gets volume.</summary>
        static int FallVolumeV20(Scene scene,Transform[] zones,List<string> created)
        {
            int stride=(FallRowsV20+1)*(FallColsV20+1),count=0;
            var landing=new List<Cap>();
            foreach(var zone in zones)foreach(var n in new[]{"Main_Plateau","Coastal_Terrace","Reef_Terrace","Crystal_Abyss"})
            {var t=zone.Find(n);if(t!=null && t.GetComponent<MeshFilter>()!=null)landing.Add(new Cap(t));}
            foreach(var zone in zones)
            foreach(var r in zone.GetComponentsInChildren<MeshRenderer>(true).ToArray())
            {
                if(!r.enabled || !r.gameObject.activeInHierarchy || r.sharedMaterial==null || r.sharedMaterial.shader==null ||
                   r.sharedMaterial.shader.name.IndexOf("Waterfall",StringComparison.OrdinalIgnoreCase)<0)continue;
                var f=r.GetComponent<MeshFilter>();var mesh=f!=null?f.sharedMesh:null;
                if(mesh==null || !mesh.isReadable || !mesh.name.StartsWith("SectV12_",StringComparison.Ordinal) ||
                   mesh.vertexCount==0 || mesh.vertexCount%stride!=0)continue;
                var world=mesh.vertices.Select(v=>f.transform.TransformPoint(v)).ToArray();
                var uv=mesh.uv;
                var body=new SectMesh();var foam=new SectMesh();
                for(int s0=0;s0<world.Length;s0+=stride)
                {
                    Vector3 At(int row,int col)=>world[s0+row*(FallColsV20+1)+col];
                    var flow=Vector3.ProjectOnPlane(At(FallRowsV20,FallColsV20/2)-At(0,FallColsV20/2),Vector3.up);
                    if(flow.sqrMagnitude<.0001f)continue;flow.Normalize();
                    // Outer sheet bulges away from the cliff; the core is narrower, bulges further and its streaks are offset.
                    FallLayerV20(body,At,uv,s0,flow,1f,.22f,0f);
                    FallLayerV20(body,At,uv,s0,flow,.62f,.38f,.37f);
                    var foot=At(FallRowsV20,FallColsV20/2);
                    float width=(At(FallRowsV20,FallColsV20)-At(FallRowsV20,0)).magnitude;
                    bool lands=landing.Any(c=>c.Height(new Vector2(foot.x,foot.z),out float h) && Mathf.Abs(h-foot.y)<.7f);
                    if(lands)FallFoamV20(foam,foot,flow,width);
                }
                var parent=r.transform.parent;
                var made=SectSave(parent,r.name+"_VolumeV20",body,r.sharedMaterial,created);
                if(made==null)continue;
                made.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;made.receiveShadows=false;
                if(foam.V.Count>0)
                {
                    var white=SectMaterial("FallFoamV20",r.sharedMaterial,created);
                    ColorV4(white,"_BaseColor",new Color(.93f,.98f,1f,.5f));SetV4(white,"_Speed",.3f);SetV4(white,"_Ribbon",0);EditorUtility.SetDirty(white);
                    var fr=SectSave(parent,r.name+"_FoamV20",foam,white,created);
                    if(fr!=null){fr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;fr.receiveShadows=false;}
                }
                HideArt(r);count++;
            }
            return count;
        }

        static void FallLayerV20(SectMesh mesh,Func<int,int,Vector3> at,Vector2[] uv,int s0,Vector3 flow,float narrow,float bulge,float shift)
        {
            int offset=mesh.V.Count;
            for(int row=0;row<=FallRowsV20;row++)
            {
                float f=row/(float)FallRowsV20;
                var left=at(row,0);var right=at(row,FallColsV20);var mid=(left+right)*.5f;
                float width=(right-left).magnitude;
                // 0 on the lip (where the water still runs over the ground), 1 once it falls.
                float fall=Mathf.SmoothStep(0f,1f,(f-.22f)/.16f);
                for(int col=0;col<=FallColsV20;col++)
                {
                    float u=col/(float)FallColsV20;
                    var p=Vector3.LerpUnclamped(mid,at(row,col),narrow);
                    float arc=Mathf.Sin(u*Mathf.PI);
                    p+=flow*(bulge*width*arc*fall)+Vector3.up*((.04f*arc+(shift>0f?.012f:0f))*(1-fall));
                    int v=mesh.Add(p);
                    var src=uv!=null && uv.Length>s0+row*(FallColsV20+1)+col?uv[s0+row*(FallColsV20+1)+col]:new Vector2(u,1-f);
                    mesh.UV[v]=new Vector2(src.x+shift,src.y);
                    if(row>0 && col>0){int d=offset+row*(FallColsV20+1)+col;mesh.Quad(d-FallColsV20-2,d-1,d,d-FallColsV20-1);}
                }
            }
        }

        /// <summary>A soft foam ring on the landing water and three low crossed splash cards.</summary>
        static void FallFoamV20(SectMesh mesh,Vector3 foot,Vector3 flow,float width)
        {
            const int n=14;float inner=width*.18f,outer=width*.78f;int k=mesh.V.Count;
            var centre=foot+flow*(width*.25f)+Vector3.up*.04f;
            for(int i=0;i<n;i++)
            {
                float a=i*Mathf.PI*2/n;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                float wobble=1f+.12f*Mathf.Sin(i*2.7f);
                int p=mesh.Add(centre+d*inner);mesh.UV[p]=new Vector2(i/(float)n,0);
                int q=mesh.Add(centre+d*outer*wobble);mesh.UV[q]=new Vector2(i/(float)n,1);
            }
            for(int i=0;i<n;i++){int j=(i+1)%n;mesh.Quad(k+2*i,k+2*i+1,k+2*j+1,k+2*j);}
            var side=Vector3.Cross(Vector3.up,flow);
            for(int c=0;c<3;c++)
            {
                var axis=Quaternion.Euler(0,c*60f,0)*side;float half=width*.42f,height=width*.38f;
                int a=mesh.Add(centre-axis*half),b=mesh.Add(centre+axis*half),e=mesh.Add(centre+axis*half*.7f+Vector3.up*height),g=mesh.Add(centre-axis*half*.7f+Vector3.up*height);
                mesh.UV[a]=Vector2.zero;mesh.UV[b]=Vector2.right;mesh.UV[e]=Vector2.one;mesh.UV[g]=Vector2.up;mesh.Quad(a,b,e,g);
            }
        }
    }
}
