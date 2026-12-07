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
        public const string Target="Assets/Dravio/Scenes/OriginOnlineGame.unity";
        const string Recipe="uo7-open-game-mobile-rendering-tropical-v21";
        const string Catalog="Assets/Dravio/Character/Data/DragonVisualCatalog.asset";
        const string Locations="Assets/Dravio/Environment/Data/OriginSanctuaryLocations.asset";
        [MenuItem("Dravio/Open Game",priority=0)]
        [MenuItem("Dravio/Online/Open Online Alpha")]
        public static void Open()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(!OnlineClientSetup.Configured()){OnlineClientSetup.Open();Debug.LogWarning("[Dravio Online] Configure the public client key first.");return;}
            if(Ensure()){RegisterOnlineBuildScene();Debug.Log("[Dravio Online] Open Game is the server-backed 3D game. Press Play.");}
        }
        static void RegisterOnlineBuildScene()
        {
            var scenes=new[]{new EditorBuildSettingsScene(Target,true)}
                .Concat(EditorBuildSettings.scenes.Where(x=>x.path!=Target).Select(x=>new EditorBuildSettingsScene(x.path,false))).ToArray();
            EditorBuildSettings.scenes=scenes;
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
            if(hosts.Length+huds.Length+living.Length+Components<SanctuaryDomainPreview>(scene).Length+Components<DragonCarePreview>(scene).Length+Components<SanctuaryStageDirector>(scene).Length+Components<ConnectedWorldController>(scene).Length==0)return false;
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
            if(Components<AudioListener>(scene).Count(l=>l.isActiveAndEnabled)!=1){Debug.LogError("[Dravio Online] Expected one active AudioListener.");return false;}
            var quality=Components<DravioQualityController>(scene);
            if(quality.Length!=1||!quality[0].isActiveAndEnabled||!quality[0].Configured||quality[0].GetComponent<OnlineShadowBudget>()==null){Debug.LogError("[Dravio Online] Missing Online quality profiles or shadow controller.");return false;}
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
                    string source=DioramaGameplayBuilder.Target;
                    if(AssetDatabase.LoadAssetAtPath<SceneAsset>(source)!=null)EditorSceneManager.OpenScene(source,OpenSceneMode.Single);
                    else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                }
                string backup=AssetDatabase.GenerateUniqueAssetPath(Target.Replace(".unity","_backup_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss")+".unity"));
                string error=AssetDatabase.MoveAsset(Target,backup);
                if(!string.IsNullOrEmpty(error)){Debug.LogError("[Dravio Online] Could not preserve backup: "+error);return;}
                Debug.Log("[Dravio Online] Previous scene preserved at "+backup);
            }
            if(Ensure()){RegisterOnlineBuildScene();Debug.Log("[Dravio Online] Rebuilt. Press Play.");}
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
            // One authored source: the normal Open Game diorama, including its latest layout passes.
            if(!DravioQualityTierTools.EnsureOnlineTiers()){Debug.LogError("[Dravio Online] Cannot prepare Online URP profiles.");return false;}
            if(!DioramaGameplayBuilder.EnsureBuilt())return false;
            string source=DioramaGameplayBuilder.Target;
            var original=SceneManager.GetActiveScene();
            if(original.path!=source||original.isDirty)
            {Debug.LogError("[Dravio Online] Expected saved Open Game source scene.");return false;}
            if(AssetDatabase.LoadAssetAtPath<DragonVisualCatalog>(Catalog)==null||
                AssetDatabase.LoadAssetAtPath<SanctuaryLocationData>(Locations)==null)
            {Debug.LogError("[Dravio Online] Missing canonical game model/location assets.");return false;}
            string fingerprint=Recipe+":"+AssetDatabase.GetAssetDependencyHash(source);
            bool existing=AssetDatabase.LoadAssetAtPath<SceneAsset>(Target)!=null;
            if(existing)
            {
                if(OpenLoadedSingle(Target,out var old))
                {
                    var pilots=Components<OnlineSanctuaryPilot>(old);
                    if(pilots.Length==1&&pilots[0].sourceFingerprint==fingerprint&&Validate(old))return true;
                }
                if(!OpenLoadedSingle(source,out original))return false;
            }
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
                // Remove whole known local-only gameplay roots. Never simply disable a host:
                // Unity can call Awake on disabled behaviours and the host opens a local save there.
                var local=new System.Collections.Generic.HashSet<GameObject>();
                void Mark(Component c){if(c!=null)local.Add(c.transform.root.gameObject);}
                foreach(var c in Components<DravioSessionHost>(scene))Mark(c);
                foreach(var c in Components<FantasyPreviewUI>(scene))Mark(c);
                foreach(var c in Components<LivingSanctuaryPresentation>(scene))Mark(c);
                foreach(var c in Components<SanctuaryDomainPreview>(scene))Mark(c);
                foreach(var c in Components<DragonCarePreview>(scene))Mark(c);
                foreach(var c in Components<SanctuaryStageDirector>(scene))Mark(c);
                foreach(var c in Components<ConnectedWorldController>(scene))Mark(c);
                foreach(var root in scene.GetRootGameObjects())
                    if(root.name=="00_Systems_PREVIEW_ONLY"||root.name=="09_Dragons_And_Navigation_PLACEHOLDERS")local.Add(root);
                foreach(var root in local)
                {
                    // Fail closed if authoring topology changes; don't remove island or camera roots.
                    if(root.name.StartsWith("0",StringComparison.Ordinal)&&root.name!="00_Systems_PREVIEW_ONLY"&&root.name!="09_Dragons_And_Navigation_PLACEHOLDERS" ||
                        root.GetComponentsInChildren<Camera>(true).Length>0)
                    {Debug.LogError("[Dravio Online] Local gameplay is mixed with scenery/camera at "+root.name+". Separate the root in the source scene.");return false;}
                }
                foreach(var root in local)
                {Debug.Log("[Dravio Online] Excluding local-only root "+root.name);UnityEngine.Object.DestroyImmediate(root);}
                if(HasLegacy(scene))return false;
                foreach(var c in Components<OnlineSanctuaryPilot>(scene))UnityEngine.Object.DestroyImmediate(c);
                foreach(var c in Components<DragonVisualManager>(scene))UnityEngine.Object.DestroyImmediate(c);
                foreach(var c in Components<DravioQualityController>(scene))UnityEngine.Object.DestroyImmediate(c);
                foreach(var c in Components<OnlineShadowBudget>(scene))UnityEngine.Object.DestroyImmediate(c);
                // Static hero models are decoration in previews, not server-owned residents.
                foreach(var root in scene.GetRootGameObjects())
                    foreach(var t in root.GetComponentsInChildren<Transform>(true))
                        if(t.name=="SK_Emberling_Red"||t.name=="SK_Dragon_AzureBaby"||t.name=="SK_Dragon_WaterAbyss")t.gameObject.SetActive(false);
                var camera=MainCamera(scene);
                if(camera==null){Debug.LogError("[Dravio Online] Expected enabled perspective MainCamera.");return false;}
                var island=camera.GetComponent<IslandCamera>();
                if(island==null)island=camera.gameObject.AddComponent<IslandCamera>();
                island.showAnchorButtons=false;
                // Retain exactly one listener in the derived scene. No listener on a disabled/hidden root.
                foreach(var l in Components<AudioListener>(scene))l.enabled=false;
                var listener=camera.GetComponent<AudioListener>();
                if(listener==null)listener=camera.gameObject.AddComponent<AudioListener>();
                listener.enabled=true;
                var go=new GameObject("Dravio Server Online");
                if(go.scene!=scene)
                {
                    UnityEngine.Object.DestroyImmediate(go);
                    Debug.LogError("[Dravio Online] Editor created the controller outside the working scene. Exit Prefab Mode, then reopen Online Alpha.");
                    return false;
                }
                go.SetActive(true);
                var quality=go.AddComponent<DravioQualityController>();
                quality.low=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(DravioQualityTierTools.OnlinePath(DravioQualityTier.Low));
                quality.medium=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(DravioQualityTierTools.OnlinePath(DravioQualityTier.Medium));
                quality.high=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(DravioQualityTierTools.OnlinePath(DravioQualityTier.High));
                quality.restoreOnDestroy=true;
                EditorUtility.SetDirty(quality);
                go.AddComponent<OnlineShadowBudget>();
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
                pilot.enabled=true;pilot.visuals=manager;pilot.sourceFingerprint=fingerprint;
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
                string backup=null;
                if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Target)!=null)
                {
                    if(!existing){Debug.LogError("[Dravio Online] Target appeared during generation; refusing overwrite.");return false;}
                    backup=AssetDatabase.GenerateUniqueAssetPath(Target.Replace(".unity","_backup_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss")+".unity"));
                    string moved=AssetDatabase.MoveAsset(Target,backup);
                    if(!string.IsNullOrEmpty(moved)){Debug.LogError("[Dravio Online] Could not preserve previous scene: "+moved);return false;}
                }
                string error=AssetDatabase.MoveAsset(working,Target);
                if(!string.IsNullOrEmpty(error))
                {
                    if(backup!=null){string restore=AssetDatabase.MoveAsset(backup,Target);if(!string.IsNullOrEmpty(restore))Debug.LogError("[Dravio Online] Previous scene retained at "+backup);}
                    Debug.LogError("[Dravio Online] Could not install generated scene: "+error);return false;
                }
                installed=true;
                if(!OpenLoadedSingle(Target,out var final)||!Validate(final))return false;
                RegisterOnlineBuildScene();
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
