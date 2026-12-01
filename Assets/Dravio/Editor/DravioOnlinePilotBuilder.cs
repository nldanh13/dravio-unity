using System;
using System.IO;
using System.Linq;
using Dravio.Character;
using Dravio.EnvironmentArt;
using Dravio.EnvironmentArt.EditorTools;
using Dravio.Platform.Unity;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio.EditorTools
{
    /// <summary>Builds an isolated native Online alpha scene from the existing scenery preview.
    /// Never copies a local GameSession or changes the normal 3D game scene/build list.</summary>
    public static class DravioOnlinePilotBuilder
    {
        public const string Target="Assets/Dravio/Scenes/OriginOnlineAlpha.unity";
        const string Catalog="Assets/Dravio/Character/Data/DragonVisualCatalog.asset";
        const string Locations="Assets/Dravio/Environment/Data/OriginSanctuaryLocations.asset";
        [MenuItem("Dravio/Online/Open Online Alpha")]
        static void Open()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(!OnlineClientSetup.Configured()){OnlineClientSetup.Open();Debug.LogWarning("[Dravio Online] Configure the public client key first.");return;}
            if(Ensure())Debug.Log("[Dravio Online] Press Play to enter the native Seoul alpha.");
        }
        static T[] Components<T>(Scene scene) where T:Component
            =>scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Where(c=>c!=null).ToArray();
        static string ObjectPath(Component c)
        {
            if(c==null)return "(missing)";
            string path=c.name;
            for(var parent=c.transform.parent;parent!=null;parent=parent.parent)path=parent.name+"/"+path;
            return path+" ["+c.gameObject.scene.name+"]";
        }
        static string Describe<T>(T[] items) where T:Component
            =>items.Length==0?"(none)":string.Join("; ",items.Select(c=>ObjectPath(c)));
        static bool HasLegacy(Scene scene)
        {
            var hosts=Components<DravioSessionHost>(scene);
            var huds=Components<FantasyPreviewUI>(scene);
            var living=Components<LivingSanctuaryPresentation>(scene);
            if(hosts.Length+huds.Length+living.Length==0)return false;
            Debug.LogError("[Dravio Online] Refusing legacy gameplay. Hosts: "+Describe(hosts)+"; HUD: "+Describe(huds)+"; Living: "+Describe(living));
            return true;
        }
        static Camera MainCamera(Scene scene)
            =>Components<Camera>(scene).FirstOrDefault(c=>c.enabled&&c.gameObject.activeInHierarchy&&c.CompareTag("MainCamera")&&!c.orthographic);
        static bool Validate(Scene scene)
        {
            if(!scene.IsValid()||!scene.isLoaded){Debug.LogError("[Dravio Online] Scene is not loaded.");return false;}
            if(HasLegacy(scene))return false;
            var pilots=Components<OnlineSanctuaryPilot>(scene);
            var managers=Components<DragonVisualManager>(scene);
            if(pilots.Length!=1||managers.Length!=1)
            {
                Debug.LogError("[Dravio Online] "+scene.path+": expected exactly one pilot and manager. Found pilots="+pilots.Length+" ("+Describe(pilots)+"), managers="+managers.Length+" ("+Describe(managers)+"). Active scene="+SceneManager.GetActiveScene().path);
                return false;
            }
            var pilot=pilots[0];var manager=managers[0];
            if(pilot.visuals!=manager||manager.catalog==null||pilot.locations==null||!pilot.gameObject.activeInHierarchy||!pilot.enabled||!manager.gameObject.activeInHierarchy||!manager.enabled)
            {
                Debug.LogError("[Dravio Online] Invalid component links at "+ObjectPath(pilot)+": linked="+(pilot.visuals==manager)+", catalog="+(manager.catalog!=null)+", locations="+(pilot.locations!=null)+", pilotActive="+pilot.isActiveAndEnabled+", managerActive="+manager.isActiveAndEnabled);
                return false;
            }
            if(!EditorUtility.IsPersistent(manager.catalog)||!EditorUtility.IsPersistent(pilot.locations)||
                AssetDatabase.GetAssetPath(manager.catalog)!=Catalog||AssetDatabase.GetAssetPath(pilot.locations)!=Locations)
            {
                Debug.LogError("[Dravio Online] Unexpected serialized asset paths. Catalog="+AssetDatabase.GetAssetPath(manager.catalog)+"; locations="+AssetDatabase.GetAssetPath(pilot.locations));
                return false;
            }
            if(MainCamera(scene)==null){Debug.LogError("[Dravio Online] Expected an enabled perspective MainCamera in "+scene.path);return false;}
            return true;
        }
        [MenuItem("Dravio/Online/Validate Online Alpha scene")]
        static void ValidateMenu()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=Target){Debug.LogWarning("[Dravio Online] Open Online Alpha first.");return;}
            if(Validate(scene))Debug.Log("[Dravio Online] Scene validation passed.");
        }
        [MenuItem("Dravio/Online/Rebuild Online Alpha (keep backup)")]
        static void Rebuild()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
            if(!OnlineClientSetup.Configured()){OnlineClientSetup.Open();return;}
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Target)!=null)
            {
                if(!EditorUtility.DisplayDialog("Dravio Online","Tạo lại scene Online? Scene hiện tại sẽ được giữ nguyên dưới tên backup.","Tạo lại","Hủy"))return;
                if(SceneManager.GetActiveScene().path==Target)
                {
                    string source=WorldDioramaSilhouettePreviewBuilder.FullWorldScenePath;
                    if(AssetDatabase.LoadAssetAtPath<SceneAsset>(source)!=null)EditorSceneManager.OpenScene(source,OpenSceneMode.Single);
                    else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                }
                string backup=AssetDatabase.GenerateUniqueAssetPath(Target.Replace(".unity","_backup_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss")+".unity"));
                string error=AssetDatabase.MoveAsset(Target,backup);
                if(!string.IsNullOrEmpty(error)){Debug.LogError("[Dravio Online] Could not preserve backup: "+error);return;}
                Debug.Log("[Dravio Online] Previous scene preserved at "+backup);
            }
            if(Ensure())Debug.Log("[Dravio Online] Rebuilt. Press Play.");
        }
        // OpenScene(Single) is the Editor operation that selects the new scene.
        // Do not call SetActiveScene again or rely on its boolean return in Edit Mode.
        static bool OpenLoadedSingle(string path,out Scene scene)
        {
            var opened=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
            scene=SceneManager.GetActiveScene();
            if(scene.IsValid()&&scene.isLoaded&&scene.path==path)return true;
            // Some Editor callbacks/scene handles may change during the open. Resolve by path.
            var loaded=SceneManager.GetSceneByPath(path);
            var setup=EditorSceneManager.GetSceneManagerSetup();
            var state=string.Join("; ",setup.Select(x=>x.path+" loaded="+x.isLoaded+" active="+x.isActive));
            Debug.LogError("[Dravio Online] Could not open active scene "+path+". Returned valid="+opened.IsValid()+", loaded="+opened.isLoaded+", path="+opened.path+"; resolved loaded="+loaded.isLoaded+"; active="+scene.path+"; editor setup="+state);
            return false;
        }
        static bool Ensure()
        {
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Target)!=null)
            {
                if(OpenLoadedSingle(Target,out var existing)&&Validate(existing))return true;
                Debug.LogError("[Dravio Online] Existing generated scene is invalid. Use Dravio > Online > Rebuild Online Alpha (keep backup).");
                return false;
            }
            // Only preflight paths before switching scenes. Do not retain UnityEngine.Object
            // references across OpenScene, asset imports or preview generation.
            if(AssetDatabase.LoadAssetAtPath<DragonVisualCatalog>(Catalog)==null||
                AssetDatabase.LoadAssetAtPath<SanctuaryLocationData>(Locations)==null)
            {Debug.LogError("[Dravio Online] Import current game model/location assets first (Dravio > Open Game). Required: "+Catalog+" and "+Locations);return false;}
            if(!WorldDioramaSilhouettePreviewBuilder.EnsureFullWorld())return false;
            string source=WorldDioramaSilhouettePreviewBuilder.FullWorldScenePath;
            var original=SceneManager.GetActiveScene();
            if(original.path!=source||original.isDirty){Debug.LogError("[Dravio Online] Preview is not the saved active source scene.");return false;}
            // Work in a separate scene asset from the beginning. Preview source is never modified by Online cleanup.
            string working=AssetDatabase.GenerateUniqueAssetPath(Target.Replace(".unity","_building.unity"));
            bool installed=false;
            try
            {
                // Save an explicit Unity scene copy, then synchronously import the new asset.
                // No preview objects are changed until the copy is actually loaded.
                if(!EditorSceneManager.SaveScene(original,working,true)){Debug.LogError("[Dravio Online] Could not save preview scene copy.");return false;}
                AssetDatabase.ImportAsset(working,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
                if(AssetDatabase.LoadAssetAtPath<SceneAsset>(working)==null){Debug.LogError("[Dravio Online] Working scene import failed: "+working);return false;}
                if(!OpenLoadedSingle(working,out var scene))return false;
                Debug.Log("[Dravio Online] Working scene opened: "+scene.path);
                if(HasLegacy(scene))return false;
                foreach(var root in scene.GetRootGameObjects())
                    if(root.name=="00_Systems_PREVIEW_ONLY"||root.name=="09_Dragons_And_Navigation_PLACEHOLDERS")
                        UnityEngine.Object.DestroyImmediate(root);
                // Strip only known Online/visual driver components in the disposable preview copy.
                // Do not delete scenery roots, materials, prefab assets, save data or legacy gameplay.
                var oldPilots=Components<OnlineSanctuaryPilot>(scene);
                var oldManagers=Components<DragonVisualManager>(scene);
                foreach(var c in oldPilots){Debug.Log("[Dravio Online] Removing preview pilot: "+ObjectPath(c));UnityEngine.Object.DestroyImmediate(c);}
                foreach(var c in oldManagers){Debug.Log("[Dravio Online] Removing preview visual manager: "+ObjectPath(c));UnityEngine.Object.DestroyImmediate(c);}
                var camera=MainCamera(scene);
                if(camera==null){Debug.LogError("[Dravio Online] Expected enabled perspective MainCamera.");return false;}
                var go=new GameObject("Dravio Server Online");
                if(go.scene!=scene)
                {
                    UnityEngine.Object.DestroyImmediate(go);
                    Debug.LogError("[Dravio Online] Editor created the controller outside the working scene. Exit Prefab Mode, then reopen Online Alpha.");
                    return false;
                }
                go.SetActive(true);
                var manager=go.AddComponent<DragonVisualManager>();
                var pilot=go.AddComponent<OnlineSanctuaryPilot>();
                if(manager==null||pilot==null){Debug.LogError("[Dravio Online] Could not attach C# components. Check the FIRST red Console error (script import/compilation).");return false;}
                // Reload persistent assets only AFTER opening the working scene, cleanup,
                // and creating components. The earlier scene/import may unload native objects.
                var catalog=AssetDatabase.LoadAssetAtPath<DragonVisualCatalog>(Catalog);
                var locations=AssetDatabase.LoadAssetAtPath<SanctuaryLocationData>(Locations);
                if(catalog==null||locations==null)
                {
                    Debug.LogError("[Dravio Online] Reload after scene open failed. Catalog="+(catalog!=null)+" at "+Catalog+"; locations="+(locations!=null)+" at "+Locations);
                    return false;
                }
                if(!EditorUtility.IsPersistent(catalog)||!EditorUtility.IsPersistent(locations))
                {Debug.LogError("[Dravio Online] Catalog and locations must be persistent project assets.");return false;}
                manager.enabled=true;manager.viewCamera=camera;
                pilot.enabled=true;pilot.visuals=manager;
                // Serialize asset references through the Editor API so they survive save/reopen.
                var managerProperties=new SerializedObject(manager);
                var pilotProperties=new SerializedObject(pilot);
                var catalogProperty=managerProperties.FindProperty(nameof(DragonVisualManager.catalog));
                var locationsProperty=pilotProperties.FindProperty(nameof(OnlineSanctuaryPilot.locations));
                if(catalogProperty==null||locationsProperty==null)
                {Debug.LogError("[Dravio Online] Expected serialized asset reference fields are missing.");return false;}
                catalogProperty.objectReferenceValue=catalog;
                locationsProperty.objectReferenceValue=locations;
                managerProperties.ApplyModifiedPropertiesWithoutUndo();
                pilotProperties.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(manager);EditorUtility.SetDirty(pilot);EditorSceneManager.MarkSceneDirty(scene);
                Debug.Log("[Dravio Online] Reloaded asset links: catalog="+(manager.catalog!=null)+", locations="+(pilot.locations!=null));
                if(!Validate(scene)||!EditorSceneManager.SaveScene(scene))return false;
                // Reopen the saved working scene and verify serialization, not merely in-memory links.
                if(!OpenLoadedSingle(working,out scene)||!Validate(scene))return false;
                if(!OpenLoadedSingle(source,out _))return false;
                if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Target)!=null){Debug.LogError("[Dravio Online] Target appeared during generation; refusing overwrite.");return false;}
                string error=AssetDatabase.MoveAsset(working,Target);
                if(!string.IsNullOrEmpty(error)){Debug.LogError("[Dravio Online] Could not install generated scene: "+error);return false;}
                installed=true;
                if(!OpenLoadedSingle(Target,out var final)||!Validate(final))return false;
                Debug.Log("[Dravio Online] Created and validated "+Target);
                return true;
            }
            catch(Exception e){Debug.LogException(e);return false;}
            finally
            {
                // Clean up only this attempt's generated asset, never an existing user scene or backup.
                if(!installed&&AssetDatabase.LoadAssetAtPath<SceneAsset>(working)!=null)
                {
                    if(SceneManager.GetSceneByPath(working).isLoaded)EditorSceneManager.OpenScene(source,OpenSceneMode.Single);
                    if(!SceneManager.GetSceneByPath(working).isLoaded)AssetDatabase.DeleteAsset(working);
                    else Debug.LogWarning("[Dravio Online] Preserved temporary scene because it is still loaded: "+working);
                }
            }
        }
        [MenuItem("Dravio/Online/Build Online Alpha (Windows)")]
        static void Windows()=>BuildMenu(BuildTarget.StandaloneWindows64,"exe");
        [MenuItem("Dravio/Online/Build Online Alpha (Android APK)")]
        static void Android()=>BuildMenu(BuildTarget.Android,"apk");
        static void BuildMenu(BuildTarget target,string ext)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(!BuildPipeline.IsBuildTargetSupported(target==BuildTarget.Android?BuildTargetGroup.Android:BuildTargetGroup.Standalone,target))
            {Debug.LogError("[Dravio Online] Install the Unity build support module first.");return;}
            string folder=Path.GetFullPath("Builds/OnlineAlpha");Directory.CreateDirectory(folder);
            string path=EditorUtility.SaveFilePanel("Dravio Online Alpha",folder,"DravioOnline",ext);
            if(string.IsNullOrEmpty(path))return;
            Build(target,path);
        }
        public static bool Build(BuildTarget target,string path)
        {
            path=Path.GetFullPath(path);
            if(path.StartsWith(Path.GetFullPath(Application.dataPath)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))return false;
            if(target!=BuildTarget.Android&&target!=BuildTarget.StandaloneWindows64)return false;
            if(!path.EndsWith(target==BuildTarget.Android?".apk":".exe",StringComparison.OrdinalIgnoreCase))return false;
            if(!OnlineClientSetup.Configured()){Debug.LogError("[Dravio Online] Configure the Seoul publishable client key before building.");return false;}
            if(!Ensure())return false;
            string product=PlayerSettings.productName,appId=PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            bool oldBundle=EditorUserBuildSettings.buildAppBundle,oldCustom=PlayerSettings.Android.useCustomKeystore;
            try
            {
                PlayerSettings.productName="Dravio Online Alpha";
                if(target==BuildTarget.Android)
                {
                    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.dravio.onlinealpha");
                    EditorUserBuildSettings.buildAppBundle=false;PlayerSettings.Android.useCustomKeystore=false;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Target},locationPathName=path,target=target,options=BuildOptions.Development});
                bool ok=result.summary.result==BuildResult.Succeeded;
                Debug.Log("[Dravio Online] Development build "+result.summary.result+"; errors: "+result.summary.totalErrors);
                return ok;
            }
            finally
            {
                PlayerSettings.productName=product;
                if(target==BuildTarget.Android)
                {
                    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,appId);
                    EditorUserBuildSettings.buildAppBundle=oldBundle;PlayerSettings.Android.useCustomKeystore=oldCustom;
                }
            }
        }
    }
}
