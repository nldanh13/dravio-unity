using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio.EnvironmentArt.EditorTools
{
    public static partial class WorldDioramaSilhouettePreviewBuilder
    {
        // The replacement art stays inside its realm so unlock/visibility rules continue to work.
        public static bool ApplyUploadedModels(Scene scene)
        {
            Transform Zone(string name)=>scene.GetRootGameObjects().First(g=>g.name==name).transform;
            var meadow=Zone("03_Zone1_OriginMeadow");
            const string marker="UploadedLandmarks_v1";
            if(meadow.Find(marker)!=null)
            {
                bool repaired=RepairDisplayMaterials(scene);
                bool polished=ApplyFinalVisualPolish(scene);
                return ApplyAstralPlacementV3(scene) || polished || repaired;
            }
            var ocean=Zone("04_Zone2_AquaticAbyss");
            var sky=Zone("05_Zone3_SkyAstral");
            var ruins=Zone("06_Zone4_RuinedPlateau");
            var modules=meadow.Find("Phase3_Modules");
            var finish=modules?.Find("MeadowFinish");
            if(finish==null)throw new InvalidDataException("Missing Phase 3 layout. Use the 3D scene rebuild command with backup.");
            var models=new Dictionary<string,GameObject>();
            string Prefab(string id)=>DioramaAssetManifest.NormalizedFolder+"/"+id+".prefab";
            if(DioramaAssetManifest.All.Any(s=>AssetDatabase.LoadAssetAtPath<GameObject>(Prefab(s.Name))==null))
                Dravio.EditorTools.DravioPrefabNormalizer.NormalizeAll();
            foreach(var spec in DioramaAssetManifest.All)
                models.Add(spec.Name,AssetDatabase.LoadAssetAtPath<GameObject>(Prefab(spec.Name)) ?? throw new FileNotFoundException(Prefab(spec.Name)));

            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            var used=new HashSet<string>();
            try
            {
                // Colliders and transforms on the old layout remain available for game and VFX bindings.
                void Hide(Renderer r)
                {
                    Undo.RecordObject(r,"Swap diorama renderer"); r.enabled=false;
                }
                void Put(string id,Transform parent,Vector3 foot,Quaternion rotation,Vector3 limits)
                {
                    var go=(GameObject)PrefabUtility.InstantiatePrefab(models[id],scene);
                    Undo.RegisterCreatedObjectUndo(go,"Place "+id);
                    go.transform.SetParent(parent,true);
                    var b=VisibleBounds(go);
                    float k=Mathf.Min(limits.x/Mathf.Max(.001f,b.size.x),limits.y/Mathf.Max(.001f,b.size.y),limits.z/Mathf.Max(.001f,b.size.z));
                    go.transform.localScale*=k;
                    go.transform.rotation=rotation;
                    b=VisibleBounds(go);
                    go.transform.position+=foot-new Vector3(b.center.x,b.min.y,b.center.z);
                    foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=false;
                    AssignDisplayMaterial(go,id);
                    used.Add(id);
                }
                void Swap(string id,Transform target,Transform parent,Vector3? envelope=null)
                {
                    if(target==null)throw new InvalidDataException("Missing anchor for "+id);
                    var old=target.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled).Cast<Renderer>()
                        .Concat(target.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r=>r.enabled)).ToArray();
                    if(old.Length==0)throw new InvalidDataException("Missing visible geometry for "+id);
                    var b=old[0].bounds; foreach(var r in old)b.Encapsulate(r.bounds);
                    var foot=new Vector3(b.center.x,b.min.y,b.center.z);
                    Put(id,parent,foot,target.rotation,envelope??b.size);
                    foreach(var r in old)Hide(r);
                }
                Transform[] Instances(Transform parent,string file)=>parent.Cast<Transform>().Where(t=>t.gameObject.activeSelf &&
                    string.Equals(Path.GetFileName(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)),file,StringComparison.Ordinal)).ToArray();
                void SwapInstances(string id,Transform holder,string file,Transform realm)
                {
                    foreach(var x in Instances(holder,file))Swap(id,x,realm);
                }
                Transform L(Transform zone,string name)=>zone.Find("Landmarks/"+name);
                Swap("LM_DragonNest",L(meadow,"LM_DragonNest"),meadow);
                SwapInstances("LM_SanctuaryCottage",finish,"Diorama_CottagePainted.fbx",meadow);
                SwapInstances("LM_GreenhouseTower",modules,"Diorama_Greenhouse.fbx",meadow);
                SwapInstances("LM_SunArchway",modules,"SM_ENV_Gate_Ancient.prefab",meadow);
                // The gate model has its own carved sun: drop the old emissive emblem of the section 11 patch (white block under bloom).
                foreach(var t in meadow.GetComponentsInChildren<Transform>(true).Where(t=>t!=null && t.name==SanctuarySceneCleanup.RetiredSunEmblem).ToArray())
                    Undo.DestroyObjectImmediate(t.gameObject);
                SwapInstances("SM_Tree_CherryBlossom",finish,"Diorama_Canopy.fbx",meadow);
                SwapInstances("SM_Tree_Meadow_A",modules,"Diorama_Canopy.fbx",meadow);
                Swap("SM_Prop_MarketStall",meadow.Find(SpecPatchMarker+"/SM_Prop_MarketStall"),meadow);
                Swap("SM_Prop_PondPierPavilion",meadow.Find(SpecPatchMarker+"/LotusShoreDeck"),meadow,new Vector3(3.8f,3,3.2f));
                foreach(Transform plot in meadow.Find("HabitatPlots_PREVIEW_ONLY"))
                    Swap("PF_HabitatPlot_Meadow",plot,plot,new Vector3(5.8f,.6f,5.8f));
                Swap("LM_MangroveDock",L(ocean,"LM_MangroveDock"),ocean);
                Swap("LM_CrystalShrine",L(ocean,"LM_CrystalShrine"),ocean);
                SwapInstances("SM_Coral_Cluster",modules,"SM_ENV_Ocean_Coral_Branch.prefab",ocean);
                var abyss=L(ocean,"LM_CrystalShrine").position;
                Put("SM_GlowMushroom_Cluster",ocean,abyss+new Vector3(-2,0,1),Quaternion.identity,new Vector3(2,1.8f,2));
                Swap("LM_AstralPortal",L(sky,"LM_AstralPortal"),sky);
                Swap("SM_Prop_WindmillSail",L(sky,"LM_WindmillOutpost"),sky,new Vector3(4,6,4));
                Swap("SM_StoneBridge_Arch",sky.Find("Twin_Bridge_PROXY"),sky,new Vector3(5,2.2f,2.8f));
                Swap("LM_RuinedGates",L(ruins,"LM_RuinedGates"),ruins);
                SwapInstances("SK_Emberling_Red",modules,"EmberlingLivingVisual.prefab",meadow);
                SwapInstances("SK_Dragon_AzureBaby",finish,"DRG_droplet_Unstaged_LODs.fbx",meadow);
                Put("SK_Dragon_WaterAbyss",ocean,abyss+new Vector3(2.7f,0,-1),Quaternion.identity,new Vector3(3.5f,2.2f,3.5f));
                if(used.Count!=models.Count)throw new InvalidDataException("Missing placements: "+string.Join(", ",models.Keys.Where(k=>!used.Contains(k))));
                var done=Child(meadow,marker,Vector3.zero);
                Undo.RegisterCreatedObjectUndo(done.gameObject,"Finish model import");
                ApplyFinalVisualPolish(scene);
                ApplyAstralPlacementV3(scene);
                Undo.CollapseUndoOperations(group);
                return true;
            }
            catch { Undo.RevertAllDownToGroup(group); throw; }
        }

        // Applies to both a freshly generated world and a previously imported gameplay scene.
        // The marker prevents multiplying the scales every time Open Game is used.
        static bool ApplyFinalVisualPolish(Scene scene)
        {
            Transform Root(string name)=>scene.GetRootGameObjects().FirstOrDefault(g=>g.name==name)?.transform;
            var meadow=Root("03_Zone1_OriginMeadow");
            var sky=Root("05_Zone3_SkyAstral");
            var ruins=Root("06_Zone4_RuinedPlateau");
            if(meadow==null || sky==null || ruins==null)return false;
            const string marker="FinalVisualPolish_v1";
            if(meadow.Find(marker)!=null)return false;
            var gate=ruins.Find("LM_RuinedGates");
            var portal=sky.Find("LM_AstralPortal");
            var plateau=ruins.Find("Ruined_Plateau")?.GetComponent<MeshRenderer>();
            var bridge=meadow.Find("Phase3_CloseupFixes/LotusBridge");
            if(gate==null || portal==null || plateau==null)
            {
                Debug.LogWarning("[Dravio Art] Final polish: missing uploaded gate, portal or ruin plateau; no changes applied.");
                return false;
            }
            var shader=Shader.Find("Dravio/Diorama/SG_Dravio_StylizedSurface");
            if(shader==null){Debug.LogWarning("[Dravio Art] Final polish: missing surface shader.");return false;}
            string materialPath=DioramaAssetManifest.ImportRoot+"/04_Zone4_RuinedPlateau/M_RuinsMossSlate.mat";
            var stone=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(stone==null)
            {
                stone=new Material(shader){name="M_RuinsMossSlate"};
                AssetDatabase.CreateAsset(stone,materialPath);
            }
            stone.SetColor("_BaseColor",new Color32(0x47,0x54,0x5C,255));
            stone.SetColor("_TopColor",new Color32(0x3F,0x52,0x49,255));
            if(stone.HasProperty("_MossCoverage"))stone.SetFloat("_MossCoverage",1f);
            if(stone.HasProperty("_BaseMap"))stone.SetTexture("_BaseMap",Texture2D.whiteTexture);
            EditorUtility.SetDirty(stone);
            AssetDatabase.SaveAssetIfDirty(stone);

            void Enlarge(Transform t,float factor)
            {
                var before=VisibleBounds(t.gameObject);
                var foot=new Vector3(before.center.x,before.min.y,before.center.z);
                Undo.RecordObject(t,"Final polish landmark scale");
                t.localScale*=factor;
                var after=VisibleBounds(t.gameObject);
                t.position+=foot-new Vector3(after.center.x,after.min.y,after.center.z);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
            Undo.RecordObject(plateau,"Moss slate plateau");
            plateau.sharedMaterials=Enumerable.Repeat(stone,plateau.sharedMaterials.Length).ToArray();
            Enlarge(gate,1.8f);
            float height=VisibleBounds(portal.gameObject).size.y;
            if(height<.01f)throw new InvalidDataException("Astral portal has no measurable geometry");
            // Aim for 10.5 m, with the requested 5–7x range as the default for the undersized model.
            float factor=10.5f/Mathf.Max(.001f,height);
            Enlarge(portal,factor);
            if(factor<5f || factor>7f)Debug.LogWarning($"[Dravio Art] Portal required {factor:F2}x to reach 10.5m (height takes priority).");
            if(bridge!=null)Undo.DestroyObjectImmediate(bridge.gameObject);
            var done=Child(meadow,marker,Vector3.zero);
            Undo.RegisterCreatedObjectUndo(done.gameObject,"Final visual polish");
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            return true;
        }


        // Upgrade existing scenes without changing the approved scale or plot anchors.
        static bool ApplyAstralPlacementV3(Scene scene)
        {
            var meadow=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="03_Zone1_OriginMeadow")?.transform;
            var sky=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="05_Zone3_SkyAstral")?.transform;
            const string marker="AstralPlacement_v3";
            if(meadow==null || sky==null || meadow.Find("FinalVisualPolish_v1")==null || sky.Find(marker)!=null)return false;
            var portal=sky.Find("LM_AstralPortal");var island=sky.Find("Astral_Island");
            var mf=island!=null?island.GetComponent<MeshFilter>():null;
            if(portal==null || mf==null || mf.sharedMesh==null)return false;
            var vertices=mf.sharedMesh.vertices.Select(p=>island.TransformPoint(p)).ToArray();
            var indices=mf.sharedMesh.GetTriangles(0);if(indices.Length<3)return false;
            bool Height(Vector2 p,out float h)
            {
                h=float.NegativeInfinity;
                for(int i=0;i<indices.Length;i+=3)
                {
                    var a=vertices[indices[i]];var b=vertices[indices[i+1]];var c=vertices[indices[i+2]];
                    float d=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);
                    if(Mathf.Abs(d)<1e-7f)continue;
                    float x=((b.z-c.z)*(p.x-c.x)+(c.x-b.x)*(p.y-c.z))/d;
                    float z=((c.z-a.z)*(p.x-c.x)+(a.x-c.x)*(p.y-c.z))/d;
                    if(x>=-.0001f && z>=-.0001f && x+z<=1.0001f)h=Mathf.Max(h,x*a.y+z*b.y+(1-x-z)*c.y);
                }
                return !float.IsNegativeInfinity(h);
            }
            var body=VisibleBounds(portal.gameObject);if(body.size.y<.01f)return false;
            var feet=new List<Vector3>();
            foreach(var f in portal.GetComponentsInChildren<MeshFilter>(true))
            {
                if(f.sharedMesh==null || !f.sharedMesh.isReadable)continue;
                foreach(var v in f.sharedMesh.vertices)
                {var p=f.transform.TransformPoint(v);if(p.y<=body.min.y+body.size.y*.16f)feet.Add(p);}
            }
            Bounds foot=body;
            if(feet.Count>0){foot=new Bounds(feet[0],Vector3.zero);foreach(var p in feet)foot.Encapsulate(p);}
            var old=new Vector2(foot.center.x,foot.center.z);
            var half=new Vector2(Mathf.Max(.6f,foot.extents.x),Mathf.Max(.6f,foot.extents.z));
            var capCenter=indices.Select(i=>vertices[i]).Aggregate(Vector3.zero,(sum,p)=>sum+p)/indices.Length;
            var plots=new List<Rect>();var holder=sky.Find("HabitatPlots_PREVIEW_ONLY");
            if(holder!=null)foreach(Transform plot in holder)
            {
                var rs=plot.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled).ToArray();
                if(rs.Length==0)continue;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
                if(Mathf.Abs(b.center.y-body.min.y)<5f)plots.Add(Rect.MinMaxRect(b.min.x-.3f,b.min.z-.3f,b.max.x+.3f,b.max.z+.3f));
            }
            float Overlap(Rect a,Rect b)=>Mathf.Max(0,Mathf.Min(a.xMax,b.xMax)-Mathf.Max(a.xMin,b.xMin))*Mathf.Max(0,Mathf.Min(a.yMax,b.yMax)-Mathf.Max(a.yMin,b.yMin));
            float Score(Vector2 p,out float y,out int outside,out float overlap)
            {
                outside=0;overlap=0;y=0;int hit=0;
                for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
                {if(Height(p+new Vector2(x*half.x,z*half.y),out float h)){y+=h;hit++;}else outside++;}
                if(hit==0)return float.PositiveInfinity;y/=hit;
                var rect=Rect.MinMaxRect(p.x-half.x,p.y-half.y,p.x+half.x,p.y+half.y);
                foreach(var plot in plots)overlap+=Overlap(rect,plot);
                return outside*7f+overlap*18f+Vector2.Distance(p,old)*.65f;
            }
            Vector2 best=old;float bestScore=Score(old,out float bestY,out int bestOutside,out float bestOverlap);
            var center=new Vector2(capCenter.x,capCenter.z);
            for(int ix=-12;ix<=12;ix++)for(int iz=-12;iz<=12;iz++)
            {
                var p=center+new Vector2(ix*.5f,iz*.5f);
                if(!Height(p,out _))continue;
                float score=Score(p,out float y,out int outside,out float overlap);
                if(score<bestScore){best=p;bestScore=score;bestY=y;bestOutside=outside;bestOverlap=overlap;}
            }
            if(float.IsInfinity(bestScore))return false;
            var shader=Shader.Find("Dravio/Diorama/SG_Dravio_StylizedSurface");if(shader==null)return false;
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Astral placement v3");
            try
            {
                bool supportNeeded=bestOutside>0 && bestOverlap<.05f;
                float raise=supportNeeded?.28f:.06f;
                Undo.RecordObject(portal,"Ground astral portal");
                portal.position+=new Vector3(best.x-old.x,bestY+raise-body.min.y,best.y-old.y);
                PrefabUtility.RecordPrefabInstancePropertyModifications(portal);
                var done=Child(sky,marker,Vector3.zero);Undo.RegisterCreatedObjectUndo(done.gameObject,"Astral placement v3");
                if(supportNeeded)
                {
                    string folder=DioramaAssetManifest.ImportRoot+"/03_Zone3_SkyAstral";
                    string matPath=folder+"/M_AstralSupport_v3.mat";
                    var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if(mat==null){mat=new Material(shader);AssetDatabase.CreateAsset(mat,matPath);}
                    mat.SetColor("_BaseColor",new Color32(139,137,119,255));mat.SetColor("_TopColor",new Color32(171,166,145,255));
                    mat.SetFloat("_MossCoverage",.14f);EditorUtility.SetDirty(mat);
                    var v=new List<Vector3>();var tri=new List<int>();
                    var ring=new[]{new Vector2(-1,-.82f),new Vector2(-.82f,-1),new Vector2(.82f,-1),new Vector2(1,-.82f),new Vector2(1,.82f),new Vector2(.82f,1),new Vector2(-.82f,1),new Vector2(-1,.82f)};
                    for(int row=0;row<3;row++)foreach(var q in ring)
                    {
                        float k=row==0?1:row==1?1.02f:.72f;
                        v.Add(done.InverseTransformPoint(new Vector3(best.x+q.x*(half.x+.1f)*k,bestY+raise-(row==0?0:row==1?.38f:1.5f),best.y+q.y*(half.y+.1f)*k)));
                    }
                    int top=v.Count;v.Add(done.InverseTransformPoint(new Vector3(best.x,bestY+raise,best.y)));
                    int bottom=v.Count;v.Add(done.InverseTransformPoint(new Vector3(best.x,bestY+raise-1.5f,best.y)));
                    for(int i=0;i<8;i++)
                    {
                        int j=(i+1)%8;tri.AddRange(new[]{top,j,i,bottom,16+i,16+j});
                        for(int row=0;row<2;row++){int a=row*8+i,b=row*8+j;tri.AddRange(new[]{a,a+8,b+8,a,b+8,b});}
                    }
                    var mesh=new Mesh{name="AstralSupport_v3"};mesh.SetVertices(v);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
                    AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(folder+"/AstralSupport_v3.asset"));
                    var support=Child(done,"Astral support",Vector3.zero);Undo.RegisterCreatedObjectUndo(support.gameObject,"Astral support");
                    support.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;support.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
                }
                if(bestOverlap>=.05f)Debug.LogWarning($"[Dravio Art] Astral portal retains {bestOverlap:F2} m2 estimated plot overlap; review the close-up. No plot was moved.");
                else Debug.Log($"[Dravio Art] Astral placement v3: moved {Vector2.Distance(best,old):F2} m, outside samples {bestOutside}/9, height unchanged.");
                AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);Undo.CollapseUndoOperations(undo);return true;
            }
            catch{Undo.RevertAllDownToGroup(undo);throw;}
        }

        [InitializeOnLoadMethod]
        static void RegisterDisplayMaterialCheck()
        {
            EditorApplication.playModeStateChanged -= CheckDioramaOnPlay;
            EditorApplication.playModeStateChanged += CheckDioramaOnPlay;
        }

        static void CheckDioramaOnPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path == Dravio.EditorTools.DioramaGameplayBuilder.Target)
                InspectDisplayMeshes(scene, true);
        }

        static bool RepairDisplayMaterials(Scene scene) => InspectDisplayMeshes(scene, false);

        // Identify the mesh by its source asset, including unpacked or renamed scene instances.
        static bool InspectDisplayMeshes(Scene scene, bool preview)
        {
            int matched = 0, repaired = 0, missingUV = 0;
            var ids = new HashSet<string>();
            foreach (var root in scene.GetRootGameObjects())
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                // V11 mushrooms deliberately use a local emissive material, not the ordinary display atlas.
                if(IsV11AbyssGlow(renderer.transform))continue;
                // Retired LODs and hidden legacy art are not display repairs. They may
                // intentionally have different materials after the GLB cherry migration.
                if(!renderer.enabled || !renderer.gameObject.activeInHierarchy)continue;
                var mesh = DisplayMesh(renderer);
                if (mesh == null) continue;
                var source = AssetDatabase.GetAssetPath(mesh);
                if (!source.StartsWith(DioramaAssetManifest.ImportRoot + "/", StringComparison.Ordinal) ||
                    !DioramaAssetManifest.TryGet(Path.GetFileNameWithoutExtension(source), out var spec)) continue;
                ++matched;
                if(!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)) ++missingUV;
                ids.Add(spec.Name);
                if (ApplyDisplaySlots(renderer, mesh, DisplayMaterial(spec,!preview), preview)) ++repaired;
            }
            if(preview)
                Debug.Log($"[Dravio Art] {scene.name}: {ids.Count}/{DioramaAssetManifest.All.Count} uploaded models, {matched} mesh renderers, {repaired} material bindings need repair (read-only), {missingUV} meshes missing UV0.");
            else if(repaired>0)
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            return repaired>0;
        }

        static bool IsV11AbyssGlow(Transform t)
        {
            for(;t!=null;t=t.parent)if(t.name=="V11_AbyssMushrooms")return true;
            return false;
        }

        static Mesh DisplayMesh(Renderer renderer)
        {
            if (renderer is SkinnedMeshRenderer skin) return skin.sharedMesh;
            if (renderer is MeshRenderer && renderer.TryGetComponent<MeshFilter>(out var filter))
                return filter.sharedMesh;
            return null;
        }

        static Material DisplayMaterial(DioramaAssetSpec spec,bool allowWrite=true)
        {
            string id=spec.Name;
            var path=$"{DioramaAssetManifest.ImportRoot}/{spec.Folder}/{id}.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            string texturePath=Path.ChangeExtension(path,null)+"_BaseColor.jpg";
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if(texture==null)
            {
                Debug.LogWarning("[Dravio Art] Unity could not load texture: "+texturePath);
                return null;
            }
            if(material==null)
            {
                // The prefab normalizer creates native Unity materials in this folder.
                var generated=DioramaAssetManifest.NormalizedFolder+"/M_"+id+"_0.mat";
                material=AssetDatabase.LoadAssetAtPath<Material>(generated);
                if(material==null)
                {
                    Debug.LogWarning("[Dravio Art] Neither display material could be loaded: "+path+" or "+generated);
                    return null;
                }
            }
            if(!material.HasProperty("_BaseMap"))
            {
                Debug.LogWarning("[Dravio Art] Material has no _BaseMap: "+AssetDatabase.GetAssetPath(material));
                return null;
            }
            if(material.GetTexture("_BaseMap")!=texture)
            {
                // Play-mode diagnostics must never dirty a shared project material.
                if(!allowWrite || EditorApplication.isPlaying)return material;
                material.SetTexture("_BaseMap",texture);
                EditorUtility.SetDirty(material);
                if(!EditorApplication.isPlaying)AssetDatabase.SaveAssetIfDirty(material);
            }
            return material;
        }

        static bool AssignDisplayMaterial(GameObject instance,string id)
        {
            if(!DioramaAssetManifest.TryGet(id,out var spec))return false;
            var material=DisplayMaterial(spec);
            bool changed=false;
            foreach(var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                var mesh=DisplayMesh(renderer);
                if(mesh!=null) changed |= ApplyDisplaySlots(renderer,mesh,material,false);
            }
            return changed;
        }

        static bool ApplyDisplaySlots(Renderer renderer,Mesh mesh,Material material,bool preview)
        {
            if(material==null || mesh.subMeshCount==0)return false;
            var slots=renderer.sharedMaterials;
            if(slots.Length==mesh.subMeshCount && slots.All(m=>m==material))return false;
            if(preview)return true; // count only, do not write runtime or persistent state
            Undo.RecordObject(renderer,"Apply uploaded model colours");
            renderer.sharedMaterials=Enumerable.Repeat(material,mesh.subMeshCount).ToArray();
            if(!preview && PrefabUtility.IsPartOfPrefabInstance(renderer))
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            return true;
        }
    }
}
