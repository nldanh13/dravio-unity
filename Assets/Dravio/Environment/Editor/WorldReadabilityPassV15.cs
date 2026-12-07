using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dravio.EnvironmentArt;
using Dravio.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio.EnvironmentArt.EditorTools
{
    public static partial class TerrainBeautyPass
    {
        const float CourtGridV15=.70f;
        static bool ReadabilitySceneV15(Scene scene)=>scene.IsValid() && scene.isLoaded &&
            scene.path=="Assets/Dravio/Scenes/OriginDioramaGameplay.unity" && !EditorApplication.isPlayingOrWillChangePlaymode;

        static List<SectFoot> ReadabilityFeetV15(Transform meadow)
        {
            var feet=SectMeadowFeet(meadow);
            bool Dressing(Transform t)=>t.name.StartsWith("SM_Tree_Meadow",StringComparison.Ordinal) ||
                t.name.StartsWith("ScenicGreen_",StringComparison.Ordinal) ||
                t.name.StartsWith("SM_Foliage_EdgeClump",StringComparison.Ordinal) ||
                t.name.IndexOf("Fence",StringComparison.OrdinalIgnoreCase)>=0;
            foreach(var t in meadow.GetComponentsInChildren<Transform>(true))
            {
                if(!Dressing(t) || t.GetComponentsInParent<Transform>(true).Skip(1).Any(Dressing) ||
                    !SectBounds(t,out var b,true))continue;
                bool tree=t.name.StartsWith("SM_Tree",StringComparison.Ordinal)||t.name.StartsWith("ScenicGreen_",StringComparison.Ordinal);
                float k=tree?.32f:.82f;
                feet.Add(new SectFoot(t,b.center,new Vector3(Mathf.Max(.32f,b.extents.x*k),0,Mathf.Max(.32f,b.extents.z*k))));
            }
            return feet;
        }

        static bool CourtClearV15(Cap main,List<SectFoot> feet,Vector3 p,float radius,out float y)
        {
            y=0;
            if(feet.Any(b=>b.Contains(p,radius)) || !main.Height(new Vector2(p.x,p.z),out float h))return false;
            for(int i=0;i<8;i++)
            {
                float angle=i*Mathf.PI/4;
                var q=p+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
                if(!main.Height(new Vector2(q.x,q.z),out float height) || Mathf.Abs(height-h)>.23f)return false;
            }
            y=h;return true;
        }

        static LivingEnvironment LivingV15(Scene scene)=>scene.GetRootGameObjects()
            .SelectMany(g=>g.GetComponentsInChildren<LivingEnvironment>(true)).FirstOrDefault();

        static bool CourtV15(Scene scene,Transform meadow,Transform group,Cap main,Material road,Material branch,List<string> created)
        {
            var feet=ReadabilityFeetV15(meadow);
            var cells=new Dictionary<Vector2Int,Vector3>();
            var wide=new HashSet<Vector2Int>();var b=main.Bounds;float grid=CourtGridV15;
            for(int x=Mathf.FloorToInt(b.min.x/grid);x<=Mathf.CeilToInt(b.max.x/grid);x++)
            for(int z=Mathf.FloorToInt(b.min.z/grid);z<=Mathf.CeilToInt(b.max.z/grid);z++)
            {
                var p=new Vector3(x*grid,0,z*grid);
                if(!CourtClearV15(main,feet,p,.50f,out float y))continue;
                p.y=y;var k=new Vector2Int(x,z);cells[k]=p;
                if(CourtClearV15(main,feet,p,1.10f,out _))wide.Add(k);
            }
            if(wide.Count==0)return false;
            // Prefer the domain's existing central spawn area. The court itself stays grass,
            // never replaces habitat footprints, and is not a new gameplay habitat.
            var locations=LivingV15(scene)?.locations;
            Vector3 preferred=main.Bounds.center;
            if(locations!=null)
            {
                var spawn=locations.SpawnPointsIn("origin_meadow").Where(p=>string.IsNullOrEmpty(p.medium)||p.medium=="ground").ToArray();
                if(spawn.Length>0)preferred=spawn.Select(p=>p.Position).Aggregate(Vector3.zero,(sum,p)=>sum+p)/spawn.Length;
            }
            Vector2Int hub=default;float radius=0;bool found=false;
            for(float r=2.8f;r>=1.6f&&!found;r-=.4f)
            {
                foreach(var k in wide.OrderBy(k=>FlatV14(cells[k]-preferred).sqrMagnitude))
                {
                    var p=cells[k];
                    if(!CourtClearV15(main,feet,p,r+.22f,out _))continue;
                    if(locations!=null && !locations.IsWalkable(p,"origin_meadow"))continue;
                    hub=k;radius=r;found=true;break;
                }
            }
            if(!found)return false;
            var court=Group(group,"DragonCourt");court.position=cells[hub];
            // Two BFS trees share the same hub. Wide corridors are used for main routes;
            // secondary routes can use narrower passages, never diagonally cross an obstacle.
            var dirs=new[]{Vector2Int.right,Vector2Int.left,Vector2Int.up,Vector2Int.down};
            Dictionary<Vector2Int,Vector2Int> Flood(bool primary)
            {
                var prev=new Dictionary<Vector2Int,Vector2Int>{{hub,hub}};
                var queue=new Queue<Vector2Int>();queue.Enqueue(hub);
                while(queue.Count>0)
                {
                    var at=queue.Dequeue();
                    foreach(var d in dirs)
                    {
                        var next=at+d;
                        if(prev.ContainsKey(next) || !cells.ContainsKey(next) || (primary&&!wide.Contains(next)))continue;
                        if(Mathf.Abs(cells[at].y-cells[next].y)>.18f)continue;
                        if(!CourtClearV15(main,feet,(cells[at]+cells[next])*.5f,primary?1.10f:.50f,out _))continue;
                        prev[next]=at;queue.Enqueue(next);
                    }
                }
                return prev;
            }
            var primaryTree=Flood(true);var secondaryTree=Flood(false);
            var mainTiles=new HashSet<Vector2Int>();var branchTiles=new HashSet<Vector2Int>();
            var linked=new List<string>();var failed=new List<string>();
            var front=-(Quaternion.Euler(0,DioramaCameraMath.Yaw,0)*Vector3.forward);
            bool Connect(string id,Vector3 desired,bool primary,float reach)
            {
                var tree=primary?primaryTree:secondaryTree;
                var candidates=tree.Keys.Where(k=>FlatV14(cells[k]-desired).magnitude<=reach)
                    .OrderBy(k=>FlatV14(cells[k]-desired).sqrMagnitude).ToArray();
                if(candidates.Length==0 && primary)return Connect(id,desired,false,reach);
                if(candidates.Length==0){failed.Add(id);return false;}
                var at=candidates[0];var path=primary?mainTiles:branchTiles;
                while(at!=hub)
                {
                    if(FlatV14(cells[at]-cells[hub]).magnitude>=radius-.22f)
                    {
                        path.Add(at);
                        if(primary)foreach(var d in dirs)
                        {
                            var q=at+d;
                            if(cells.ContainsKey(q) && FlatV14(cells[q]-cells[hub]).magnitude>=radius-.25f)path.Add(q);
                        }
                    }
                    at=tree[at];
                }
                linked.Add(id);
                var entry=Group(group,"Approach_"+id);entry.position=cells[candidates[0]];
                return true;
            }
            foreach(var id in new[]{"LM_DragonNest","LM_GreenhouseTower","LM_SunArchway","LM_SanctuaryCottage","SM_Prop_MarketStall","LM_LotusPond"})
            {
                var landmark=id=="LM_LotusPond"?meadow.Find("Landmarks/LM_LotusPond/WaterBasin"):SectVisual(meadow,id);
                if(!SectBounds(landmark,out var bounds,true) && !SectBounds(landmark,out bounds)){failed.Add(id);continue;}
                var foot=feet.FirstOrDefault(x=>x.Owner==landmark);
                var half=foot!=null?foot.Half:bounds.extents;
                float extent=Mathf.Abs(front.x)*half.x+Mathf.Abs(front.z)*half.z;
                var entry=bounds.center+front*(extent+.95f);
                bool primary=id!="SM_Prop_MarketStall"&&id!="LM_LotusPond";
                Connect(id,entry,primary,4.0f);
            }
            int coreCount=linked.Count;
            // Connect the court to the actual lower/upper/ruins landings on the Meadow.
            foreach(var exit in new[]{(zone:1,name:"Coastal_Terrace",id:"Aquatic"),
                (zone:2,name:"Windmill_Island",id:"Sky"),(zone:3,name:"Ruined_Plateau",id:"Ruins")})
            {
                var zone=SectCompoundScene.Root(scene,SectCompoundScene.Zones[exit.zone]);
                var cap=zone?.Find(exit.name);if(cap==null)continue;
                SectLanding(main,new Cap(cap),out var p,out _);
                var inward=FlatV14(main.Bounds.center-p).normalized;
                Connect(exit.id,p+inward*1.0f,true,3.4f);
            }
            // v18: the lotus pond borders the open court, so its own approach is optional.
            bool replaceRoads=coreCount==6 || (coreCount==5 && failed.Contains("LM_LotusPond"));
            var prior=replaceRoads?Array.Empty<Vector3>():PathPointsV13(meadow);
            if(!replaceRoads)
                Debug.LogWarning("[Dravio v15] Only "+coreCount+"/6 building approaches clear; preserved v12 road network and reserved the court. Failed: "+string.Join(", ",failed));
            var ring=new SectMesh();int n=Mathf.Max(12,Mathf.RoundToInt(radius*7));
            for(int i=0;i<n;i++)
            {
                float angle=i*Mathf.PI*2/n;var p=cells[hub]+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
                if(main.Height(new Vector2(p.x,p.z),out float y) &&
                    !prior.Any(q=>FlatV14(q-p).magnitude<.45f))
                {p.y=y+.035f;ring.Stone(p,.33f,.07f,i*137.5f);}
            }
            SectSave(group,"OpenDragonCourtBorder",ring,road,created);
            if(!replaceRoads)return true;
            // Each terrain-conforming tile has its own small grout gap. A 3-cell
            // primary band is about 2.1m wide; narrow branch tiles leave a .9m clear lane.
            SectMesh Tiles(IEnumerable<Vector2Int> keys)
            {
                var mesh=new SectMesh();
                foreach(var k in keys.OrderBy(k=>k.x).ThenBy(k=>k.y))
                {
                    var p=cells[k];float half=grid*.46f;
                    var points=new[]{p+new Vector3(-half,0,-half),p+new Vector3(half,0,-half),
                        p+new Vector3(half,0,half),p+new Vector3(-half,0,half)};
                    bool ok=true;
                    for(int i=0;i<points.Length;i++)
                    {
                        var q=points[i];
                        if(!main.Height(new Vector2(q.x,q.z),out float y)){ok=false;break;}
                        q.y=y+.036f;points[i]=q;
                    }
                    if(!ok)continue;
                    int a=mesh.Add(points[0]),c=mesh.Add(points[1]),d=mesh.Add(points[2]),e=mesh.Add(points[3]);
                    mesh.Quad(a,e,d,c);
                }
                return mesh;
            }
            branchTiles.ExceptWith(mainTiles);
            var r1=SectSave(group,"PrimaryCourtyardRoad",Tiles(mainTiles),road,created);
            var r2=SectSave(group,"SecondaryFootpaths",Tiles(branchTiles),branch,created);
            if(r1==null && r2==null)return false;
            // Keep authored stepping stones when not all exits can be reached; no old mesh
            // is removed until replacement building links are all present.
            RetireV14(meadow.Find(SectCompoundScene.Marker+"/ClosedSteppingStoneNetwork"));
            Debug.Log($"[Dravio v15] Open grass court r={radius:F1}m; {coreCount}/6 buildings, {linked.Count-coreCount}/3 exits; primary {mainTiles.Count}, secondary {branchTiles.Count}. Unlinked: {string.Join(", ",failed)}");
            return true;
        }

        static bool ReduceRuinsV15(Scene scene,Transform meadow,Transform ruins,Transform group,Cap main,Material slate,List<string> created)
        {
            // No plot IDs exist in Zone4. Reduce visual area by 19%, preserving height.
            // Preserve the gate's original dimensions while its base follows the plateau.
            var gate=SectVisual(ruins,"LM_RuinedGates");
            if(gate==null || !SectBounds(gate,out _,true))
            {Debug.LogWarning("[Dravio v15] Ruins gate unavailable; size unchanged.");return false;}
            Undo.RecordObject(ruins,"Reduce ruins foreground footprint");
            ruins.localScale=Vector3.Scale(ruins.localScale,new Vector3(.90f,1f,.90f));
            Undo.RecordObject(gate,"Preserve ruins gate size");
            gate.localScale=Vector3.Scale(gate.localScale,new Vector3(1/.90f,1f,1/.90f));
            if(PrefabUtility.IsPartOfPrefabInstance(gate))PrefabUtility.RecordPrefabInstancePropertyModifications(gate);
            var cap=new Cap(ruins.Find("Ruined_Plateau"));
            var mesh=new SectMesh();ShoulderV14(mesh,main,cap,15.0f,6.5f);
            if(SectSave(group,"RuinsJoinedFoot",mesh,slate,created)==null)
                throw new InvalidDataException("No ruins connection mesh");
            var ocean=SectCompoundScene.Root(scene,SectCompoundScene.Zones[1]);
            var sky=SectCompoundScene.Root(scene,SectCompoundScene.Zones[2]);
            SectVeils(scene,new[]{"Coastal_Terrace","Reef_Terrace","Crystal_Abyss"}.Select(n=>new Cap(ocean.Find(n))).ToArray(),
                new[]{"Windmill_Island","Twin_Island_Left","Twin_Island_Right","Astral_Island"}.Select(n=>new Cap(sky.Find(n))).ToArray(),cap);
            return true;
        }

        public static bool ApplyWorldReadabilityV15(Scene scene)
        {
            if(!ReadabilitySceneV15(scene))return false;
            var meadow=SectCompoundScene.Root(scene,SectCompoundScene.Zones[0]);
            if(meadow?.Find(SectCompoundScene.FusionMarker)==null)return false;
            var ruins=SectCompoundScene.Root(scene,SectCompoundScene.Zones[3]);
            if(ruins==null)return false;
            var source=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_V3_WarmRock.mat");
            var slate=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_V14_RuinsReadable.mat");
            if(source==null || slate==null)return false;
            bool changed=false;
            bool Run(Transform root,string name,Func<Transform,List<string>,bool> action)
            {
                var marker=root.Find(SectCompoundScene.ReadabilityMarker);
                if(marker!=null && marker.Find(name)!=null)return false;
                var created=new List<string>();
                Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("World Readability v15 "+name);
                try
                {
                    Directory.CreateDirectory(".dravio-local");
                    const string backup=".dravio-local/OriginDioramaGameplay.before-readability-v15.unity";
                    if(!File.Exists(backup) && File.Exists(scene.path))File.Copy(scene.path,backup);
                    if(marker==null)marker=Group(root,SectCompoundScene.ReadabilityMarker);
                    var section=Group(marker,name);
                    if(!action(section,created))
                    {Undo.RevertAllDownToGroup(undo);foreach(var p in created)AssetDatabase.DeleteAsset(p);return false;}
                    Undo.CollapseUndoOperations(undo);return true;
                }
                catch(Exception ex)
                {
                    Undo.RevertAllDownToGroup(undo);foreach(var p in created)AssetDatabase.DeleteAsset(p);
                    Debug.LogWarning("[Dravio v15] "+name+" retained previous art: "+ex.Message);return false;
                }
            }
            var main=new Cap(meadow.Find("Main_Plateau"));
            // The camera/readability policy remains active even if no physical
            // courtyard is available. Its section is independent of geometry.
            changed=Run(meadow,"CameraPolicy",(g,c)=>true)||changed;
            changed=Run(meadow,"Courtyard",(g,created)=>
            {
                var road=FusionMatV14("V15_PrimaryRoad",source,created,m=>
                {ColorV4(m,"_BaseColor",Hex("#E4D4AD"));SetV4(m,"_MossCoverage",0);SetV4(m,"_Cull",0);});
                var path=FusionMatV14("V15_SecondaryRoad",source,created,m=>
                {ColorV4(m,"_BaseColor",Hex("#C5B894"));SetV4(m,"_MossCoverage",.12f);SetV4(m,"_Cull",0);});
                return CourtV15(scene,meadow,g,main,road,path,created);
            })||changed;
            changed=Run(ruins,"SmallerFoothill",(g,c)=>ReduceRuinsV15(scene,meadow,ruins,g,main,slate,c))||changed;
            if(changed){AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);}
            return changed;
        }

        // v16: extend the existing approved ground behaviour registry, not a second
        // dragon controller. Every new spot must be in the same canonical habitat,
        // on the authored navigation height, and reachable from an authored spawn.
        public static bool ApplyLivingCourtV16(Scene scene)
        {
            try{return ApplyLivingCourtCoreV16(scene);}
            catch(Exception ex)
            {
                Debug.LogWarning("[Dravio v16] Navigation validation unavailable: "+ex.Message);
                return false;
            }
        }

        static bool ApplyLivingCourtCoreV16(Scene scene)
        {
            if(!ReadabilitySceneV15(scene))return false;
            var meadow=SectCompoundScene.Root(scene,SectCompoundScene.Zones[0]);
            var court=meadow?.Find(SectCompoundScene.ReadabilityMarker+"/Courtyard/DragonCourt");
            if(court==null || meadow.Find(SectCompoundScene.LivingCourtMarker)!=null)return false;
            var environment=LivingV15(scene);var registry=environment?.interactions;var data=registry?.data;
            var locations=environment?.locations;
            if(registry==null || data==null || locations==null || locations.zoneId!="origin")return false;
            var main=new Cap(meadow.Find("Main_Plateau"));
            var feet=ReadabilityFeetV15(meadow);
            var navigation=new SanctuaryNavigationSurface(locations);
            var newPoints=new List<SanctuaryLivingData.InteractionPoint>();
            var old=data.interactionPoints??Array.Empty<SanctuaryLivingData.InteractionPoint>();
            var spawns=locations.SpawnPointsIn("origin_meadow").Where(p=>string.IsNullOrEmpty(p.medium)||p.medium=="ground").ToArray();
            bool Clear(Vector3 p)=>CourtClearV15(main,feet,p,.46f,out float y) && Mathf.Abs(y-p.y)<=.12f;
            foreach(var kind in new[]{"rest","stargaze","inspect_rune"})
            {
                var template=old.FirstOrDefault(p=>p!=null && p.habitatId=="origin_meadow" && p.kind==kind &&
                    !p.requiresSwim && !p.requiresFly);
                if(template==null)continue;
                Vector3 target=court.position,preferred=court.position;
                if(kind=="inspect_rune")
                {
                    var gate=SectVisual(meadow,"LM_SunArchway");
                    if(!SectBounds(gate,out var b,true))continue;
                    var entry=meadow.Find(SectCompoundScene.ReadabilityMarker+"/Courtyard/Approach_LM_SunArchway");
                    if(entry==null)continue;
                    preferred=entry.position;target=b.center;
                }
                bool found=false;Vector3 spot=default;
                for(int ring=0;ring<=5 && !found;ring++)
                for(int i=0;i<12;i++)
                {
                    float angle=(i*30f+ring*17f)*Mathf.Deg2Rad;
                    var p=preferred+new Vector3(Mathf.Cos(angle)*ring*.45f,0,Mathf.Sin(angle)*ring*.45f);
                    if(!locations.TryGroundHeight(p,out float y))continue;p.y=y;
                    if(!Clear(p) || !navigation.Clear(p,"origin_meadow",NavigationMedium.Ground) ||
                        newPoints.Any(x=>FlatV14(x.Position-p).magnitude<1.0f))continue;
                    if(!spawns.Any(sp=>Clear(sp.Position) && navigation.Clear(sp.Position,"origin_meadow",NavigationMedium.Ground) &&
                        navigation.Plan(sp.Position,p,"origin_meadow",NavigationMedium.Ground,Clear).Success))continue;
                    spot=p;found=true;break;
                }
                if(!found)continue;
                var item=JsonUtility.FromJson<SanctuaryLivingData.InteractionPoint>(JsonUtility.ToJson(template));
                item.id="origin_meadow.court_v16_"+kind;item.medium="ground";
                item.x=spot.x;item.y=spot.y;item.z=spot.z;
                if(kind=="rest")target=spot;
                else if(kind=="stargaze")target=spot+new Vector3(0,5,2);
                item.targetX=target.x;item.targetY=target.y;item.targetZ=target.z;
                var dir=FlatV14(target-spot);item.yaw=dir.sqrMagnitude>.001f?Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg:template.yaw;
                item.capacity=1;
                newPoints.Add(item);
            }
            if(newPoints.Count==0)
            {
                Debug.LogWarning("[Dravio v16] No court interaction spot passed canonical navigation and terrain checks; existing dragon activity retained.");
                return false;
            }
            string assetPath=null;
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();
            try
            {
                var clone=UnityEngine.Object.Instantiate(data);clone.name="LivingCourt_v16";
                clone.interactionPoints=old.Where(p=>p!=null && !newPoints.Any(n=>n.id==p.id)).Concat(newPoints).ToArray();
                assetPath=AssetDatabase.GenerateUniqueAssetPath(Folder+"/LivingCourt_v16.asset");
                AssetDatabase.CreateAsset(clone,assetPath);
                Undo.RecordObject(registry,"Add validated court activity points");registry.data=clone;
                if(PrefabUtility.IsPartOfPrefabInstance(registry))PrefabUtility.RecordPrefabInstancePropertyModifications(registry);
                Group(meadow,SectCompoundScene.LivingCourtMarker);
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);Undo.CollapseUndoOperations(undo);
                Debug.Log("[Dravio v16] Added "+newPoints.Count+" reachable same-habitat activity points. Domain movement, travel and unlocks unchanged.");
                return true;
            }
            catch(Exception e)
            {
                Undo.RevertAllDownToGroup(undo);if(assetPath!=null)AssetDatabase.DeleteAsset(assetPath);
                Debug.LogWarning("[Dravio v16] Court activity unchanged: "+e.Message);return false;
            }
        }
    }
}
