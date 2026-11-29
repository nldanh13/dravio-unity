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
                return ApplyFinalVisualPolish(scene) || repaired;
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
                var mesh = DisplayMesh(renderer);
                if (mesh == null) continue;
                var source = AssetDatabase.GetAssetPath(mesh);
                if (!source.StartsWith(DioramaAssetManifest.ImportRoot + "/", StringComparison.Ordinal) ||
                    !DioramaAssetManifest.TryGet(Path.GetFileNameWithoutExtension(source), out var spec)) continue;
                ++matched;
                if(!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)) ++missingUV;
                ids.Add(spec.Name);
                if (ApplyDisplaySlots(renderer, mesh, DisplayMaterial(spec), preview)) ++repaired;
            }
            if(preview)
                Debug.Log($"[Dravio Art] {scene.name}: {ids.Count}/{DioramaAssetManifest.All.Count} uploaded models, {matched} mesh renderers, {repaired} material bindings repaired, {missingUV} meshes missing UV0.");
            else if(repaired>0)
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            return repaired>0;
        }

        static Mesh DisplayMesh(Renderer renderer)
        {
            if (renderer is SkinnedMeshRenderer skin) return skin.sharedMesh;
            if (renderer is MeshRenderer && renderer.TryGetComponent<MeshFilter>(out var filter))
                return filter.sharedMesh;
            return null;
        }

        static Material DisplayMaterial(DioramaAssetSpec spec)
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
            if(!preview)Undo.RecordObject(renderer,"Apply uploaded model colours");
            renderer.sharedMaterials=Enumerable.Repeat(material,mesh.subMeshCount).ToArray();
            if(!preview && PrefabUtility.IsPartOfPrefabInstance(renderer))
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            return true;
        }
    }
}
