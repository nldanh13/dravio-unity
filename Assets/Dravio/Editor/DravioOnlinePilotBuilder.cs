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
        static bool Validate(Scene scene)
        {
            var roots=scene.GetRootGameObjects();
            if(roots.SelectMany(r=>r.GetComponentsInChildren<DravioSessionHost>(true)).Any()||
                roots.SelectMany(r=>r.GetComponentsInChildren<FantasyPreviewUI>(true)).Any()||
                roots.SelectMany(r=>r.GetComponentsInChildren<LivingSanctuaryPresentation>(true)).Any())
            {Debug.LogError("[Dravio Online] Refusing scene with local gameplay components.");return false;}
            var pilots=roots.SelectMany(r=>r.GetComponentsInChildren<OnlineSanctuaryPilot>(true)).ToArray();
            var managers=roots.SelectMany(r=>r.GetComponentsInChildren<DragonVisualManager>(true)).ToArray();
            if(pilots.Length!=1||managers.Length!=1||pilots[0].visuals!=managers[0]||managers[0].catalog==null||pilots[0].locations==null||!pilots[0].gameObject.activeInHierarchy||!pilots[0].enabled)
            {Debug.LogError("[Dravio Online] Expected one enabled Online controller with one valid visual manager and locations.");return false;}
            var camera=roots.SelectMany(r=>r.GetComponentsInChildren<Camera>(true)).FirstOrDefault(c=>c.enabled&&c.gameObject.activeInHierarchy&&c.CompareTag("MainCamera"));
            if(camera==null||camera.orthographic){Debug.LogError("[Dravio Online] Expected perspective MainCamera.");return false;}
            return true;
        }
        static bool Ensure()
        {
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Target)!=null)
                return Validate(EditorSceneManager.OpenScene(Target,OpenSceneMode.Single));
            var catalog=AssetDatabase.LoadAssetAtPath<DragonVisualCatalog>(Catalog);
            var locations=AssetDatabase.LoadAssetAtPath<SanctuaryLocationData>(Locations);
            if(catalog==null||locations==null){Debug.LogError("[Dravio Online] Import the current game model/location assets first (Dravio > Open Game).");return false;}
            if(!WorldDioramaSilhouettePreviewBuilder.EnsureFullWorld())return false;
            // Modify only an in-memory scene, save as a new asset after all checks.
            // On failure reopen the untouched source rather than leave a broken generated scene.
            string source=WorldDioramaSilhouettePreviewBuilder.FullWorldScenePath;
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=source||scene.isDirty)return false;
            try
            {
                foreach(var root in scene.GetRootGameObjects())
                    if(root.name=="00_Systems_PREVIEW_ONLY"||root.name=="09_Dragons_And_Navigation_PLACEHOLDERS")
                        UnityEngine.Object.DestroyImmediate(root);
                var camera=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>(true)).FirstOrDefault(c=>c.enabled&&c.gameObject.activeInHierarchy&&c.CompareTag("MainCamera"));
                if(camera==null||camera.orthographic){Debug.LogError("[Dravio Online] Expected perspective MainCamera.");return false;}
                var go=new GameObject("Dravio Server Online");
                var manager=go.AddComponent<DragonVisualManager>();manager.catalog=catalog;manager.viewCamera=camera;
                var pilot=go.AddComponent<OnlineSanctuaryPilot>();pilot.visuals=manager;pilot.locations=locations;
                if(!Validate(scene)||!EditorSceneManager.SaveScene(scene,Target,true))return false;
                return Validate(EditorSceneManager.OpenScene(Target,OpenSceneMode.Single));
            }
            finally
            {
                if(SceneManager.GetActiveScene().path==source)EditorSceneManager.OpenScene(source,OpenSceneMode.Single);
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
