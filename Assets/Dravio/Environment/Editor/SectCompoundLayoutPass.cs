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
        // Versioned, one-time migration of the saved playable scene. All authored meshes,
        // old plot IDs and stage prerequisites remain available; the local scene is backed up.
        sealed class SectTier
        {
            public Transform Root;
            public Vector3 Old,Delta;
            public SectTier(Transform t,Vector3 desired)
            {
                Root=t;
                var c=new Cap(t);
                float y=c.Triangles.Select(i=>c.Vertices[i].y).Max();
                Old=new Vector3(t.position.x,y,t.position.z);
                Delta=desired-Old;
            }
        }

        sealed class SectFoot
        {
            public Transform Owner;
            public Vector3 Center,Half;
            public SectFoot(Transform owner,Vector3 center,Vector3 half){Owner=owner;Center=center;Half=half;}
            public bool Contains(Vector3 p,float pad=0)=>Mathf.Abs(p.x-Center.x)<Half.x+pad && Mathf.Abs(p.z-Center.z)<Half.z+pad;
            public bool Intersects(Vector3 p,Vector3 half,float pad)=>Mathf.Abs(p.x-Center.x)<Half.x+half.x+pad && Mathf.Abs(p.z-Center.z)<Half.z+half.z+pad;
        }

        sealed class SectMesh
        {
            public readonly List<Vector3> V=new List<Vector3>();
            public readonly List<Vector2> UV=new List<Vector2>();
            public readonly List<int> I=new List<int>();
            public int Add(Vector3 p){int i=V.Count;V.Add(p);UV.Add(new Vector2(p.x*.23f,p.z*.23f+p.y*.19f));return i;}
            public void Quad(int a,int b,int c,int d){I.AddRange(new[]{a,b,c,a,c,d});}
            public void Stone(Vector3 p,float radius,float depth,float yaw)
            {
                const int n=10;int b=V.Count;
                for(int ring=0;ring<3;ring++)
                for(int i=0;i<n;i++)
                {
                    float a=(i*360f/n+yaw)*Mathf.Deg2Rad;
                    float r=radius*(1+.09f*Mathf.Sin(i*2.3f+yaw))*(ring==0?.82f:ring==1?1f:.88f);
                    Add(p+new Vector3(Mathf.Cos(a)*r,ring==0?-depth:ring==1?-.045f:.02f,Mathf.Sin(a)*r*.72f));
                }
                for(int ring=0;ring<2;ring++)for(int i=0;i<n;i++)
                {
                    int j=(i+1)%n,a=b+ring*n+i,c=b+ring*n+j;
                    Quad(a,c,c+n,a+n);
                }
                int top=Add(p+Vector3.up*.02f);
                for(int i=0;i<n;i++)I.AddRange(new[]{top,b+2*n+(i+1)%n,b+2*n+i});
            }
        }

        static bool SectBounds(Transform t,out Bounds b,bool visibleOnly=false)
        {
            b=default;if(t==null)return false;bool found=false;
            foreach(var r in t.GetComponentsInChildren<Renderer>(true))
            {
                if(r is ParticleSystemRenderer || r is LineRenderer || (visibleOnly && (!r.enabled || !r.gameObject.activeInHierarchy)))continue;
                var q=r.bounds;if(q.size.sqrMagnitude<.0001f)continue;
                if(found)b.Encapsulate(q);else{b=q;found=true;}
            }
            return found;
        }

        static void SectMove(Transform t,Vector3 delta)
        {
            if(t==null || delta.sqrMagnitude<.000001f)return;
            Undo.RecordObject(t,"Move compound anchor");t.position+=delta;
            if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }

        static Transform SectVisual(Transform zone,string id)
        {
            if(id==CherryIdV8)
            {
                var glb=zone.Find(CherryMarkerV8+"/"+CherryIdV8+"_GLB");
                if(glb!=null && SectBounds(glb,out _,true))return glb;
            }
            return zone.Cast<Transform>().Where(t=>t.name==id || t.name.StartsWith(id+" (",StringComparison.Ordinal))
                .FirstOrDefault(t=>SectBounds(t,out _,true));
        }

        static SectTier SectNearest(SectTier[] tiers,Transform t,int zone)
        {
            string n=t.name;
            // Known terrain, plot support, authored landmark, and generated mesh names take priority.
            foreach(var tier in tiers)if(n.IndexOf(tier.Root.name,StringComparison.Ordinal)>=0)return tier;
            string[][] ids=zone==2?new[]{
                new[]{"PLOT_A01","Mangrove","Cascade_01"},
                new[]{"PLOT_A02","PLOT_A03","Coral","Cascade_02"},
                new[]{"PLOT_A04","CrystalShrine","GlowMushroom","WaterAbyss","Cascade_03"}}
                :new[]{new[]{"PLOT_S01","Windmill"},new[]{"PLOT_S02","Twin_Island_Left"},
                    new[]{"PLOT_S03","Twin_Island_Right"},new[]{"PLOT_S04","AstralPortal","AstralRockShelf"}};
            for(int i=0;i<ids.Length;i++)if(ids[i].Any(k=>n.IndexOf(k,StringComparison.Ordinal)>=0))return tiers[i];
            Vector3 p=t.position;
            if(SectBounds(t,out var b))
            {
                p=b.center;
                if(n.StartsWith("SM_Cliff",StringComparison.Ordinal) || n.Contains("Shell") || n.Contains("Rock"))p.y=b.max.y;
                else if(n.StartsWith("LM_",StringComparison.Ordinal) || n.StartsWith("SM_",StringComparison.Ordinal) || n.StartsWith("SK_",StringComparison.Ordinal))p.y=b.min.y;
            }
            return tiers.OrderBy(x=>Mathf.Pow(x.Old.x-p.x,2)+Mathf.Pow(x.Old.z-p.z,2)+.8f*Mathf.Pow(x.Old.y-p.y,2)).First();
        }

        static void SectMoveTiers(Transform zone,SectTier[] tiers,int index)
        {
            var plan=new List<(Transform t,Vector3 delta)>();
            void Visit(Transform t)
            {
                bool unit=tiers.Any(x=>x.Root==t) || t.GetComponent<Renderer>()!=null || t.GetComponent<Collider>()!=null ||
                    t.GetComponent<Light>()!=null || PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) ||
                    t.parent.name=="Landmarks" || t.parent.name=="HabitatPlots_PREVIEW_ONLY" ||
                    t.name.StartsWith("LM_",StringComparison.Ordinal) || t.name.StartsWith("SM_",StringComparison.Ordinal) ||
                    t.name.StartsWith("SK_",StringComparison.Ordinal) || t.name.EndsWith("_Support",StringComparison.Ordinal);
                if(unit){plan.Add((t,SectNearest(tiers,t,index).Delta));return;}
                foreach(Transform c in t)Visit(c);
            }
            foreach(Transform t in zone)Visit(t);
            foreach(var x in plan)SectMove(x.t,x.delta);
        }

        static bool SectGround(IEnumerable<Cap> caps,Vector3 p,out float height)
        {
            height=float.NegativeInfinity;
            foreach(var cap in caps)if(cap.Height(new Vector2(p.x,p.z),out float h))height=Mathf.Max(height,h);
            return !float.IsNegativeInfinity(height);
        }

        static Vector3 SectHalfPlot(DioramaPresentationConfig.PlotSlot slot)
        {
            float a=slot.Yaw*Mathf.Deg2Rad;
            float r=slot.Size*.5f*(Mathf.Abs(Mathf.Cos(a))+Mathf.Abs(Mathf.Sin(a)));
            return new Vector3(r,0,r);
        }

        static List<SectFoot> SectMeadowFeet(Transform meadow)
        {
            var result=new List<SectFoot>();
            foreach(var slot in DioramaPresentationConfig.Plots.Where(x=>x.Zone==1))
            {
                var t=meadow.Find("HabitatPlots_PREVIEW_ONLY/"+slot.Id);
                if(t!=null)result.Add(new SectFoot(t,t.position,SectHalfPlot(slot)));
            }
            foreach(var id in new[]{"LM_DragonNest","LM_GreenhouseTower",CherryIdV8,"LM_SunArchway","SM_Prop_MarketStall","LM_SanctuaryCottage","SM_Prop_PondPierPavilion"})
            {
                var t=SectVisual(meadow,id);if(t==null || !SectBounds(t,out var b,true))continue;
                // Canopies and roof eaves may overhang; reserve their trunk/building footprints.
                float k=id==CherryIdV8?.36f:.76f;
                result.Add(new SectFoot(t,b.center,new Vector3(Mathf.Max(.55f,b.extents.x*k),0,Mathf.Max(.55f,b.extents.z*k))));
            }
            var pond=meadow.Find("Landmarks/LM_LotusPond/WaterBasin");
            if(SectBounds(pond,out var water))result.Add(new SectFoot(pond,water.center,water.extents));
            return result;
        }

        static bool SectCandidate(Vector3 ideal,Vector3 old,Vector3 half,List<SectFoot> feet,Transform owner,
            IEnumerable<Cap> caps,Vector3 center,out Vector3 p)
        {
            p=old;float best=float.PositiveInfinity;
            for(int ring=0;ring<=6;ring++)
            for(int i=0;i<(ring==0?1:16);i++)
            {
                float a=i*Mathf.PI*2/16;
                var q=ideal+new Vector3(Mathf.Cos(a)*ring*.55f,0,Mathf.Sin(a)*ring*.55f);
                if(Vector3.ProjectOnPlane(q-center,Vector3.up).magnitude>Vector3.ProjectOnPlane(old-center,Vector3.up).magnitude+.15f)continue;
                if(!SectGround(caps,q,out float y) || feet.Any(b=>b.Owner!=owner && b.Intersects(q,half,.30f)))continue;
                q.y=y;
                float score=Vector3.ProjectOnPlane(q-ideal,Vector3.up).sqrMagnitude+.2f*Mathf.Abs(y-old.y);
                if(score<best){p=q;best=score;}
            }
            return !float.IsPositiveInfinity(best);
        }

        static void SectShiftLight(Scene scene,string name,Vector3 delta)
        {
            foreach(var root in scene.GetRootGameObjects())
            foreach(var l in root.GetComponentsInChildren<Light>(true))
                if(l.name==name)SectMove(l.transform,delta);
        }

        static int SectCompactMeadow(Scene scene,Transform meadow,Cap main)
        {
            var center=new Vector3(main.Bounds.center.x,0,main.Bounds.center.z);
            var feet=SectMeadowFeet(meadow);
            int moved=0;
            foreach(var slot in DioramaPresentationConfig.Plots.Where(x=>x.Zone==1))
            {
                var plot=meadow.Find("HabitatPlots_PREVIEW_ONLY/"+slot.Id);
                var support=meadow.Find(slot.Id+"_Support");
                var foot=feet.FirstOrDefault(b=>b.Owner==plot);
                if(plot==null || support==null || foot==null)throw new InvalidDataException("Missing plot/support "+slot.Id);
                var ideal=center+(plot.position-center)*.70f;
                if(!SectCandidate(ideal,plot.position,foot.Half,feet,plot,new[]{main},center,out var q))
                {Debug.LogWarning("[Dravio Sect] Preserved "+slot.Id+" to avoid overlap.");continue;}
                q.y+=.12f;
                var delta=q-plot.position;
                // Move support and all generated shells named for that support; do not move any other plot.
                var named=meadow.GetComponentsInChildren<Transform>(true).Where(t=>t!=plot && !t.IsChildOf(plot) &&
                    t.name.IndexOf(slot.Id,StringComparison.Ordinal)>=0).ToArray();
                var set=new HashSet<Transform>(named);
                foreach(var t in named)
                {
                    bool nested=false;for(var p=t.parent;p!=null && p!=meadow;p=p.parent)if(set.Contains(p)){nested=true;break;}
                    if(!nested)SectMove(t,delta);
                }
                SectMove(plot,delta);foot.Center+=delta;moved++;
            }
            var caps=new[]{main}.Concat(meadow.Cast<Transform>().Where(t=>t.name.StartsWith("PLOT_M",StringComparison.Ordinal)
                && t.name.EndsWith("_Support",StringComparison.Ordinal) && t.GetComponent<MeshFilter>()!=null).Select(t=>new Cap(t))).ToArray();
            var buildings=new[]{(id:"LM_GreenhouseTower",anchor:"LM_GreenhouseTower",light:"Light_Greenhouse",scale:1.25f),
                (id:CherryIdV8,anchor:"LM_CherryBlossom",light:"",scale:1f),
                (id:"LM_SunArchway",anchor:"LM_SunArchway",light:"Light_SunArch",scale:1.25f),
                (id:"SM_Prop_MarketStall",anchor:"SM_Prop_MarketStall",light:"",scale:1.2f),
                (id:"LM_SanctuaryCottage",anchor:"LM_SanctuaryCottage",light:"Light_Cottage",scale:1.25f)};
            foreach(var item in buildings)
            {
                var t=SectVisual(meadow,item.id);
                if(t==null || !SectBounds(t,out var b,true)){Debug.LogWarning("[Dravio Sect] Missing "+item.id);continue;}
                var foot=feet.FirstOrDefault(x=>x.Owner==t);if(foot==null)continue;
                var old=new Vector3(b.center.x,b.min.y,b.center.z);
                var ideal=center+(old-center)*.70f;
                float factor=item.scale;
                if(!SectCandidate(ideal,old,foot.Half*factor,feet,t,caps,center,out var q))
                {
                    factor=item.scale>1?1.2f:1f;
                    if(!SectCandidate(ideal,old,foot.Half*factor,feet,t,caps,center,out q))
                    {Debug.LogWarning("[Dravio Sect] Preserved "+item.id+" to protect its neighbours.");continue;}
                }
                q.y+=.03f;
                var delta=q-old;
                Undo.RecordObject(t,"Compact compound landmark");
                t.localScale*=factor;
                SectBounds(t,out var after,true);
                t.position+=q-new Vector3(after.center.x,after.min.y,after.center.z);
                if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                // Preserve the authored anchor and the retired FBX cherry's position relative to the GLB.
                var proxy=meadow.Find("Landmarks/"+item.anchor);
                if(proxy!=null && proxy!=t && !t.IsChildOf(proxy) && !proxy.IsChildOf(t))SectMove(proxy,delta);
                if(item.id==CherryIdV8)
                    foreach(var legacy in meadow.Cast<Transform>().Where(c=>c!=t && (c.name==CherryIdV8 || c.name.StartsWith(CherryIdV8+" (",StringComparison.Ordinal))))
                        if(Vector3.ProjectOnPlane(legacy.position-old,Vector3.up).magnitude<7f)SectMove(legacy,delta);
                if(!string.IsNullOrEmpty(item.light))SectShiftLight(scene,item.light,delta);
                foot.Center=q;foot.Half*=factor;moved++;
            }
            return moved;
        }

        static Material SectMaterial(string name,Material source,List<string> created,string tint=null)
        {
            string path=Folder+"/M_SectV12_"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m!=null)return m;
            m=new Material(source){name="M_SectV12_"+name};
            if(tint!=null)ColorV4(m,"_BaseColor",Hex(tint));
            SetV4(m,"_Cull",0);
            AssetDatabase.CreateAsset(m,path);created.Add(path);return m;
        }

        static MeshRenderer SectSave(Transform parent,string name,SectMesh data,Material material,List<string> created)
        {
            if(data.V.Count==0 || data.I.Count==0 || material==null)return null;
            var mesh=new Mesh{name="SectV12_"+name};
            if(data.V.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(data.V.Select(parent.InverseTransformPoint).ToList());
            mesh.SetUVs(0,data.UV);mesh.SetTriangles(data.I,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            string path=AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+mesh.name+".asset");
            AssetDatabase.CreateAsset(mesh,path);created.Add(path);
            var obj=Group(parent,name);obj.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=obj.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.receiveShadows=true;
            return r;
        }

        static Vector3 SectEdge(Cap c,Vector3 dir)
        {
            float a=Mathf.Atan2(dir.z,dir.x);
            if(c.Edge(a,out var p,out _))return p;
            throw new InvalidDataException("Cannot resolve edge of "+c.Filter.name);
        }

        static List<Vector3> SectRim(Cap c)
        {
            try{return CapOutlineV5(c);}
            catch(InvalidDataException)
            {
                var points=new List<Vector3>();
                for(int i=0;i<64;i++)if(c.Edge(i*Mathf.PI/32,out var p,out _))points.Add(p);
                if(points.Count<8)throw;
                return points;
            }
        }

        // Closed, faceted, continuous rock necks under adjacent terrain caps.
        static void SectNeck(SectMesh mesh,Cap a,Cap b,float width)
        {
            var dir=Vector3.ProjectOnPlane(b.Bounds.center-a.Bounds.center,Vector3.up).normalized;
            if(dir.sqrMagnitude<.001f)throw new InvalidDataException("Coincident compound tiers");
            var side=Vector3.Cross(Vector3.up,dir);
            var p=SectEdge(a,dir);var q=SectEdge(b,-dir);
            float ay=p.y,by=q.y;
            p=Vector3.Lerp(p,new Vector3(a.Bounds.center.x,p.y,a.Bounds.center.z),.28f);
            q=Vector3.Lerp(q,new Vector3(b.Bounds.center.x,q.y,b.Bounds.center.z),.28f);
            if(Vector3.Dot(q-p,dir)<2)
            {
                var mid=(p+q)*.5f;p=mid-dir*1.5f;q=mid+dir*1.5f;
            }
            float top=Mathf.Min(ay,by)-.30f,depth=Mathf.Clamp(Mathf.Abs(ay-by)+3.6f,4,7.5f);
            const int rows=7,n=6;
            int offset=mesh.V.Count;
            for(int i=0;i<rows;i++)
            {
                float t=i/(float)(rows-1);
                var c=Vector3.Lerp(p,q,t);c.y=top;
                float r=width*(.82f+.18f*Mathf.Sin(t*Mathf.PI)+.045f*Mathf.Sin(i*2.4f))*.5f;
                mesh.Add(c-side*r*.70f);mesh.Add(c+side*r*.70f);
                mesh.Add(c+side*r-Vector3.up*depth*.35f);
                mesh.Add(c+side*r*.52f-Vector3.up*depth);
                mesh.Add(c-side*r*.52f-Vector3.up*depth);
                mesh.Add(c-side*r-Vector3.up*depth*.35f);
                if(i==0)continue;
                for(int j=0;j<n;j++)
                {int k=(j+1)%n,prev=offset+(i-1)*n,now=offset+i*n;mesh.Quad(prev+j,now+j,now+k,prev+k);}
            }
            for(int j=1;j<n-1;j++){mesh.I.AddRange(new[]{offset,offset+j,offset+j+1});int end=offset+(rows-1)*n;mesh.I.AddRange(new[]{end,end+j+1,end+j});}
        }

        static void SectSkirt(SectMesh mesh,Cap cap,float depth,float outward)
        {
            var rim=SectRim(cap);int n=rim.Count,offset=mesh.V.Count;
            var center=cap.Bounds.center;
            for(int layer=0;layer<3;layer++)for(int i=0;i<n;i++)
            {
                var p=rim[i];var dir=Vector3.ProjectOnPlane(p-center,Vector3.up).normalized;
                p+=dir*(layer==0?outward:layer==1?outward+.15f:-.65f);
                p.y-=layer==0?.10f:layer==1?depth*.35f:depth;
                mesh.Add(p);
            }
            for(int layer=0;layer<2;layer++)for(int i=0;i<n;i++)
            {int j=(i+1)%n,a=offset+layer*n;mesh.Quad(a+i,a+j,a+j+n,a+i+n);}
        }

        static void SectSideMaterial(Cap cap,Material rock)
        {
            var mats=cap.Renderer.sharedMaterials;
            if(mats.Length<2 || mats[1]==rock)return;
            mats[1]=rock;AssignV4(cap.Renderer,mats);
        }

        // One grid route network, preserving plot/building footprints and the water basin.
        static List<Vector3> SectPaths(Transform meadow,Transform group,Cap main,Material stone,List<string> created)
        {
            var feet=SectMeadowFeet(meadow);feet.Add(DragonYardFootV18(meadow));
            var caps=new[]{main}.Concat(meadow.Cast<Transform>().Where(t=>t.name.StartsWith("PLOT_M",StringComparison.Ordinal) &&
                t.name.EndsWith("_Support",StringComparison.Ordinal) && t.GetComponent<MeshFilter>()!=null).Select(t=>new Cap(t))).ToArray();
            const float step=.85f;
            var cells=new Dictionary<Vector2Int,Vector3>();var bounds=main.Bounds;
            for(int x=Mathf.FloorToInt(bounds.min.x/step);x<=Mathf.CeilToInt(bounds.max.x/step);x++)
            for(int z=Mathf.FloorToInt(bounds.min.z/step);z<=Mathf.CeilToInt(bounds.max.z/step);z++)
            {
                var p=new Vector3(x*step,0,z*step);
                if(feet.Any(b=>b.Contains(p,.48f)) || !SectGround(caps,p,out float y))continue;
                p.y=y+.045f;cells[new Vector2Int(x,z)]=p;
            }
            var stops=new List<Vector3>();
            foreach(var id in new[]{"LM_SunArchway","LM_DragonNest","LM_GreenhouseTower","LM_SanctuaryCottage","SM_Prop_MarketStall","LM_LotusPond"})
            {
                var t=id=="LM_LotusPond"?meadow.Find("Landmarks/LM_LotusPond/WaterBasin"):SectVisual(meadow,id);
                if(SectBounds(t,out var b,true) || SectBounds(t,out b))stops.Add(b.center);
            }
            var used=new HashSet<Vector2Int>();int linked=0;
            if(cells.Count==0 || stops.Count<3)return new List<Vector3>();
            Vector2Int Near(Vector3 p)=>cells.Keys.OrderBy(k=>Vector3.ProjectOnPlane(cells[k]-p,Vector3.up).sqrMagnitude).First();
            var dirs=new[]{Vector2Int.right,Vector2Int.left,Vector2Int.up,Vector2Int.down,new Vector2Int(1,1),new Vector2Int(1,-1),new Vector2Int(-1,1),new Vector2Int(-1,-1)};
            for(int s=0;s<stops.Count;s++)
            {
                var start=Near(stops[s]);var end=Near(stops[(s+1)%stops.Count]);
                var open=new List<Vector2Int>{start};var cost=new Dictionary<Vector2Int,float>{{start,0}};
                var prev=new Dictionary<Vector2Int,Vector2Int>();var closed=new HashSet<Vector2Int>();
                while(open.Count>0)
                {
                    var at=open.OrderBy(k=>cost[k]+Vector2Int.Distance(k,end)).First();open.Remove(at);
                    if(at==end)break;if(!closed.Add(at))continue;
                    foreach(var d in dirs)
                    {
                        var next=at+d;
                        if(closed.Contains(next) || !cells.ContainsKey(next) || Mathf.Abs(cells[at].y-cells[next].y)>.62f)continue;
                        if(d.x!=0 && d.y!=0 && (!cells.ContainsKey(at+new Vector2Int(d.x,0)) || !cells.ContainsKey(at+new Vector2Int(0,d.y))))continue;
                        float v=cost[at]+d.magnitude+.35f*Mathf.Abs(cells[at].y-cells[next].y);
                        if(cost.TryGetValue(next,out float old) && old<=v)continue;
                        cost[next]=v;prev[next]=at;if(!open.Contains(next))open.Add(next);
                    }
                }
                if(start!=end && !prev.ContainsKey(end)){Debug.LogWarning("[Dravio Sect] No clear stepping-stone segment "+s);continue;}
                linked++;var walk=end;int k2=0;
                while(walk!=start){if(k2++%2==0)used.Add(walk);walk=prev[walk];}
                used.Add(start);
            }
            var mesh=new SectMesh();var result=used.OrderBy(k=>k.x).ThenBy(k=>k.y).Select(k=>cells[k]).ToList();
            for(int i=0;i<result.Count;i++)mesh.Stone(result[i],.46f+.06f*(i%3),.14f,i*137.5f);
            SectSave(group,"ClosedSteppingStoneNetwork",mesh,stone,created);
            Debug.Log($"[Dravio Sect] Stepping-stone network: {linked}/{stops.Count} routes, {result.Count} stones.");
            return result;
        }

        static void SectLanding(Cap a,Cap b,out Vector3 p,out Vector3 q)
        {
            var dir=Vector3.ProjectOnPlane(b.Bounds.center-a.Bounds.center,Vector3.up).normalized;
            p=SectEdge(a,dir);q=SectEdge(b,-dir);
            // If the projected caps overlap, land on the lower cap beyond the higher cap, not inside it.
            if(Vector3.Dot(q-p,dir)<1.8f)
            {
                if(p.y>=q.y)
                {
                    for(float d=1.7f;d<9;d+=.5f)
                    {
                        var r=p+dir*d;
                        if(b.Height(new Vector2(r.x,r.z),out float y) && !a.Height(new Vector2(r.x,r.z),out _)){q=new Vector3(r.x,y,r.z);break;}
                    }
                }
                else
                {
                    for(float d=1.7f;d<9;d+=.5f)
                    {
                        var r=q-dir*d;
                        if(a.Height(new Vector2(r.x,r.z),out float y) && !b.Height(new Vector2(r.x,r.z),out _)){p=new Vector3(r.x,y,r.z);break;}
                    }
                }
            }
            p+=Vector3.up*.03f;q+=Vector3.up*.03f;
        }

        static void SectSteps(SectMesh mesh,Vector3 p,Vector3 q,float width)
        {
            var dir=Vector3.ProjectOnPlane(q-p,Vector3.up);
            float length=dir.magnitude;if(length<.3f)return;
            dir/=length;var side=Vector3.Cross(Vector3.up,dir);
            int n=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(length/.48f,Mathf.Abs(q.y-p.y)/.24f)),4,36);
            for(int i=0;i<n;i++)
            {
                float t=i/(float)(n-1);
                var c=Vector3.Lerp(p,q,t);
                float half=length/(n-1)*.63f,depth=Mathf.Max(.16f,Mathf.Abs(q.y-p.y)/(n-1)+.12f);
                int k=mesh.V.Count;
                foreach(float y in new[]{-depth,0f})
                {
                    mesh.Add(c-dir*half-side*width*.5f+Vector3.up*y);
                    mesh.Add(c+dir*half-side*width*.5f+Vector3.up*y);
                    mesh.Add(c+dir*half+side*width*.5f+Vector3.up*y);
                    mesh.Add(c-dir*half+side*width*.5f+Vector3.up*y);
                }
                // Tread faces up (clockwise seen from above); the old k+4,k+7,k+6,k+5 order faced down and was culled.
                mesh.Quad(k+4,k+5,k+6,k+7);for(int j=0;j<4;j++)mesh.Quad(k+j,k+(j+1)%4,k+(j+1)%4+4,k+j+4);
            }
        }

        static void SectWaterMesh(SectMesh mesh,Vector3 start,Vector3 edge,Vector3 end,float width,Cap ground=null)
        {
            var dir=Vector3.ProjectOnPlane(edge-start,Vector3.up).normalized;
            if(dir.sqrMagnitude<.001f)dir=Vector3.back;
            var side=Vector3.Cross(Vector3.up,dir);const int rows=24,cols=6;int offset=mesh.V.Count;
            for(int r=0;r<=rows;r++)
            {
                float f=r/(float)rows;Vector3 p;
                if(f<.30f)
                {
                    float t=f/.30f;p=Vector3.Lerp(start,edge,t);
                    if(ground!=null && t>.10f && t<.96f && ground.Height(new Vector2(p.x,p.z),out float h))p.y=Mathf.Max(p.y,h+.015f);
                }
                else p=Vector3.Lerp(edge,end,(f-.30f)/.70f);
                float w=width*Mathf.Lerp(1f,.78f,f);
                for(int c=0;c<=cols;c++)
                {
                    float u=c/(float)cols;
                    int v=mesh.Add(p+side*((u-.5f)*w));
                    mesh.UV[v]=new Vector2(u,1-f);
                    if(r>0 && c>0){int d=offset+r*(cols+1)+c;mesh.Quad(d-cols-2,d-1,d,d-cols-1);}
                }
            }
        }

        static Material SectFlowMaterial(Transform zone,string token)
        {
            return zone.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name.IndexOf(token,StringComparison.OrdinalIgnoreCase)>=0 &&
                r.sharedMaterial!=null && r.sharedMaterial.shader.name.IndexOf("Waterfall",StringComparison.OrdinalIgnoreCase)>=0)
                .OrderByDescending(r=>r.enabled).Select(r=>r.sharedMaterial).FirstOrDefault();
        }

        static bool SectLotus(Scene scene,Transform meadow,Transform group,Cap main,GameObject cliff,Material rock,List<string> created)
        {
            var basin=meadow.Find("Landmarks/LM_LotusPond/WaterBasin");
            if(!SectBounds(basin,out var b))return false;
            var material=SectFlowMaterial(meadow,"Lotus");
            if(material==null)return false;
            var prior=meadow.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r=>r.enabled && r.name.IndexOf("Lotus",StringComparison.OrdinalIgnoreCase)>=0 &&
                r.sharedMaterial!=null && r.sharedMaterial.shader.name.IndexOf("Waterfall",StringComparison.OrdinalIgnoreCase)>=0);
            var dir=prior!=null?Vector3.ProjectOnPlane(prior.bounds.center-b.center,Vector3.up).normalized:Vector3.back;
            if(dir.sqrMagnitude<.01f)dir=Vector3.back;
            // Use the actual basin surface mesh in XZ, not the old waterfall rectangle or an estimated cap centre.
            var filter=basin.GetComponentInChildren<MeshFilter>(true);
            bool WaterAt(Vector3 p,out float y)
            {
                y=float.NegativeInfinity;
                if(filter==null || filter.sharedMesh==null || !filter.sharedMesh.isReadable)return false;
                var verts=filter.sharedMesh.vertices;var indices=filter.sharedMesh.triangles;
                for(int i=0;i<indices.Length;i+=3)
                {
                    var a=filter.transform.TransformPoint(verts[indices[i]]);
                    var c=filter.transform.TransformPoint(verts[indices[i+1]]);
                    var d=filter.transform.TransformPoint(verts[indices[i+2]]);
                    float det=(c.z-d.z)*(a.x-d.x)+(d.x-c.x)*(a.z-d.z);
                    if(Mathf.Abs(det)<1e-6f)continue;
                    float u=((c.z-d.z)*(p.x-d.x)+(d.x-c.x)*(p.z-d.z))/det;
                    float v=((d.z-a.z)*(p.x-d.x)+(a.x-d.x)*(p.z-d.z))/det;
                    if(u>=0 && v>=0 && u+v<=1)y=Mathf.Max(y,u*a.y+v*c.y+(1-u-v)*d.y);
                }
                return !float.IsNegativeInfinity(y);
            }
            Vector3 shore=b.center;bool sampled=false;
            for(float d=0;d<=Mathf.Max(b.size.x,b.size.z);d+=.15f)
            {
                var p=b.center+dir*d;if(WaterAt(p,out float y)){shore=new Vector3(p.x,y,p.z);sampled=true;}
            }
            if(!sampled)
            {
                float ex=Mathf.Max(.1f,b.extents.x),ez=Mathf.Max(.1f,b.extents.z);
                shore=b.center+dir/Mathf.Sqrt(dir.x*dir.x/(ex*ex)+dir.z*dir.z/(ez*ez));shore.y=b.max.y;
            }
            var start=shore-dir*.36f;start.y=shore.y+.018f;
            Vector3 edge=shore;
            for(float d=0;d<Mathf.Max(main.Bounds.size.x,main.Bounds.size.z);d+=.18f)
            {
                var p=shore+dir*d;if(main.Height(new Vector2(p.x,p.z),out float y))edge=new Vector3(p.x,y,p.z);
                else if(d>1.5f && Vector3.Distance(edge,shore)>.3f)break;
            }
            edge+=dir*.20f;edge.y=Mathf.Min(edge.y-.075f,shore.y-.07f);
            var end=edge+dir*.20f-Vector3.up*Mathf.Clamp(edge.y-main.Bounds.min.y-1,3.5f,10f);
            var data=new SectMesh();SectWaterMesh(data,start,edge,end,1.45f,main);
            var existing=meadow.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name.IndexOf("Lotus",StringComparison.OrdinalIgnoreCase)>=0 &&
                r.sharedMaterial!=null && r.sharedMaterial.shader.name.IndexOf("Waterfall",StringComparison.OrdinalIgnoreCase)>=0).ToArray();
            var flow=SectSave(group,"LotusConnectedSpillway",data,material,created);
            if(flow==null)return false;
            flow.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;flow.receiveShadows=false;
            foreach(var r in existing)HideArt(r);
            var side=Vector3.Cross(Vector3.up,dir);
            for(int i=-1;i<=1;i+=2)
            {
                var p=Vector3.Lerp(shore,edge,.74f)+side*i*.95f;
                if(main.Height(new Vector2(p.x,p.z),out float y))p.y=y;
                PlaceRockV4(scene,cliff,group,p-Vector3.up*.12f,new Vector3(.98f,.72f,1.05f),i*29,rock,false);
            }
            return true;
        }

        static void SectCascade(Transform ocean,Transform group,Cap[] caps,List<string> created)
        {
            var material=SectFlowMaterial(ocean,"Cascade");if(material==null)return;
            var old=ocean.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name.Contains("Cascade_") &&
                r.sharedMaterial!=null && r.sharedMaterial.shader.name.IndexOf("Waterfall",StringComparison.OrdinalIgnoreCase)>=0).ToArray();
            var data=new SectMesh();
            for(int i=0;i<caps.Length-1;i++)
            {
                SectLanding(caps[i],caps[i+1],out var p,out var q);
                var dir=Vector3.ProjectOnPlane(q-p,Vector3.up).normalized;
                if(dir.sqrMagnitude<.01f)continue;
                // Offset from the sand staircase; spill down the outer left side of the terrace.
                var side=Vector3.Cross(Vector3.up,dir)*1.45f;
                SectWaterMesh(data,p-dir*.35f+side,p+dir*.25f+side,q+side,1.15f,caps[i]);
            }
            var rr=SectSave(group,"ConnectedAquaticCascades",data,material,created);
            if(rr!=null){rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;rr.receiveShadows=false;foreach(var r in old)HideArt(r);}
        }

        static void SectWind(Scene scene,Transform sky,Transform group,Transform meadow,Cap main,Cap[] caps,Material rock,List<string> created)
        {
            var steps=new SectMesh();
            SectLanding(main,caps[0],out var first,out var second);SectSteps(steps,first,second,1.8f);
            SectLanding(caps[0],caps[1],out first,out second);SectSteps(steps,first,second,1.65f);
            SectLanding(caps[2],caps[3],out first,out second);SectSteps(steps,first,second,1.65f);
            SectSave(group,"UpperMountainSteps",steps,rock,created);
            var bridge=AssetDatabase.LoadAssetAtPath<GameObject>(DioramaAssetManifest.NormalizedFolder+"/SM_StoneBridge_Arch.prefab");
            var mat=AssetDatabase.LoadAssetAtPath<Material>(DioramaAssetManifest.ImportRoot+"/03_Zone3_SkyAstral/SM_StoneBridge_Arch.mat");
            if(bridge!=null && mat!=null)
            {
                SectLanding(caps[1],caps[2],out var p,out var q);
                var dir=Vector3.ProjectOnPlane(q-p,Vector3.up);float length=dir.magnitude;
                if(length<2f){dir=Vector3.ProjectOnPlane(caps[2].Bounds.center-caps[1].Bounds.center,Vector3.up).normalized*3f;length=3;}
                var old=sky.GetComponentsInChildren<Renderer>(true).Where(r=>
                    r.transform.GetComponentsInParent<Transform>(true).Any(t=>t.name.StartsWith("SM_StoneBridge_Arch",StringComparison.Ordinal) || t.name=="Twin_Bridge_PROXY")).ToArray();
                var mid=(p+q)*.5f;mid.y=Mathf.Min(p.y,q.y)-.08f;
                PlaceRockV4(scene,bridge,group,mid,new Vector3(length+1.1f,1.45f,2.05f),Mathf.Atan2(-dir.z,dir.x)*Mathf.Rad2Deg,mat,false);
                foreach(var r in old)HideArt(r);
            }
            var vista=SectCompoundScene.Root(scene,"07_Zone5_CloudSea_And_Vista");
            var ribbon=vista?.Find("Phase2_CloudSea/Sun arch rising wind")?.GetComponent<LineRenderer>();
            if(ribbon==null)return;
            var gate=SectVisual(meadow,"LM_SunArchway");
            var stops=new List<Vector3>{gate!=null?gate.position+Vector3.up*2.5f:main.Bounds.center+Vector3.up*4f};
            stops.AddRange(caps.Select(c=>new Vector3(c.Bounds.center.x,c.Vertices[c.Triangles[0]].y+1.2f,c.Bounds.center.z)));
            Undo.RecordObject(ribbon,"Compact wind route");ribbon.useWorldSpace=true;
            ribbon.positionCount=(stops.Count-1)*12+1;ribbon.startWidth=.9f;ribbon.endWidth=.42f;
            for(int i=0;i<ribbon.positionCount;i++)
            {
                int s=Math.Min(i/12,stops.Count-2);float t=(i-s*12)/12f;
                ribbon.SetPosition(i,Vector3.Lerp(stops[s],stops[s+1],t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*.75f);
            }
        }

        static void SectDress(Scene scene,Transform meadow,Transform group,Cap main,List<Vector3> path,Material foliageMat)
        {
            var feet=SectMeadowFeet(meadow);feet.Add(DragonYardFootV18(meadow));
            var foliage=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+Models[2]+".obj");
            var tree=AssetDatabase.LoadAssetAtPath<GameObject>(DioramaAssetManifest.NormalizedFolder+"/SM_Tree_Meadow_A.prefab");
            var treeMat=AssetDatabase.LoadAssetAtPath<Material>(DioramaAssetManifest.ImportRoot+"/01_Zone1_Meadow/SM_Tree_Meadow_A.mat");
            var fence=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Dravio/Environment/Models/Diorama_MeadowFence.fbx");
            var used=meadow.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("SM_Tree_Meadow",StringComparison.Ordinal) ||
                t.name.StartsWith("ScenicGreen_",StringComparison.Ordinal) || t.name.StartsWith(Models[2],StringComparison.Ordinal))
                .Where(t=>SectBounds(t,out _,true)).Select(t=>SectBounds(t,out var b,true)?b.center:t.position).ToList();
            bool Clear(Vector3 p,float r)=>!feet.Any(b=>b.Contains(p,r)) &&
                !path.Any(q=>Vector3.ProjectOnPlane(p-q,Vector3.up).magnitude<r+.5f) &&
                !used.Any(q=>Vector3.ProjectOnPlane(p-q,Vector3.up).magnitude<r+1f);
            int trees=0,clumps=0,fences=0;
            var back=Quaternion.Euler(0,DioramaCameraMath.Yaw,0)*Vector3.forward;
            var side=Vector3.Cross(Vector3.up,back);
            foreach(var id in new[]{"LM_GreenhouseTower","LM_SanctuaryCottage"})
            {
                var building=SectVisual(meadow,id);if(tree==null || treeMat==null || !SectBounds(building,out var b,true))continue;
                int placed=0;
                // v18: one backdrop tree per building, sized to the 0.7 buildings, with its whole canopy clear of plots and paths.
                for(int i=0;i<36 && placed<1;i++)
                {
                    var p=b.center+back*(3.4f+(i/9)*1.1f)+side*((i%9-4)*1.2f);
                    if(!main.Height(new Vector2(p.x,p.z),out float y) || !Clear(p,2.4f))continue;
                    p.y=y;float h=(6.5f+.55f*(trees%3))*PlanScaleV18;
                    PlaceRockV4(scene,tree,group,p,new Vector3(4.1f*PlanScaleV18,h,4.1f*PlanScaleV18),trees*137.5f,treeMat,false);
                    used.Add(p);trees++;placed++;
                }
            }
            var rim=SectRim(main);var center=main.Bounds.center;
            for(int i=0;i<rim.Count && clumps<6;i++) // v18: 6 rim clumps (was 16)
            {
                var dir=Vector3.ProjectOnPlane(rim[i]-center,Vector3.up).normalized;
                var p=rim[i]-dir*(.85f+.25f*(i%3));
                if(!main.Height(new Vector2(p.x,p.z),out float y) || !Clear(p,.65f))continue;
                p.y=y;
                if(foliage!=null && foliageMat!=null)
                {
                    float w=1.05f+.16f*(i%3);PlaceRockV4(scene,foliage,group,p,new Vector3(w,.62f,w),i*137.5f,foliageMat,false);
                    used.Add(p);clumps++;
                }
            }
            // v18: no lone rim fences; they fenced nothing and read as clutter.
            if(fence!=null)for(int i=0;i<rim.Count && fences<0;i+=3)
            {
                var dir=Vector3.ProjectOnPlane(rim[i]-center,Vector3.up).normalized;
                var p=rim[i]-dir*1.7f;
                if(!main.Height(new Vector2(p.x,p.z),out float y) || !Clear(p,1.25f))continue;
                p.y=y;var go=(GameObject)PrefabUtility.InstantiatePrefab(fence,scene);
                Undo.RegisterCreatedObjectUndo(go,"Compound wooden fence");go.transform.SetParent(group,true);
                go.transform.rotation=Quaternion.Euler(0,Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg,0);
                if(!SectBounds(go.transform,out var b)){Undo.DestroyObjectImmediate(go);continue;}
                go.transform.localScale*=1.65f/Mathf.Max(.1f,Mathf.Max(b.size.x,b.size.z));
                SectBounds(go.transform,out b);go.transform.position+=p-new Vector3(b.center.x,b.min.y,b.center.z);
                foreach(var c in go.GetComponentsInChildren<Collider>(true))c.enabled=false;
                used.Add(p);fences++;
            }
            Debug.Log($"[Dravio Sect] Additional dressing: {trees} rear trees, {clumps} edge clumps, {fences} fences.");
        }

        static void SectVeils(Scene scene,Cap[] ocean,Cap[] sky,Cap ruins)
        {
            var holder=SectCompoundScene.Root(scene,"10_Progression_Veils");if(holder==null)return;
            void Move(string id,IEnumerable<Cap> caps,float lift)
            {
                var t=holder.Find(id);if(t==null)return;
                var b=caps.First().Bounds;foreach(var c in caps)b.Encapsulate(c.Bounds);
                var center=new Vector3(b.center.x,caps.Max(c=>c.Vertices[c.Triangles[0]].y)+lift,b.center.z);
                SectMove(t,center-t.position);
                var box=t.GetComponent<BoxCollider>();
                if(box!=null)
                {
                    Undo.RecordObject(t,"Fit progression veil");
                    t.localScale=new Vector3(Mathf.Clamp((b.size.x+3)/Mathf.Max(1,box.size.x),.55f,1.5f),
                        t.localScale.y,Mathf.Clamp((b.size.z+3)/Mathf.Max(1,box.size.z),.55f,1.5f));
                }
            }
            Move("Veil_Zone2_Upper",ocean.Take(2),1);Move("Veil_Zone2_Abyss",ocean.Skip(2),1);
            Move("Veil_Zone3_Sky",sky,2);Move("Veil_Zone4_Ruins",new[]{ruins},1);
        }

        [MenuItem("Dravio/Công cụ/Worlds/Apply Sect Compound Layout")]
        static void SectMenuV12()
        {
            if(ApplySectCompoundV12(SceneManager.GetActiveScene()))EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }

        public static bool ApplySectCompoundV12(Scene scene)
        {
            if(!scene.IsValid() || !scene.isLoaded || scene.path!="Assets/Dravio/Scenes/OriginDioramaGameplay.unity" ||
                EditorApplication.isPlayingOrWillChangePlaymode || SectCompoundScene.IsApplied(scene))return false;
            var roots=SectCompoundScene.Zones.Select(n=>SectCompoundScene.Root(scene,n)).ToArray();
            if(roots.Any(t=>t==null))return false;
            var meadow=roots[0];var ocean=roots[1];var sky=roots[2];var ruins=roots[3];
            string[] on={"Coastal_Terrace","Reef_Terrace","Crystal_Abyss"},sn={"Windmill_Island","Twin_Island_Left","Twin_Island_Right","Astral_Island"};
            if(meadow.Find("Main_Plateau")==null || ruins.Find("Ruined_Plateau")==null ||
                on.Any(n=>ocean.Find(n)==null) || sn.Any(n=>sky.Find(n)==null))return false;
            foreach(var slot in DioramaPresentationConfig.Plots)
                if(roots[slot.Zone-1].Find("HabitatPlots_PREVIEW_ONLY/"+slot.Id)==null ||
                    roots[slot.Zone-1].Find(slot.Id+"_Support")==null)
                {Debug.LogWarning("[Dravio Sect] Missing "+slot.Id+" or its support. Layout unchanged.");return false;}
            var cliff=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+Models[1]+".obj");
            var source=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_V4_CliffSculpted.mat");
            var slateSource=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_V7_FacetedSlate.mat");
            if(cliff==null || source==null || slateSource==null){Debug.LogWarning("[Dravio Sect] Terrain art assets missing; layout unchanged.");return false;}
            var created=new List<string>();
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Sect Compound Layout v12");
            try
            {
                Directory.CreateDirectory(".dravio-local");
                const string backup=".dravio-local/OriginDioramaGameplay.before-sect-v12.unity";
                if(!File.Exists(backup) && File.Exists(scene.path))File.Copy(scene.path,backup);
                var main=new Cap(meadow.Find("Main_Plateau"));float y=main.Vertices[main.Triangles[0]].y;
                var center=new Vector3(main.Filter.transform.position.x,y,main.Filter.transform.position.z);
                // Lower, nested terraces. Values relative to the main courtyard, in metres.
                // v17b: measured from the cap and plot-support meshes so every 10-11 m plot support sits on its own
                // tier with no other cap above it, no tier top lies under the main plateau, and same-height sky
                // islands do not overlap. The first v12 values (-23,-2,-5 / -27,-5.5,-13 / -25,-9.5,-20 and
                // 14,4.5,14 / 20,7.5,19 / 27,7.5,20 / 33,11,24) buried PLOT_A02-A04 and S01/S03 in the tier above.
                var ot=new[]{new SectTier(ocean.Find(on[0]),center+new Vector3(-26.5f,-2,-7.5f)),
                    new SectTier(ocean.Find(on[1]),center+new Vector3(-25.5f,-5.5f,-22.5f)),
                    new SectTier(ocean.Find(on[2]),center+new Vector3(-16.5f,-9.5f,-31.5f))};
                var st=new[]{new SectTier(sky.Find(sn[0]),center+new Vector3(14,4.5f,14)),
                    new SectTier(sky.Find(sn[1]),center+new Vector3(21.5f,7.5f,20)),
                    new SectTier(sky.Find(sn[2]),center+new Vector3(31,7.5f,22)),
                    new SectTier(sky.Find(sn[3]),center+new Vector3(38,11,29.5f))};
                // v18: 6 m further south-east (was 27,-4.5,-21) so the ruins no longer sit under the lotus waterfall.
                var rt=new SectTier(ruins.Find("Ruined_Plateau"),center+new Vector3(33,-4.5f,-27));
                SectMoveTiers(ocean,ot,2);SectMoveTiers(sky,st,3);SectMove(ruins,rt.Delta);PlanRuinsGateV18(ruins);
                PlanSkyPortalV18(sky);PlanClearTierPlotsV18(ocean,on);PlanClearTierPlotsV18(sky,sn);
                PlanFlattenTierPlotsV18(ocean,on);PlanRuinsChunksV18(ruins);
                SectShiftLight(scene,"Light_AbyssCrystal",ot[2].Delta);SectShiftLight(scene,"Light_AbyssShrooms",ot[2].Delta);
                SectShiftLight(scene,"Light_AstralPortal",st[3].Delta);
                // v18: fixed island plan (smaller buildings around an open dragon court) instead of the 0.70 radial compaction.
                int moved=SectPlanMeadowV18(scene,meadow,main);
                var aquatic=on.Select(n=>new Cap(ocean.Find(n))).ToArray();
                var upper=sn.Select(n=>new Cap(sky.Find(n))).ToArray();
                var ruin=new Cap(ruins.Find("Ruined_Plateau"));
                PlanShellTopV18(new[]{meadow,ocean},created);
                var mg=Group(meadow,SectCompoundScene.Marker);var og=Group(ocean,SectCompoundScene.Marker);
                var sg=Group(sky,SectCompoundScene.Marker);var rg=Group(ruins,SectCompoundScene.Marker);
                var rock=SectMaterial("WarmRock",source,created);
                var slate=SectMaterial("ColdSlate",slateSource,created,"#47545C");ColorV4(slate,"_TopColor",Hex("#3F5249"));
                var dark=SectMaterial("AbyssRock",source,created,"#0F2342");
                var stone=SectMaterial("SteppingStone",source,created,"#D4C5A1");
                // Broad rock backing hides exposed beige core; the original sculpted cliff layers remain.
                var shell=new SectMesh();SectSkirt(shell,main,Mathf.Min(10,main.Bounds.size.y),.12f);
                foreach(Transform t in meadow)if(t.name.StartsWith("PLOT_M",StringComparison.Ordinal) &&
                    t.name.EndsWith("_Support",StringComparison.Ordinal) && t.GetComponent<MeshFilter>()!=null &&
                    t.GetComponent<MeshRenderer>()!=null && t.GetComponent<MeshRenderer>().enabled)
                {var cap=new Cap(t);SectSideMaterial(cap,rock);SectSkirt(shell,cap,1.6f,.06f);}
                SectSideMaterial(main,rock);SectSave(mg,"ContinuousCourtyardCliff",shell,rock,created);
                var neck=new SectMesh();SectNeck(neck,main,aquatic[0],9.5f);SectNeck(neck,aquatic[0],aquatic[1],8f);
                SectSave(og,"CoastalMountainSpine",neck,rock,created);
                var deep=new SectMesh();SectNeck(deep,aquatic[1],aquatic[2],8f);
                SectSave(og,"AbyssMountainSpine",deep,dark,created);
                var high=new SectMesh();SectNeck(high,main,upper[0],7.6f);
                for(int i=0;i<upper.Length-1;i++)SectNeck(high,upper[i],upper[i+1],6.6f);
                SectSave(sg,"UpperMountainSpine",high,rock,created);
                var low=new SectMesh();SectNeck(low,main,ruin,12);SectSkirt(low,ruin,4.4f,.18f);
                var ring=SectSave(rg,"ColdRuinsConnectedSkirt",low,slate,created);
                SectSideMaterial(ruin,slate);
                // Plot supports outside the meadow still had greybox beige sides: give them the tier's rock.
                foreach(var (zone,side) in new[]{(ocean,rock),(sky,rock)})
                foreach(Transform t in zone)
                    if(t.name.StartsWith("PLOT_",StringComparison.Ordinal) && t.name.EndsWith("_Support",StringComparison.Ordinal) &&
                       t.GetComponent<MeshFilter>()!=null && t.GetComponent<MeshRenderer>()!=null)
                        SectSideMaterial(new Cap(t),t.name=="PLOT_A04_Support"?dark:side);
                var oldCore=ruins.Find(SeamMarker+"/V5_Closed_Ruined_Plateau")?.GetComponent<MeshRenderer>();
                if(oldCore!=null && oldCore.sharedMaterials.Length>1){var mats=oldCore.sharedMaterials;mats[1]=slate;AssignV4(oldCore,mats);}
                if(ring!=null)
                {
                    foreach(var old in new[]{ruins.Find(ScenicMarkerV9),ruins.Find(PolishMarkerV11+"/RuinsRing")})
                    {
                        if(old==null)continue;
                        foreach(Transform t in old)
                            if(t.name.StartsWith(Models[1],StringComparison.Ordinal))
                                foreach(var r in t.GetComponentsInChildren<Renderer>(true))HideArt(r);
                    }
                }
                var mistSource=AssetDatabase.LoadAssetAtPath<Material>("Assets/Dravio/Art/VFX/M_BiomeCloudVeil.mat");
                if(mistSource!=null)
                {
                    var mist=SectMaterial("SeamMist",mistSource,created);
                    SetV4(mist,"_Opacity",.15f);SetV4(mist,"_Drift",.04f);
                    var p=Vector3.Lerp(main.Bounds.center,ruin.Bounds.center,.60f);p.y=ruin.Vertices[ruin.Triangles[0]].y-2.0f;
                    var fog=new SectMesh();float half=5.8f;
                    for(int i=0;i<3;i++)
                    {
                        var c=p+new Vector3(0,i*.45f,0);int a=fog.Add(c+new Vector3(-half,0,-3.5f)),b=fog.Add(c+new Vector3(half,0,-3.5f)),
                            d=fog.Add(c+new Vector3(half,0,3.5f)),e=fog.Add(c+new Vector3(-half,0,3.5f));
                        fog.UV[a]=Vector2.zero;fog.UV[b]=Vector2.right;fog.UV[d]=Vector2.one;fog.UV[e]=Vector2.up;fog.Quad(a,e,d,b);
                    }
                    var r=SectSave(rg,"SoftRuinsSeamMist",fog,mist,created);
                    if(r!=null){r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;}
                }
                var path=SectPaths(meadow,mg,main,stone,created);
                SectLanding(main,aquatic[0],out var p0,out var p1);
                var stairs=new SectMesh();SectSteps(stairs,p0,p1,2.1f);SectSave(og,"StoneStepsToSandTerrace",stairs,stone,created);
                SectWind(scene,sky,sg,meadow,main,upper,stone,created);
                PlanSkyPadsV18(sky,sg);PlanSkyCliffsV18(scene,sky,sg,cliff,rock);PlanAquaticPadsV18(ocean,on);
                SectCascade(ocean,og,aquatic,created);
                bool lotus=SectLotus(scene,meadow,mg,main,cliff,rock,created);
                SectDress(scene,meadow,mg,main,path,AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_"+Models[2]+".mat"));
                BindCherryLodsV11(meadow);
                SectVeils(scene,aquatic,upper,ruin);
                // The actual roots and the same plot IDs remain in the scene. Runtime UI reads moved plot transforms.
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);Undo.CollapseUndoOperations(undo);
                Debug.Log($"[Dravio Sect v12] Connected 4 zones, {moved}/10 planned plot/building placements, lotus={lotus}; backup={backup}. Verify camera, routes and interaction before accepting.");
                return true;
            }
            catch(Exception ex)
            {
                Undo.RevertAllDownToGroup(undo);
                foreach(var path in created)AssetDatabase.DeleteAsset(path);
                Debug.LogError("[Dravio Sect v12] Layout rolled back: "+ex);
                return false;
            }
        }
    }
}
