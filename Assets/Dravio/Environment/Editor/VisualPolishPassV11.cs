using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Dravio.EnvironmentArt.EditorTools
{
    public static partial class TerrainBeautyPass
    {
        const string PolishMarkerV11="VisualPolish_v11";

        static bool BindCherryLodsV11(Transform meadow)
        {
            bool changed=false;
            var glb=meadow.Find(CherryMarkerV8+"/"+CherryIdV8+"_GLB");
            var trees=meadow.Cast<Transform>().Where(t=>t.name==CherryIdV8 || t.name.StartsWith(CherryIdV8+" (",StringComparison.Ordinal)).ToList();
            if(glb!=null)trees.Add(glb);
            foreach(var tree in trees)
            {
                bool retired=glb!=null && tree!=glb && Vector3.Distance(tree.position,glb.position)<5f;
                foreach(var group in tree.GetComponentsInChildren<LODGroup>(true))
                {
                    var lods=group.GetLODs();
                    if(lods.Length==0)continue;
                    var source=lods[0].renderers.Where(r=>r!=null && r.sharedMaterials.Length>0 && r.sharedMaterials.All(m=>m!=null)).ToArray();
                    if(source.Length==0)continue;
                    bool ambiguous=false;
                    for(int i=1;i<lods.Length;i++)
                    for(int k=0;k<lods[i].renderers.Length;k++)
                    {
                        var rr=lods[i].renderers[k];if(rr==null)continue;
                        var before=rr.sharedMaterials;
                        var reference=source.Length==lods[i].renderers.Length?source[k].sharedMaterials:
                            source.Length==1?source[0].sharedMaterials:null;
                        if(reference==null){ambiguous=true;continue;}
                        Material[] mats=null;
                        if(reference.Length==before.Length)mats=reference;
                        else if(reference.Distinct().Count()==1)mats=Enumerable.Repeat(reference[0],before.Length).ToArray();
                        if(mats==null){ambiguous=true;continue;}
                        if(!before.SequenceEqual(mats)){AssignV4(rr,mats);changed=true;}
                    }
                    // Retired FBX must not be reactivated by Unity's LOD switching.
                    // If source slots are ambiguous, show LOD0 only instead of painting the trunk pink.
                    if(retired || ambiguous)
                    {
                        if(group.enabled){Undo.RecordObject(group,"Retire incorrect cherry LOD");group.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(group);changed=true;}
                        var keep=new HashSet<Renderer>(source);
                        foreach(var rr in lods.SelectMany(l=>l.renderers).Where(r=>r!=null).Distinct())
                        {
                            bool on=!retired && keep.Contains(rr);
                            if(rr.enabled==on)continue;
                            if(on)ShowV4(rr);else HideArt(rr);
                            if(PrefabUtility.IsPartOfPrefabInstance(rr))PrefabUtility.RecordPrefabInstancePropertyModifications(rr);
                            changed=true;
                        }
                    }
                }
                if(retired)foreach(var rr in tree.GetComponentsInChildren<Renderer>(true))
                    if(rr.enabled){HideArt(rr);changed=true;}
            }
            return changed;
        }

        static Material RockV11(string name,Material source,string tint,string moss)
        {
            var m=CopyV4(name,source);
            ColorV4(m,"_BaseColor",Hex(tint));ColorV4(m,"_TopColor",Hex(moss));
            SetV4(m,"_Cull",0);SetV4(m,"_RimStrength",.02f);EditorUtility.SetDirty(m);return m;
        }

        // Actual pond water bounds, not the meadow cap or an arbitrary Y offset.
        static bool LotusV11(Scene scene,Transform meadow,Transform parent,GameObject cliff,Material rock)
        {
            var basin=meadow.Find("Landmarks/LM_LotusPond/WaterBasin");
            var prior=meadow.Find(CloseupMarkerV8+"/LotusContinuousFlow_v10");
            if(basin==null || prior==null)return false;
            var rr=prior.GetComponent<MeshRenderer>();var mf=prior.GetComponent<MeshFilter>();
            if(rr==null || mf==null || mf.sharedMesh==null || rr.sharedMaterial==null)return false;
            var pool=basin.GetComponentInChildren<Renderer>(true);if(pool==null)return false;
            var waterBounds=pool.bounds;var old=mf.sharedMesh.vertices;
            const int cols=8,rows=28,stride=cols+1;
            if(old.Length!=(rows+1)*stride)return false;
            var outer=prior.TransformPoint(old[6*stride+cols/2]);
            var dir=Vector3.ProjectOnPlane(outer-waterBounds.center,Vector3.up).normalized;
            if(dir.sqrMagnitude<.001f)return false;
            var lateral=Vector3.Cross(Vector3.up,dir);
            // Ellipse support point of the authored pond basin; keep the first row inside its water.
            float ex=Mathf.Max(.1f,waterBounds.extents.x),ez=Mathf.Max(.1f,waterBounds.extents.z);
            float reach=1f/Mathf.Sqrt(dir.x*dir.x/(ex*ex)+dir.z*dir.z/(ez*ez));
            var start=waterBounds.center+dir*Mathf.Max(.1f,reach-.40f);
            start.y=waterBounds.max.y-.035f;
            outer.y=Mathf.Min(start.y-.10f,outer.y-.12f);
            var cap=new Cap(meadow.Find("Main_Plateau"));
            float width=Mathf.Clamp(Vector3.Distance(prior.TransformPoint(old[0]),prior.TransformPoint(old[cols])),.55f,2.1f);
            var end=prior.TransformPoint(old[rows*stride+cols/2]);end.y=Mathf.Min(end.y,outer.y-1f);
            var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            for(int row=0;row<=rows;row++)
            {
                float f=row/(float)rows;Vector3 p;
                if(f<=.32f)
                {
                    float u=f/.32f;p=Vector3.Lerp(start,outer,u);
                    // A shallow spillway follows the ground wherever it crosses the narrow bank.
                    if(u>.12f && u<.92f && cap.Height(new Vector2(p.x,p.z),out float h))
                        p.y=Mathf.Max(p.y,h+.025f);
                    p.y=Mathf.Min(p.y,start.y+.04f);
                }
                else{float u=(f-.32f)/.68f;p=Vector3.Lerp(outer,end,u);}
                float w=width*Mathf.Lerp(.78f,1f,Mathf.Sin(f*Mathf.PI));
                for(int col=0;col<=cols;col++)
                {
                    var q=p+lateral*((col/(float)cols-.5f)*w);
                    v.Add(parent.InverseTransformPoint(q));uv.Add(new Vector2(col/(float)cols,1-f));
                    if(row>0 && col>0){int d=row*stride+col,c=d-1,a=c-stride,b=d-stride;tri.AddRange(new[]{a,c,b,b,c,d});}
                }
            }
            var flow=SaveVisualMesh(parent,"LotusShoreFlow_v11",v,uv,tri,rr.sharedMaterial);
            flow.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;flow.receiveShadows=false;
            HideArt(rr);
            var mouth=Vector3.Lerp(start,outer,.77f);
            for(int i=-1;i<=1;i+=2)
            {
                var p=mouth+lateral*i*(width*.53f+.32f);
                if(cap.Height(new Vector2(p.x,p.z),out float h))p.y=h;
                else p.y=outer.y-.22f;
                PlaceRockV4(scene,cliff,parent,p-Vector3.up*.16f,new Vector3(.95f,.70f,1.1f),i*24f,rock,false);
            }
            return true;
        }

        static bool MeadowCliffsV11(Scene scene,Transform meadow,Transform group,GameObject cliff,Material rock)
        {
            var main=new Cap(meadow.Find("Main_Plateau"));
            var rim=CapOutlineV5(main);var center=rim.Aggregate(Vector3.zero,(sum,p)=>sum+p)/rim.Count;
            var forward=DioramaCameraMath.PoseOf(DioramaAnchor.Meadow).Forward;
            var front=new Vector3(-forward.X,0,-forward.Z).normalized;
            var old=meadow.Find(Marker);
            if(old==null)return false;
            // Refit the front modules to overlap, retaining their top contact and their textures.
            foreach(Transform t in old)
            {
                if(!t.name.StartsWith(Models[1],StringComparison.Ordinal))continue;
                var b=BoundsOf(t.gameObject);
                var dir=Vector3.ProjectOnPlane(b.center-center,Vector3.up).normalized;
                if(Vector3.Dot(dir,front)<.08f)continue;
                Undo.RecordObject(t,"Close meadow cliff joints");
                t.localScale=Vector3.Scale(t.localScale,new Vector3(1.22f,1.08f,1.20f));
                var after=BoundsOf(t.gameObject);
                t.position+=new Vector3(b.center.x-after.center.x,b.max.y-after.max.y,b.center.z-after.center.z)+dir*.10f;
                if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
            // A second low layer only where the front terrain is exposed, beneath existing modules.
            for(int i=0;i<rim.Count;i+=2)
            {
                var a=rim[i];var b=rim[(i+2)%rim.Count];var mid=rim[(i+1)%rim.Count];
                var p=(a+mid*2+b)/4;
                var dir=Vector3.ProjectOnPlane(p-center,Vector3.up).normalized;
                if(Vector3.Dot(dir,front)<.30f)continue;
                float width=(Vector3.Distance(a,mid)+Vector3.Distance(mid,b))*1.30f;
                PlaceRockV4(scene,cliff,group,p+dir*.25f-Vector3.up*.40f,new Vector3(width,Mathf.Clamp(p.y-main.Bounds.min.y,3.5f,8f),3.1f),
                    Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg,rock,true);
            }
            // Side faces only: the top grass and its texture stay untouched.
            TextureRockSidesV5(main,rock);
            foreach(Transform t in meadow)
                if(t.name.StartsWith("PLOT_M",StringComparison.Ordinal) && t.name.EndsWith("_Support",StringComparison.Ordinal) && t.GetComponent<MeshFilter>()!=null)
                    TextureRockSidesV5(new Cap(t),rock);
            return true;
        }

        static bool RuinRingV11(Scene scene,Transform ruins,Transform group,GameObject cliff,Material source)
        {
            var cap=new Cap(ruins.Find("Ruined_Plateau"));
            var core=ruins.Find(SeamMarker+"/V5_Closed_Ruined_Plateau");
            if(core==null)return false;
            var renderer=core.GetComponent<MeshRenderer>();if(renderer==null || renderer.sharedMaterials.Length<2)return false;
            var slate=RockV11("RuinRing_v11",source,"#47545C","#3F5249");
            var mats=renderer.sharedMaterials;
            var baseStone=RockV11("RuinBody_v11",mats[1],"#47545C","#3F5249");
            mats[1]=baseStone;AssignV4(renderer,mats);
            var rim=CapOutlineV5(cap);var center=rim.Aggregate(Vector3.zero,(a,b)=>a+b)/rim.Count;
            var old=ruins.Find(ScenicMarkerV9);
            if(old!=null)foreach(Transform t in old)
                if(t.name.StartsWith(Models[1],StringComparison.Ordinal))
                    foreach(var r in t.GetComponentsInChildren<Renderer>(true))HideArt(r);
            // Closed continuous visual band backing (no collider), under the cap and inset at the bottom.
            BuildShell(cap,group,baseStone,Mathf.Min(2.6f,renderer.bounds.size.y*.40f),false);
            for(int i=0;i<rim.Count;i+=2)
            {
                var a=rim[i];var mid=rim[(i+1)%rim.Count];var b=rim[(i+2)%rim.Count];
                var p=(a+mid*2+b)/4;var outward=Vector3.ProjectOnPlane(p-center,Vector3.up).normalized;
                float width=(Vector3.Distance(a,mid)+Vector3.Distance(mid,b))*1.30f;
                PlaceRockV4(scene,cliff,group,p-outward*.55f-Vector3.up*.24f,new Vector3(width,2.4f,2.7f),Mathf.Atan2(outward.x,outward.z)*Mathf.Rad2Deg,slate,true);
            }
            var shader=Shader.Find("Dravio/Diorama/Stylized Cloud");
            if(shader!=null)
            {
                string path=Folder+"/M_RuinsMist_v11.mat";
                var mist=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(mist==null){mist=new Material(shader);AssetDatabase.CreateAsset(mist,path);}
                mist.SetColor("_BaseColor",Hex("#D3DEE5"));mist.SetColor("_ShadowColor",Hex("#8C9BA9"));
                mist.SetFloat("_Opacity",.18f);mist.SetFloat("_Drift",.06f);EditorUtility.SetDirty(mist);
                for(int i=0;i<rim.Count;i+=4)
                {
                    var p=rim[i];var d=Vector3.ProjectOnPlane(p-center,Vector3.up).normalized;
                    var side=Vector3.Cross(Vector3.up,d);p-=d*.55f;p.y=renderer.bounds.min.y+1.3f;
                    var verts=new List<Vector3>{group.InverseTransformPoint(p-side*5-Vector3.up),group.InverseTransformPoint(p+side*5-Vector3.up),
                        group.InverseTransformPoint(p-side*5+Vector3.up),group.InverseTransformPoint(p+side*5+Vector3.up)};
                    var fog=SaveVisualMesh(group,"RuinsMist_"+i,verts,new List<Vector2>{Vector2.zero,Vector2.right,Vector2.up,Vector2.one},new List<int>{0,2,1,1,2,3},mist);
                    fog.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;fog.receiveShadows=false;
                }
            }
            return true;
        }

        static bool AbyssV11(Scene scene,Transform ocean,Transform group,Material source)
        {
            var t=ocean.Find("Crystal_Abyss");if(t==null)return false;
            var cap=new Cap(t);var shader=Shader.Find("Dravio/Diorama/SG_Dravio_StylizedWater");if(shader==null)return false;
            var rock=RockV11("AbyssRock_v11",source,"#0F2342","#193953");
            var water=MaterialFor("AbyssWater_v11",shader,Texture2D.whiteTexture,Hex("#0F2342"),Hex("#0F2342"));
            SetV4(water,"_AbyssTone",1);SetV4(water,"_RimStrength",.01f);
            var mats=cap.Renderer.sharedMaterials;if(mats.Length==0)return false;
            mats[0]=water;if(mats.Length>1)mats[1]=rock;AssignV4(cap.Renderer,mats);
            TextureRockSidesV5(cap,rock);
            // Only the third terrace's rock modules, never the upper reef or coastal pools.
            float y=cap.Vertices[cap.Triangles[0]].y;
            foreach(var parent in new[]{ocean.Find(Marker),ocean.Find(ScenicMarkerV9),ocean.Find(ArtMarker)})
            {
                if(parent==null)continue;
                foreach(Transform child in parent)
                {
                    if(!child.name.StartsWith(Models[1],StringComparison.Ordinal) && child.name!="V3_Shell_Crystal_Abyss")continue;
                    var b=BoundsOf(child.gameObject);
                    if(Mathf.Abs(b.max.y-y)>2.2f)continue;
                    foreach(var rr in child.GetComponentsInChildren<MeshRenderer>(true))
                        AssignV4(rr,Enumerable.Repeat(rock,rr.sharedMaterials.Length).ToArray());
                }
            }
            const string id="SM_GlowMushroom_Cluster";
            var shrine=ocean.Find("LM_CrystalShrine");var model=AssetDatabase.LoadAssetAtPath<GameObject>(DioramaAssetManifest.NormalizedFolder+"/"+id+".prefab");
            var material=AssetDatabase.LoadAssetAtPath<Material>(DioramaAssetManifest.ImportRoot+"/02_Zone2_AquaticAbyss/"+id+".mat");
            if(shrine==null || model==null || material==null)return false;
            var glow=CopyV4("AbyssMushroom_v11",material);
            if(glow.HasProperty("_EmissionMap") && glow.HasProperty("_BaseMap"))glow.SetTexture("_EmissionMap",glow.GetTexture("_BaseMap"));
            ColorV4(glow,"_EmissionColor",new Color(.22f,.78f,1.1f,1));glow.EnableKeyword("_EMISSION");EditorUtility.SetDirty(glow);
            var holder=group.Find("V11_AbyssMushrooms")??Group(group,"V11_AbyssMushrooms");
            var bnd=BoundsOf(shrine.gameObject);var used=ocean.Cast<Transform>().Where(x=>x.name.StartsWith(id,StringComparison.Ordinal)).Select(x=>x.position).ToList();
            var plots=ocean.Find("HabitatPlots_PREVIEW_ONLY");
            var protect=new List<Bounds>{bnd};
            if(plots!=null)foreach(Transform p in plots)if(p.GetComponentsInChildren<MeshRenderer>(true).Length>0)protect.Add(BoundsOf(p.gameObject));
            int count=0;
            for(int i=0;i<48 && count<3;i++)
            {
                float angle=i*2.399963f,rad=2.2f+(i%4)*.65f;
                var p=bnd.center+new Vector3(Mathf.Cos(angle)*rad,0,Mathf.Sin(angle)*rad);
                if(!cap.Height(new Vector2(p.x,p.z),out float h))continue;
                p.y=h+.04f;
                if(protect.Any(b=>p.x>b.min.x-.65f && p.x<b.max.x+.65f && p.z>b.min.z-.65f && p.z<b.max.z+.65f) ||
                    used.Any(q=>Vector3.ProjectOnPlane(q-p,Vector3.up).magnitude<1.7f))continue;
                PlaceRockV4(scene,model,holder,p,new Vector3(1.4f,1.15f+.2f*count,1.4f),i*137.5f,glow,false);
                used.Add(p);count++;
            }
            Debug.Log($"[Dravio v11] Abyss: {count}/3 additional glowing mushrooms.");
            if(count<2)Debug.LogWarning("[Dravio v11] Limited free space around Crystal Shrine; review mushroom placement.");
            return true;
        }

        static bool PavilionV11(Transform meadow)
        {
            var t=meadow.Find("SM_Prop_PondPierPavilion");var basin=meadow.Find("Landmarks/LM_LotusPond/WaterBasin");
            if(t==null || basin==null)return false;
            var rr=basin.GetComponentInChildren<Renderer>(true);if(rr==null)return false;
            var before=BoundsOf(t.gameObject);
            Undo.RecordObject(t,"Enlarge pond pavilion");t.localScale*=1.35f;
            var after=BoundsOf(t.gameObject);var dir=Vector3.ProjectOnPlane(rr.bounds.center-before.center,Vector3.up).normalized;
            t.position+=new Vector3(before.center.x-after.center.x,before.min.y-after.min.y,before.center.z-after.center.z)+dir*.18f;
            if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            return true;
        }

        static bool ApplyVisualPolishV11(Scene scene,Transform meadow,Transform ocean,Transform ruins)
        {
            bool changed=BindCherryLodsV11(meadow);
            var cliff=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+Models[1]+".obj");
            var source=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_V4_CliffSculpted.mat");
            if(cliff==null || source==null)return changed;
            // Individual markers make successful migrations idempotent and missing anchors retryable.
            bool Run(Transform root,string id,Func<Transform,bool> step)
            {
                var holder=root.Find(PolishMarkerV11);
                if(holder!=null && holder.Find(id)!=null)return false;
                Undo.IncrementCurrentGroup();int childUndo=Undo.GetCurrentGroup();
                try
                {
                    if(holder==null)holder=Group(root,PolishMarkerV11);
                    var g=Group(holder,id);
                    if(!step(g)){Undo.RevertAllDownToGroup(childUndo);return false;}
                    Undo.CollapseUndoOperations(childUndo);return true;
                }
                catch(Exception e){Undo.RevertAllDownToGroup(childUndo);Debug.LogWarning("[Dravio v11] "+id+": "+e.Message);return false;}
            }
            // Avoid cloning/writing materials at all if both migrations already ran.
            changed=Run(meadow,"Lotus",g=>LotusV11(scene,meadow,g,cliff,TwoSidedCliffV8(source)))||changed;
            changed=Run(meadow,"MeadowCliffs",g=>MeadowCliffsV11(scene,meadow,g,cliff,TwoSidedCliffV8(source)))||changed;
            changed=Run(ruins,"RuinsRing",g=>RuinRingV11(scene,ruins,g,cliff,source))||changed;
            changed=Run(ocean,"Abyss",g=>AbyssV11(scene,ocean,g,source))||changed;
            changed=Run(meadow,"Pavilion",g=>PavilionV11(meadow))||changed;
            if(changed)Debug.Log("[Dravio v11] Visual polish applied; inspect per-section markers and close-up views.");
            return changed;
        }
    }
}
