using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio.EnvironmentArt.EditorTools
{
    public static partial class TerrainBeautyPass
    {
        static float SurfaceTopV14(Cap cap)=>cap.Triangles.Max(i=>cap.Vertices[i].y);
        static Vector3 FlatV14(Vector3 v)=>Vector3.ProjectOnPlane(v,Vector3.up);
        static void RetireV14(Transform t)
        {
            if(t==null)return;
            foreach(var r in t.GetComponentsInChildren<Renderer>(true))
            {
                HideArt(r);
                if(PrefabUtility.IsPartOfPrefabInstance(r))PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
        }

        static Material FusionMatV14(string name,Material source,List<string> created,Action<Material> setup)
        {
            string path=Folder+"/M_V14_"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m!=null)return m;
            m=new Material(source){name="M_V14_"+name};
            setup(m);AssetDatabase.CreateAsset(m,path);created.Add(path);
            return m;
        }

        // A sloped, closed shoulder, overlapping both caps. Unlike the v12 neck,
        // its crown follows the two landing elevations instead of lying entirely below the lower tier.
        static void ShoulderV14(SectMesh data,Cap a,Cap b,float width,float depth)
        {
            var dir=FlatV14(b.Bounds.center-a.Bounds.center).normalized;
            if(dir.sqrMagnitude<.001f)return;
            var side=Vector3.Cross(Vector3.up,dir);
            var p=SectEdge(a,dir);var q=SectEdge(b,-dir);
            float pa=p.y,pb=q.y;
            p-=dir*Mathf.Min(3.8f,FlatV14(p-a.Bounds.center).magnitude*.48f);
            q+=dir*Mathf.Min(3.8f,FlatV14(q-b.Bounds.center).magnitude*.48f);
            // Always embed one end into each body, even when their plan-view footprints overlap.
            if(Vector3.Dot(q-p,dir)<3f)
            {
                var mid=(p+q)*.5f;
                p=mid-dir*2.2f;q=mid+dir*2.2f;
            }
            const int rows=10,n=8;int offset=data.V.Count;
            for(int i=0;i<rows;i++)
            {
                float t=i/(float)(rows-1);
                var c=Vector3.Lerp(p,q,t);
                float crown=Mathf.Lerp(pa,pb,t)-.55f-.34f*Mathf.Sin(t*Mathf.PI);
                // Never project above a terrain cap at the junction.
                if(a.Height(new Vector2(c.x,c.z),out float ah))crown=Mathf.Min(crown,ah-.24f);
                if(b.Height(new Vector2(c.x,c.z),out float bh))crown=Mathf.Min(crown,bh-.24f);
                c.y=crown;
                float r=width*.5f*(.88f+.12f*Mathf.Sin(t*Mathf.PI));
                float bottom=Mathf.Min(crown-depth,Mathf.Min(pa,pb)-3.4f);
                data.Add(c-side*r*.65f);data.Add(c+side*r*.65f);
                data.Add(c+side*r-Vector3.up*.9f);data.Add(c+side*r-Vector3.up*2.1f);
                data.Add(new Vector3(c.x,c.y,c.z)+side*r*.52f+Vector3.up*(bottom-c.y));
                data.Add(new Vector3(c.x,c.y,c.z)-side*r*.52f+Vector3.up*(bottom-c.y));
                data.Add(c-side*r-Vector3.up*2.1f);data.Add(c-side*r-Vector3.up*.9f);
                if(i>0)for(int j=0;j<n;j++){int k=(j+1)%n,u=offset+(i-1)*n,v=offset+i*n;data.Quad(u+j,v+j,v+k,u+k);}
            }
            for(int j=1;j<n-1;j++)
            {
                data.I.AddRange(new[]{offset,offset+j,offset+j+1});
                int end=offset+(rows-1)*n;data.I.AddRange(new[]{end,end+j+1,end+j});
            }
        }

        static int GroundPlotsV14(Transform meadow,Cap main,Transform group,Material rock,List<string> created)
        {
            int count=0;var shell=new SectMesh();var joints=new SectMesh();
            SectSkirt(shell,main,Mathf.Min(10,main.Bounds.size.y),.12f);
            foreach(var slot in DioramaPresentationConfig.Plots.Where(x=>x.Zone==1))
            {
                var plot=meadow.Find("HabitatPlots_PREVIEW_ONLY/"+slot.Id);
                var support=meadow.Find(slot.Id+"_Support");
                if(plot==null || support==null)throw new InvalidDataException("Missing "+slot.Id);
                var cap=new Cap(support);
                var center=cap.Bounds.center;
                var inward=FlatV14(main.Bounds.center-center).normalized;
                float h=float.NegativeInfinity;
                // Some supports deliberately overhang the main cap. Sample towards the
                // courtyard, then extend a shoulder rather than moving the gameplay footprint sideways.
                for(float d=0;d<=8;d+=.25f)
                {
                    var p=center+inward*d;
                    if(main.Height(new Vector2(p.x,p.z),out h))break;
                }
                if(float.IsNegativeInfinity(h))throw new InvalidDataException("No ground beside "+slot.Id);
                float top=SurfaceTopV14(cap);
                float down=Mathf.Min(0,h+.16f-top);
                if(down<-.08f)
                {
                    var named=meadow.GetComponentsInChildren<Transform>(true).Where(t=>t!=plot && !t.IsChildOf(plot) &&
                        t.name.IndexOf(slot.Id,StringComparison.Ordinal)>=0).ToArray();
                    var set=new HashSet<Transform>(named);
                    foreach(var t in named)
                    {
                        bool nested=false;
                        for(var p=t.parent;p!=null && p!=meadow;p=p.parent)if(set.Contains(p)){nested=true;break;}
                        if(!nested)SectMove(t,Vector3.up*down);
                    }
                    SectMove(plot,Vector3.up*down);
                    cap=new Cap(support);count++;
                }
                // v18 hides meadow supports that sit flat on the main plateau: no skirt or shoulder for them.
                if(cap.Renderer==null || !cap.Renderer.enabled)continue;
                SectSideMaterial(cap,rock);
                SectSkirt(shell,cap,2.05f,.07f);
                // Even supports whose top is already low need a visibly rooted base.
                if(FlatV14(cap.Bounds.center-main.Bounds.center).magnitude>2f)
                    ShoulderV14(joints,main,cap,Mathf.Min(5.7f,cap.Bounds.size.x*.86f),3.4f);
            }
            if(SectSave(group,"CourtyardCliff",shell,rock,created)==null)
                throw new InvalidDataException("No courtyard skirt");
            SectSave(group,"GroundedPlotShoulders",joints,rock,created);
            RetireV14(meadow.Find(SectCompoundScene.Marker+"/ContinuousCourtyardCliff"));
            return count;
        }

        static void AquaticV14(Transform ocean,Transform group,Cap main,Cap[] caps,Material warm,Material cold,List<string> created)
        {
            var shoulders=new SectMesh();
            ShoulderV14(shoulders,main,caps[0],13.5f,5.8f);
            ShoulderV14(shoulders,caps[0],caps[1],12f,5.2f);
            var deep=new SectMesh();
            ShoulderV14(deep,caps[1],caps[2],10.5f,5.8f);
            SectSkirt(deep,caps[2],4.4f,.13f);
            if(SectSave(group,"CoastalShoulders",shoulders,warm,created)==null ||
                SectSave(group,"AbyssShoulder",deep,cold,created)==null)
                throw new InvalidDataException("Missing aquatic shoulder mesh");
            RetireV14(ocean.Find(SectCompoundScene.Marker+"/CoastalMountainSpine"));
            RetireV14(ocean.Find(SectCompoundScene.Marker+"/AbyssMountainSpine"));
            // Legacy beige ellipsoid shoulders from the greybox are no longer needed.
            // Do not touch other rocks, the crystal shrine, water, plots or their colliders.
            foreach(var t in ocean.Cast<Transform>().Where(t=>t.name=="TerraceBedrock").ToArray())RetireV14(t);
            var abyss=caps[2];SectSideMaterial(abyss,cold);
            float y=SurfaceTopV14(abyss);
            foreach(var r in ocean.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(!r.enabled || r.transform.IsChildOf(group) || r==abyss.Renderer)continue;
                var b=r.bounds;var mats=r.sharedMaterials;
                if(mats.Length==0)continue;
                bool named=r.transform.GetComponentsInParent<Transform>(true).Any(t=>t.name.StartsWith(Models[1],StringComparison.Ordinal))
                    || r.name=="V3_Shell_Crystal_Abyss";
                if(!named || Mathf.Abs(b.max.y-y)>2.4f ||
                    !abyss.Bounds.Intersects(new Bounds(b.center,new Vector3(b.size.x+2,b.size.y+5,b.size.z+2))))continue;
                AssignV4(r,mats.Select(m=>m!=null && m.shader.name.Contains("StylizedSurface")?cold:m).ToArray());
            }
        }

        static void RuinsV14(Scene scene,Transform ruins,Transform meadow,Transform group,Cap main,Material slate,
            Material mistSource,List<string> created)
        {
            var before=new Cap(ruins.Find("Ruined_Plateau"));
            var dir=FlatV14(main.Bounds.center-before.Bounds.center).normalized;
            // Pull the whole region (including gates, collision and props) into the main foothill.
            // Retain its approved Y=-4.5 elevation and landmark sizes.
            float gap=Vector3.Dot(SectEdge(main,-dir)-SectEdge(before,dir),dir);
            float travel=Mathf.Clamp(4.8f+Mathf.Max(0,gap)*.20f,4.8f,7.2f);
            SectMove(ruins,dir*travel);
            var cap=new Cap(ruins.Find("Ruined_Plateau"));
            var mesh=new SectMesh();ShoulderV14(mesh,main,cap,16f,7f);SectSkirt(mesh,cap,4.8f,.16f);
            if(SectSave(group,"RuinsFoothill",mesh,slate,created)==null)throw new InvalidDataException("No ruins foothill");
            RetireV14(ruins.Find(SectCompoundScene.Marker+"/ColdRuinsConnectedSkirt"));
            RetireV14(ruins.Find(SectCompoundScene.Marker+"/SoftRuinsSeamMist"));
            SectSideMaterial(cap,slate);
            var core=ruins.Find(SeamMarker+"/V5_Closed_Ruined_Plateau")?.GetComponent<MeshRenderer>();
            if(core!=null && core.sharedMaterials.Length>1){var mats=core.sharedMaterials;mats[1]=slate;AssignV4(core,mats);}
            foreach(var g in new[]{ruins.Find(ScenicMarkerV9),ruins.Find(PolishMarkerV11+"/RuinsRing")})
                if(g!=null)foreach(Transform t in g)
                    if(t.name.StartsWith(Models[1],StringComparison.Ordinal))RetireV14(t);
            if(mistSource!=null)
            {
                var mist=FusionMatV14("RuinsMist",mistSource,created,m=>
                {
                    SetV4(m,"_Opacity",.24f);SetV4(m,"_Drift",.04f);
                    ColorV4(m,"_BaseColor",Hex("#D3DEE5"));ColorV4(m,"_ShadowColor",Hex("#98ADB9"));
                });
                var center=Vector3.Lerp(main.Bounds.center,cap.Bounds.center,.60f);
                var side=Vector3.Cross(Vector3.up,dir);
                center.y=SurfaceTopV14(cap)-2.1f;
                var data=new SectMesh();
                // Upright, softly feathered cloud cards across the seam, rather than horizontal
                // quads which vanish at shallow camera pitch.
                for(int i=0;i<3;i++)
                {
                    var p=center+side*(i-1)*3.8f-dir*(.45f*i);float w=4.2f;
                    int a=data.Add(p-side*w-Vector3.up*1.2f),b=data.Add(p+side*w-Vector3.up*1.2f),
                        c=data.Add(p+side*w+Vector3.up*1.2f),d=data.Add(p-side*w+Vector3.up*1.2f);
                    data.UV[a]=Vector2.zero;data.UV[b]=Vector2.right;data.UV[c]=Vector2.one;data.UV[d]=Vector2.up;data.Quad(a,b,c,d);
                }
                var rr=SectSave(group,"RuinsSeamMist",data,mist,created);
                if(rr!=null){rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;rr.receiveShadows=false;}
            }
        }

        static List<Vector3> UpperObstaclesV14(Transform sky)
        {
            var centers=new List<Vector3>();
            var plots=sky.Find("HabitatPlots_PREVIEW_ONLY");
            if(plots!=null)foreach(Transform t in plots)centers.Add(t.position);
            foreach(Transform t in sky)
                if(t.name.StartsWith("LM_",StringComparison.Ordinal) && SectBounds(t,out var b,true))centers.Add(b.center);
            return centers;
        }

        // Find visible landings on both surfaces, avoiding the centres of buildings and plots.
        // The existing v12 bridge is retained if a clear replacement staircase cannot be found.
        static bool UpperLandingV14(Cap a,Cap b,List<Vector3> obstacles,out Vector3 p,out Vector3 q)
        {
            p=q=default;float best=float.PositiveInfinity;
            var dir=FlatV14(b.Bounds.center-a.Bounds.center).normalized;
            var side=Vector3.Cross(Vector3.up,dir);
            var ea=SectEdge(a,dir);var eb=SectEdge(b,-dir);
            for(int i=-6;i<=6;i++)for(int j=-6;j<=6;j++)
            {
                var x=ea+side*i*.65f-dir*.38f;var y=eb+side*j*.65f+dir*.38f;
                if(!a.Height(new Vector2(x.x,x.z),out float h1) || !b.Height(new Vector2(y.x,y.z),out float h2))continue;
                x.y=h1+.07f;y.y=h2+.07f;
                // Reject landings hidden below the neighbouring higher terrain.
                if(b.Height(new Vector2(x.x,x.z),out float above) && above>x.y+.1f)continue;
                if(a.Height(new Vector2(y.x,y.z),out above) && above>y.y+.1f)continue;
                if(obstacles.Any(v=>FlatV14(v-x).magnitude<3.5f || FlatV14(v-y).magnitude<3.5f))continue;
                float length=FlatV14(y-x).magnitude;
                if(length<1.4f || length>12f || Mathf.Abs(y.y-x.y)/length>1.15f)continue;
                bool buried=false;
                for(int k=1;k<12;k++)
                {
                    var sample=Vector3.Lerp(x,y,k/12f);
                    if((a.Height(new Vector2(sample.x,sample.z),out float ha) && ha>sample.y+.13f) ||
                        (b.Height(new Vector2(sample.x,sample.z),out float hb) && hb>sample.y+.13f))
                    {buried=true;break;}
                    if(obstacles.Any(v=>FlatV14(v-sample).magnitude<3f)){buried=true;break;}
                }
                if(buried)continue;
                float score=length+.13f*(Mathf.Abs(i)+Mathf.Abs(j));
                if(score<best){best=score;p=x;q=y;}
            }
            return !float.IsPositiveInfinity(best);
        }

        static void UpperV14(Scene scene,Transform sky,Transform group,Cap main,Cap[] caps,Material rock,Material stone,List<string> created)
        {
            var spine=new SectMesh();ShoulderV14(spine,main,caps[0],8.8f,5.0f);
            for(int i=0;i<caps.Length-1;i++)ShoulderV14(spine,caps[i],caps[i+1],7.8f,4.8f);
            if(SectSave(group,"UpperShoulders",spine,rock,created)==null)throw new InvalidDataException("No upper spine");
            RetireV14(sky.Find(SectCompoundScene.Marker+"/UpperMountainSpine"));
            var obstacles=UpperObstaclesV14(sky);
            var steps=new SectMesh();var landings=new List<(Vector3 p,Vector3 q,Cap a,Cap b)>();
            var pairs=new[]{(a:main,b:caps[0]),(a:caps[0],b:caps[1]),(a:caps[2],b:caps[3])};
            foreach(var pair in pairs)
                if(UpperLandingV14(pair.a,pair.b,obstacles,out var p,out var q))
                {SectSteps(steps,p,q,1.75f);landings.Add((p,q,pair.a,pair.b));}
            // Retire the original combined mesh only when every intended run has a clear replacement.
            // Otherwise preserve the old connections; supplement dressing along verified landings only.
            if(landings.Count==pairs.Length && SectSave(group,"VisibleMountainSteps",steps,stone,created)!=null)
                RetireV14(sky.Find(SectCompoundScene.Marker+"/UpperMountainSteps"));
            else Debug.LogWarning($"[Dravio v14] {landings.Count}/{pairs.Length} clear stair runs; retained existing stair mesh.");
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(DioramaAssetManifest.NormalizedFolder+"/SM_Tree_Meadow_A.prefab");
            var mat=AssetDatabase.LoadAssetAtPath<Material>(DioramaAssetManifest.ImportRoot+"/01_Zone1_Meadow/SM_Tree_Meadow_A.mat");
            var fence=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Dravio/Environment/Models/Diorama_MeadowFence.fbx");
            int count=0;
            foreach(var l in landings)
            {
                var dir=FlatV14(l.q-l.p).normalized;var side=Vector3.Cross(Vector3.up,dir);
                var cap=l.b;var p=l.q+dir*.9f+side*2.1f;
                if(!cap.Height(new Vector2(p.x,p.z),out float h) || obstacles.Any(v=>FlatV14(v-p).magnitude<3.6f))continue;
                p.y=h;
                if(model!=null && mat!=null)
                {
                    PlaceRockV4(scene,model,group,p,new Vector3(1.8f,2.9f,1.8f),count*137.5f,mat,false);
                    obstacles.Add(p);count++;
                }
                var fp=l.q+dir*.6f-side*1.4f;
                if(fence==null || !cap.Height(new Vector2(fp.x,fp.z),out h) ||
                    obstacles.Any(v=>FlatV14(v-fp).magnitude<2.8f))continue;
                fp.y=h;var go=PrefabUtility.InstantiatePrefab(fence,scene) as GameObject;if(go==null)continue;
                Undo.RegisterCreatedObjectUndo(go,"Upper stair fence");go.transform.SetParent(group,true);
                go.transform.rotation=Quaternion.Euler(0,Mathf.Atan2(side.x,side.z)*Mathf.Rad2Deg,0);
                if(!SectBounds(go.transform,out var b)){Undo.DestroyObjectImmediate(go);continue;}
                go.transform.localScale*=1.5f/Mathf.Max(.1f,Mathf.Max(b.size.x,b.size.z));
                SectBounds(go.transform,out b);go.transform.position+=fp-new Vector3(b.center.x,b.min.y,b.center.z);
                foreach(var c in go.GetComponentsInChildren<Collider>(true))c.enabled=false;
            }
        }

        static bool LotusV14(Scene scene,Transform meadow,Transform group,Cap main,GameObject cliff,Material rock,List<string> created)
        {
            var basin=meadow.Find("Landmarks/LM_LotusPond/WaterBasin");
            if(!SectBounds(basin,out var water))return false;
            var prior=meadow.Find(SectCompoundScene.Marker+"/LotusConnectedSpillway");
            var source=SectFlowMaterial(meadow,"Lotus");if(source==null)return false;
            var dir=prior!=null && SectBounds(prior,out var old)?FlatV14(old.center-water.center).normalized:Vector3.back;
            if(dir.sqrMagnitude<.01f)dir=Vector3.back;
            var side=Vector3.Cross(Vector3.up,dir);
            float ex=Mathf.Max(.1f,water.extents.x),ez=Mathf.Max(.1f,water.extents.z);
            // The original basin is a flattened oval. Start well inside its visible water surface.
            float radius=1f/Mathf.Sqrt(dir.x*dir.x/(ex*ex)+dir.z*dir.z/(ez*ez));
            var shore=water.center+dir*(radius*.94f);shore.y=water.max.y+.025f;
            var start=shore-dir*.48f;
            var edge=shore;bool got=false;
            for(float d=0;d<Mathf.Max(main.Bounds.size.x,main.Bounds.size.z);d+=.12f)
            {
                var p=shore+dir*d;
                if(main.Height(new Vector2(p.x,p.z),out float h)){edge=new Vector3(p.x,h,p.z);got=true;}
                else if(got && d>1f)break;
            }
            if(!got)return false;
            // The visible sculpted cliff extends beyond the mathematical grass edge.
            // Probe only rocks in a narrow mouth corridor near the lip.
            float outset=.75f;
            foreach(var r in meadow.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(!r.enabled || !r.transform.GetComponentsInParent<Transform>(true).Any(t=>t.name.StartsWith(Models[1],StringComparison.Ordinal)))continue;
                var b=r.bounds;
                float lateral=Mathf.Abs(Vector3.Dot(b.center-edge,side));
                float extent=Mathf.Abs(side.x)*b.extents.x+Mathf.Abs(side.z)*b.extents.z;
                if(lateral>extent+.4f || b.max.y<edge.y-2f || b.min.y>edge.y+.3f)continue;
                float forward=Vector3.Dot(b.center-edge,dir)+Mathf.Abs(dir.x)*b.extents.x+Mathf.Abs(dir.z)*b.extents.z;
                if(forward>0 && forward<2.6f)outset=Mathf.Max(outset,forward+.15f);
            }
            var lip=edge+dir*outset;lip.y=Mathf.Min(edge.y-.06f,shore.y-.07f);
            var end=lip+dir*.16f-Vector3.up*Mathf.Clamp(edge.y-main.Bounds.min.y-.4f,4.8f,10f);
            var data=new SectMesh();
            SectWaterMesh(data,start,lip,end,1.85f,main);
            var flow=FusionMatV14("LotusFlow",source,created,m=>
            {
                ColorV4(m,"_BaseColor",new Color(.49f,.80f,.85f,.86f));SetV4(m,"_Speed",.72f);SetV4(m,"_Ribbon",0);
            });
            var rr=SectSave(group,"LotusShoreCurtain",data,flow,created);
            if(rr==null)return false;
            rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;rr.receiveShadows=false;
            foreach(var r in meadow.GetComponentsInChildren<MeshRenderer>(true))
                if(r!=rr && r.name.IndexOf("Lotus",StringComparison.OrdinalIgnoreCase)>=0 && r.sharedMaterial!=null &&
                    r.sharedMaterial.shader.name.IndexOf("Waterfall",StringComparison.OrdinalIgnoreCase)>=0)HideArt(r);
            // A thin feathered foam streak uses the same transparent water shader.
            var foamMat=FusionMatV14("LotusFoam",source,created,m=>
            {ColorV4(m,"_BaseColor",new Color(.91f,.97f,1f,.43f));SetV4(m,"_Ribbon",0);SetV4(m,"_Speed",.38f);});
            var foam=new SectMesh();
            for(int i=-1;i<=1;i++)
            {
                var a=shore+side*i*.48f-dir*.24f;var b=shore+side*i*.48f+dir*.12f;
                a.y=b.y=water.max.y+.038f;float w=.16f+.04f*(1-Mathf.Abs(i));
                int k=foam.Add(a-side*w),l=foam.Add(a+side*w),n=foam.Add(b+side*w),o=foam.Add(b-side*w);
                foam.UV[k]=Vector2.zero;foam.UV[l]=Vector2.right;foam.UV[n]=Vector2.one;foam.UV[o]=Vector2.up;foam.Quad(k,l,n,o);
            }
            var fr=SectSave(group,"LotusMouthFoam",foam,foamMat,created);
            if(fr!=null){fr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;fr.receiveShadows=false;}
            // Reuse existing moss rocks if they already flank the new mouth; otherwise add
            // at most one per side. Never place them inside the basin or on the walking path.
            var paths=PathPointsV13(meadow);var feet=SectMeadowFeet(meadow).Where(x=>x.Owner!=basin).ToArray();
            for(int i=-1;i<=1;i+=2)
            {
                var p=Vector3.Lerp(shore,edge,.70f)+side*i*1.25f;
                if(!main.Height(new Vector2(p.x,p.z),out float h))continue;
                p.y=h;
                if(paths.Any(x=>FlatV14(x-p).magnitude<.65f) || feet.Any(x=>x.Contains(p,.48f)))continue;
                bool has=meadow.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith(Models[1],StringComparison.Ordinal) &&
                    SectBounds(t,out var b,true) && FlatV14(b.center-p).magnitude<.8f && Mathf.Abs(b.max.y-p.y)<1.1f);
                if(!has)PlaceRockV4(scene,cliff,group,p-Vector3.up*.15f,new Vector3(1.08f,.75f,1.12f),i*35,rock,false);
            }
            return true;
        }

        public static bool ApplyTerrainFusionV14(Scene scene)
        {
            if(!scene.IsValid() || !scene.isLoaded || scene.path!="Assets/Dravio/Scenes/OriginDioramaGameplay.unity" ||
                EditorApplication.isPlayingOrWillChangePlaymode || !SectCompoundScene.IsApplied(scene))return false;
            var roots=SectCompoundScene.Zones.Select(n=>SectCompoundScene.Root(scene,n)).ToArray();
            if(roots.Any(t=>t==null) || roots[0].Find(SectCompoundScene.FusionMarker)!=null)return false;
            var meadow=roots[0];var ocean=roots[1];var sky=roots[2];var ruins=roots[3];
            var cliff=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+Models[1]+".obj");
            var source=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_V4_CliffSculpted.mat");
            var slateSource=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_V7_FacetedSlate.mat");
            var stoneSource=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_V3_WarmRock.mat");
            if(cliff==null || source==null || slateSource==null || stoneSource==null)
            {Debug.LogWarning("[Dravio v14] Required art missing; retained v13.");return false;}
            var created=new List<string>();
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Terrain Fusion v14");
            try
            {
                Directory.CreateDirectory(".dravio-local");
                const string backup=".dravio-local/OriginDioramaGameplay.before-fusion-v14.unity";
                if(!File.Exists(backup) && File.Exists(scene.path))File.Copy(scene.path,backup);
                var main=new Cap(meadow.Find("Main_Plateau"));
                var aquatic=new[]{"Coastal_Terrace","Reef_Terrace","Crystal_Abyss"}.Select(n=>new Cap(ocean.Find(n))).ToArray();
                var upper=new[]{"Windmill_Island","Twin_Island_Left","Twin_Island_Right","Astral_Island"}.Select(n=>new Cap(sky.Find(n))).ToArray();
                var mg=Group(meadow,SectCompoundScene.FusionMarker);var og=Group(ocean,SectCompoundScene.FusionMarker);
                var sg=Group(sky,SectCompoundScene.FusionMarker);var rg=Group(ruins,SectCompoundScene.FusionMarker);
                var warm=FusionMatV14("WarmCliff",source,created,m=>SetV4(m,"_Cull",0));
                // Tint is deliberately lighter than the final desired colour: the dark
                // stone atlas and lighting multiply the tint. Use the neutral slate atlas.
                var cold=FusionMatV14("AbyssReadable",slateSource,created,m=>
                {
                    ColorV4(m,"_BaseColor",Hex("#8FA9C2"));ColorV4(m,"_TopColor",Hex("#435F77"));
                    ColorV4(m,"_AmbientFloor",new Color(.38f,.43f,.52f,1));
                    ColorV4(m,"_ShadowTint",new Color(.76f,.84f,1,1));
                    SetV4(m,"_MossCoverage",.04f);SetV4(m,"_AmbientStrength",1.16f);SetV4(m,"_Cull",0);
                });
                var slate=FusionMatV14("RuinsReadable",slateSource,created,m=>
                {
                    ColorV4(m,"_BaseColor",Hex("#B0BCC5"));ColorV4(m,"_TopColor",Hex("#3F5249"));
                    ColorV4(m,"_AmbientFloor",new Color(.32f,.36f,.42f,1));
                    SetV4(m,"_Cull",0);SetV4(m,"_MossCoverage",.08f);
                });
                var stone=FusionMatV14("PaleStairs",stoneSource,created,m=>
                {ColorV4(m,"_BaseColor",Hex("#E7D8BA"));SetV4(m,"_Cull",0);SetV4(m,"_MossCoverage",0);});
                int plots=GroundPlotsV14(meadow,main,mg,warm,created);
                AquaticV14(ocean,og,main,aquatic,warm,cold,created);
                RuinsV14(scene,ruins,meadow,rg,main,slate,AssetDatabase.LoadAssetAtPath<Material>("Assets/Dravio/Art/VFX/M_BiomeCloudVeil.mat"),created);
                UpperV14(scene,sky,sg,main,upper,warm,stone,created);
                bool lotus=LotusV14(scene,meadow,Group(mg,"LotusFlow"),main,cliff,warm,created);
                SectVeils(scene,aquatic,upper,new Cap(ruins.Find("Ruined_Plateau")));
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);Undo.CollapseUndoOperations(undo);
                Debug.Log($"[Dravio v14] Fusion applied: {plots} lowered plot supports, connected aquatic/ruins/upper shoulders, lotus={lotus}. Inspect closeups before committing scene.");
                if(!lotus)Debug.LogWarning("[Dravio v14] Lotus geometry unavailable; kept previous waterfall.");
                return true;
            }
            catch(Exception e)
            {
                Undo.RevertAllDownToGroup(undo);
                foreach(var path in created)AssetDatabase.DeleteAsset(path);
                Debug.LogError("[Dravio v14] Fusion rolled back: "+e);
                return false;
            }
        }
    }
}
