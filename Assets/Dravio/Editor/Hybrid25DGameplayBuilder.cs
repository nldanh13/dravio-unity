using System;
using System.Linq;
using Dravio.EnvironmentArt;
using Dravio.Editor;
using Dravio.Character;
using Dravio.Platform.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio.EditorTools
{
    internal static class Hybrid25DGameplayBuilder
    {
        const string Source="Assets/Dravio/Scenes/OriginLongTermGameplay.unity";
        internal const string Target="Assets/Dravio/Scenes/OriginHybrid25DGameplay.unity";
        const string Menu="Dravio/Công cụ/Hybrid 2.5D/";
        [MenuItem(Menu+"Open Playable Sanctuary (v19)",priority=12)]
        static void Open()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Source)==null)
            {
                EmberlingModelPipeline.OpenGame();
                if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Source)==null)
                {Debug.LogError("Hybrid v19: original playable sanctuary not built.");return;}
            }
            bool created=false;
            try
            {
                if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Target)==null)
                {
                    if(!AssetDatabase.CopyAsset(Source,Target))throw new InvalidOperationException("Could not copy playable scene");
                    created=true;
                }
                var scene=EditorSceneManager.OpenScene(Target,OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();
                var hosts=roots.SelectMany(r=>r.GetComponentsInChildren<DravioSessionHost>(true)).ToArray();
                var residents=roots.SelectMany(r=>r.GetComponentsInChildren<LivingSanctuaryPresentation>(true)).ToArray();
                var cameras=roots.SelectMany(r=>r.GetComponentsInChildren<Camera>(true)).Where(c=>c.CompareTag("MainCamera")).ToArray();
                if(hosts.Length!=1||residents.Length!=1||cameras.Length!=1)
                    throw new InvalidOperationException("Expected one session host, one living presenter and one main camera");
                var manager=roots.SelectMany(r=>r.GetComponentsInChildren<DragonVisualManager>(true)).FirstOrDefault();
                if(manager==null)
                    throw new InvalidOperationException("No DragonVisualManager in the scene; rebuild with Dravio > Công cụ > Advanced > Rebuild 3D Game Scene");
                // The catalog asset is generated per machine, so a scene copied before it existed keeps a null reference.
                // Pick it up from its fixed path, and run Import Batch Manifest once if it is missing or has no emberling.
                if(!HasEmberling(manager.catalog))
                    manager.catalog=AssetDatabase.LoadAssetAtPath<DragonVisualCatalog>(global::Dravio.Character.Editor.LivingAssetBatchImporter.DragonCatalogPath);
                if(!HasEmberling(manager.catalog))
                {
                    Debug.Log("[Dravio v19] Living dragon catalog missing; running Import Batch Manifest.");
                    global::Dravio.Character.Editor.LivingAssetBatchImporter.RunDefault();
                    manager.catalog=AssetDatabase.LoadAssetAtPath<DragonVisualCatalog>(global::Dravio.Character.Editor.LivingAssetBatchImporter.DragonCatalogPath);
                }
                if(!HasEmberling(manager.catalog))
                    throw new InvalidOperationException("Living dragon catalog has no emberling prefab after Import Batch Manifest; read Assets/Dravio/Character/Imported/unity-import-report.txt (no static dragon fallback).");
                EditorUtility.SetDirty(manager);
                var camera=cameras[0];
                if(!camera.orthographic||camera.GetComponent<SanctuaryCameraFit>()==null)
                    throw new InvalidOperationException("Expected original orthographic camera and navigation framing");
                var world=roots.SelectMany(r=>r.GetComponentsInChildren<Hybrid25DWorld>(true)).FirstOrDefault();
                if(world==null)world=new GameObject("Hybrid 2.5D playable world").AddComponent<Hybrid25DWorld>();
                world.host=hosts[0];
                world.greenhouse=Load("01_Buildings_Core_PNG/BLD_Greenhouse.png");
                world.market=Load("01_Buildings_Core_PNG/BLD_KitchenMarket.png");
                world.hall=Load("01_Buildings_Core_PNG/BLD_SanctuaryHall_Lv1.png");
                world.hall2=Load("01_Buildings_Core_PNG/BLD_SanctuaryHall_Lv2.png");
                world.hall3=Load("01_Buildings_Core_PNG/BLD_SanctuaryHall_Lv3.png");
                world.meadow1=Load("02_Habitats_And_Landmarks_PNG/HAB_Meadow_Lv1.png");
                world.meadow3=Load("02_Habitats_And_Landmarks_PNG/HAB_Meadow_Lv3.png");
                world.cutoutShader=AssetDatabase.LoadAssetAtPath<Shader>(Hybrid25DImport.Root+"Hybrid25DCutout.shader");
                world.nestSilhouettes=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Dravio/Environment/WorldDiorama/Phase1cSilhouettes.json");
                world.nestShader=Shader.Find("Universal Render Pipeline/Lit");
                if(world.greenhouse==null||world.market==null||world.hall==null||world.cutoutShader==null)
                    throw new InvalidOperationException("Hybrid art or shader not imported");
                var directors=roots.SelectMany(r=>r.GetComponentsInChildren<SanctuaryStageDirector>(true)).ToArray();
                if(directors.Length>1)throw new InvalidOperationException("Duplicate stage directors");
                var director=directors.Length==1?directors[0]:new GameObject("Sanctuary Stage Director").AddComponent<SanctuaryStageDirector>();
                director.host=hosts[0];
                GameplayModelAssetRepair.Repair(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("Could not save hybrid scene");
                // Opt-in editor test entry; no change to the default release-scene list or order.
                var list=EditorBuildSettings.scenes.ToList();
                int index=list.FindIndex(s=>s.path==Target);
                if(index<0)list.Add(new EditorBuildSettingsScene(Target,true));else list[index]=new EditorBuildSettingsScene(Target,true);
                EditorBuildSettings.scenes=list.ToArray();
                Debug.Log("[Dravio v19] Playable Origin Hybrid ready. Same session and navigation; release Open Game stays 3D. Press Play to test.");
            }
            catch(Exception ex)
            {
                Debug.LogException(ex);
                if(created)
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                    AssetDatabase.DeleteAsset(Target);
                }
            }
        }
        static bool HasEmberling(DragonVisualCatalog catalog)=>
            catalog!=null&&catalog.entries.Any(e=>e!=null&&e.speciesId=="emberling"&&e.prefab!=null);
        static Sprite Load(string path)=>AssetDatabase.LoadAssetAtPath<Sprite>(Hybrid25DImport.Target(path));
    }
}
