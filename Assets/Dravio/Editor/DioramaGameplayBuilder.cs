using System;
using Dravio.Editor;
using Dravio.EnvironmentArt;
using Dravio.EnvironmentArt.EditorTools;
using Dravio.Platform.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Dravio.EditorTools
{
    /// <summary>
    /// Dravio &gt; Open Game: the playable game inside the 3D diorama. Builds once, then reopens, OriginDioramaGameplay.unity:
    /// a copy of the 2D gameplay scene (session, save, HUD, dragons, food, build mode all unchanged) with the finished diorama
    /// merged in. The old island's art is hidden (its location data, colliders and interaction points stay, so dragons keep
    /// walking where they did: that area lies on the diorama's main plateau at y = 0). The camera becomes perspective, which
    /// switches the runtime to Diorama 3D (<see cref="DioramaPresentationConfig"/>): IslandCamera anchors, habitat plots on the
    /// diorama slots, realm travel as camera moves, cloud veils driven by <see cref="SanctuaryStageDirector"/>.
    /// The 2D scene is kept: Dravio &gt; Công cụ &gt; Legacy Previews &gt; Open 2D Game (old).
    /// </summary>
    internal static class DioramaGameplayBuilder
    {
        const string Title="Dravio · Local Development (not Online)";
        internal const string Target="Assets/Dravio/Scenes/OriginDioramaGameplay.unity";
        const string Legacy="Assets/Dravio/Scenes/OriginLongTermGameplay.unity";
        static readonly string[] PreviewOnlyRoots={"00_Systems_PREVIEW_ONLY","02_Camera_Rig","09_Dragons_And_Navigation_PLACEHOLDERS"};
        static readonly string[] OldArtRoots={"Origin Sanctuary - Environment","Origin Sanctuary - Living Environment"};
        static readonly string[] OldLookRoots={"Warm Sun","U1.4 Local scene post-processing"};

        [MenuItem("Dravio/Công cụ/Legacy Previews/Open Local Development Game", priority = 100)]
        static void OpenGame()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode){EditorUtility.DisplayDialog(Title,"Dừng Play Mode trước rồi bấm lại.","OK");return;}
            // Fresh checkouts do not contain the generated audio bank. Build it once,
            // without replacing any user-authored bank or invoking private mixer APIs.
            if(AssetDatabase.LoadAssetAtPath<Dravio.Audio.SanctuaryAudioBank>(LivingWorldAudioBuilder.BankPath)==null)
            {
                try { LivingWorldAudioBuilder.BuildBank(); }
                catch(Exception e){Debug.LogWarning("[Dravio Audio] Could not build the audio bank: "+e.Message);}
            }
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Target)!=null)
            {
                if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    var existing=EditorSceneManager.OpenScene(Target,OpenSceneMode.Single);
                    DravioReleaseBuilder.RegisterBuildScenes();
                    try
                    {
                        bool changed=UpgradeLayout(existing);
                        if(changed && !EditorSceneManager.SaveScene(existing))
                            Debug.LogError("Could not save updated 3D game scene.");
                    }
                    catch(Exception e){Debug.LogException(e);}
                }
                return;
            }
            if(!Build())
            {
                if(EditorUtility.DisplayDialog(Title,"Chưa dựng được game 3D (xem Console). Mở bản 2D cũ để chơi tạm?","Mở bản 2D","Thôi"))
                    EmberlingModelPipeline.OpenGame();
                return;
            }
            DravioReleaseBuilder.RegisterBuildScenes();
            if(EditorUtility.DisplayDialog(Title,"Đã dựng game trong thế giới 3D và lưu ở\n"+Target+"\nTừ giờ Open Game mở thẳng scene này.\n\nBấm Play ngay?","Play","Để sau"))
                EditorApplication.EnterPlaymode();
        }

        /// <summary>
        /// Release builds: makes sure <see cref="Target"/> exists and is up to date (builds it the first time, applies the
        /// uploaded models otherwise), with no dialog. Leaves the 3D game scene open. False (with a log) on failure.
        /// </summary>
        internal static bool EnsureBuilt()
        {
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Target)==null)
                return Build() && SectCompoundScene.IsApplied(SceneManager.GetActiveScene());
            var scene=EditorSceneManager.OpenScene(Target,OpenSceneMode.Single);
            try
            {
                if(UpgradeLayout(scene) && !EditorSceneManager.SaveScene(scene))
                {Debug.LogError("Dravio 3D game: could not save the updated scene.");return false;}
                if(!SectCompoundScene.IsApplied(scene))
                {Debug.LogError("Dravio 3D game: compound layout migration not complete; see Console before building.");return false;}
            }
            catch(Exception e){Debug.LogException(e);return false;}
            return true;
        }

        // Open Game and release preparation share the same migration; never replay old
        // geometry passes against already-moved anchors.
        static bool UpgradeLayout(Scene scene)
        {
            bool changed=false;
            if(!SectCompoundScene.IsApplied(scene))
            {
                changed=WorldDioramaSilhouettePreviewBuilder.ApplyUploadedModels(scene);
                changed=TerrainBeautyPass.Apply(scene) || changed;
                changed=TerrainBeautyPass.ApplyScenicV9(scene,MainCamera(scene)) || changed;
                changed=TerrainBeautyPass.ApplySectCompoundV12(scene) || changed;
            }
            if(SectCompoundScene.IsApplied(scene))
            {
                changed=TerrainBeautyPass.ApplyFinalCloseupV13(scene) || changed;
                changed=TerrainBeautyPass.ApplyTerrainFusionV14(scene) || changed;
                changed=TerrainBeautyPass.ApplyWorldReadabilityV15(scene) || changed;
                changed=TerrainBeautyPass.ApplyLivingCourtV16(scene) || changed;
                changed=TerrainBeautyPass.ApplyWorldCleanupV17(scene) || changed;
                changed=TerrainBeautyPass.ApplyIslandDeclutterV19(scene) || changed;
                changed=TerrainBeautyPass.ApplyIslandPolishV20(scene) || changed;
                changed=TerrainBeautyPass.ApplyTropicalReferenceV21(scene) || changed;
            }
            GameplayModelAssetRepair.Repair(scene);
            return changed;
        }

        [MenuItem("Dravio/Công cụ/Legacy Previews/Open 2D Game (old)", priority = 100)]
        static void OpenLegacy()=>EmberlingModelPipeline.OpenGame();

        [MenuItem("Dravio/Công cụ/Advanced/Rebuild 3D Game Scene (keeps a backup)", priority = 200)]
        static void Rebuild()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Target)!=null)
            {
                if(!EditorUtility.DisplayDialog(Title,"Dựng lại scene game 3D? Bản hiện tại được đổi tên thành bản sao lưu, không bị xóa.","Dựng lại","Thôi"))return;
                if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
                // Leave the game scene before renaming it, onto a saved scene: the diorama step refuses to run
                // while an untitled scene is open ("Không mở được scene diorama").
                string world=WorldDioramaSilhouettePreviewBuilder.FullWorldScenePath;
                if(AssetDatabase.LoadAssetAtPath<SceneAsset>(world)!=null)EditorSceneManager.OpenScene(world,OpenSceneMode.Single);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                string backup=Target.Replace(".unity","_backup_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity");
                string error=AssetDatabase.MoveAsset(Target,backup);
                if(!string.IsNullOrEmpty(error)){EditorUtility.DisplayDialog(Title,"Không đổi tên được bản cũ: "+error,"OK");return;}
            }
            OpenGame();
        }

        /// <summary>Creates <see cref="Target"/>. Returns false (with a log) on any failure; never touches the 2D scene file.</summary>
        static bool Build()
        {
            try
            {
                EditorUtility.DisplayProgressBar(Title,"Lối chơi hiện tại",.1f);
                if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Legacy)==null)
                {
                    EmberlingModelPipeline.OpenGame();
                    if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Legacy)==null){Debug.LogError("Dravio 3D game: the gameplay scene could not be generated.");return false;}
                }
                EditorUtility.DisplayProgressBar(Title,"Thế giới 3D",.3f);
                if(!WorldDioramaSilhouettePreviewBuilder.EnsureFullWorld())return false;
                string worldPath=WorldDioramaSilhouettePreviewBuilder.FullWorldScenePath;

                // Read the diorama's look while its scene is the active one.
                Scene world=SceneManager.GetActiveScene();
                if(world.path!=worldPath){Debug.LogError("Dravio 3D game: diorama scene is not open.");return false;}
                var look=Look.Capture(world);

                EditorUtility.DisplayProgressBar(Title,"Ghép lối chơi vào thế giới 3D",.6f);
                if(!AssetDatabase.CopyAsset(Legacy,Target)){Debug.LogError("Dravio 3D game: could not copy "+Legacy);return false;}
                Scene game=EditorSceneManager.OpenScene(Target,OpenSceneMode.Single);
                world=EditorSceneManager.OpenScene(worldPath,OpenSceneMode.Additive);
                foreach(var root in world.GetRootGameObjects())
                    if(Array.IndexOf(PreviewOnlyRoots,root.name)>=0)Object.DestroyImmediate(root);
                EditorSceneManager.MergeScenes(world,game);
                SceneManager.SetActiveScene(game);

                foreach(var root in game.GetRootGameObjects())
                {
                    if(Array.IndexOf(OldArtRoots,root.name)>=0)HideArt(root);
                    if(Array.IndexOf(OldLookRoots,root.name)>=0)root.SetActive(false);
                }

                var host=Object.FindAnyObjectByType<DravioSessionHost>();
                if(host==null){Debug.LogError("Dravio 3D game: no DravioSessionHost in the gameplay scene.");return false;}
                var camera=MainCamera(game);
                if(camera==null){Debug.LogError("Dravio 3D game: no camera in the gameplay scene.");return false;}
                look.Apply(camera);

                var director=new GameObject("Sanctuary Stage Director").AddComponent<SanctuaryStageDirector>();
                director.host=host;
                SanctuaryVisualStageMenu.CreateVeils();
                UpgradeLayout(game);

                if(!EditorSceneManager.SaveScene(game,Target)){Debug.LogError("Dravio 3D game: save failed.");return false;}
                Debug.Log("Dravio 3D game: built "+Target+" (2D scene unchanged).");
                return true;
            }
            catch(Exception e)
            {
                Debug.LogException(e);
                return false;
            }
            finally{EditorUtility.ClearProgressBar();}
        }

        /// <summary>Hide the old island's art but keep its data, colliders and interaction points (dragons still use them).</summary>
        static void HideArt(GameObject root)
        {
            foreach(var r in root.GetComponentsInChildren<Renderer>(true))r.enabled=false;
            foreach(var l in root.GetComponentsInChildren<Light>(true))l.enabled=false;
            foreach(var v in root.GetComponentsInChildren<Volume>(true))v.enabled=false;
        }

        static Camera MainCamera(Scene scene)
        {
            foreach(var root in scene.GetRootGameObjects())
                foreach(var c in root.GetComponentsInChildren<Camera>(true))
                    if(c.CompareTag("MainCamera"))return c;
            return null;
        }

        /// <summary>The diorama's sky, ambient light and fog: render settings are per scene and are not carried by MergeScenes.</summary>
        sealed class Look
        {
            Material skybox,cameraSky;
            AmbientMode ambientMode;
            Color sky,equator,ground,ambient,fogColor,background;
            float ambientIntensity,fogDensity,fogStart,fogEnd;
            bool fog;
            FogMode fogMode;
            CameraClearFlags clear=CameraClearFlags.Skybox;

            public static Look Capture(Scene world)
            {
                var l=new Look
                {
                    skybox=RenderSettings.skybox,ambientMode=RenderSettings.ambientMode,sky=RenderSettings.ambientSkyColor,
                    equator=RenderSettings.ambientEquatorColor,ground=RenderSettings.ambientGroundColor,ambient=RenderSettings.ambientLight,
                    ambientIntensity=RenderSettings.ambientIntensity,fog=RenderSettings.fog,fogColor=RenderSettings.fogColor,fogMode=RenderSettings.fogMode,
                    fogDensity=RenderSettings.fogDensity,fogStart=RenderSettings.fogStartDistance,fogEnd=RenderSettings.fogEndDistance,
                };
                foreach(var root in world.GetRootGameObjects())
                {
                    if(root.name!="02_Camera_Rig")continue;
                    foreach(var c in root.GetComponentsInChildren<Camera>(true))
                    {
                        if(!c.enabled || !c.gameObject.activeInHierarchy)continue;
                        var s=c.GetComponent<Skybox>();
                        if(s!=null && s.material!=null)l.cameraSky=s.material;
                        l.background=c.backgroundColor;l.clear=c.clearFlags;
                        break;
                    }
                }
                return l;
            }

            public void Apply(Camera cam)
            {
                RenderSettings.skybox=skybox;RenderSettings.ambientMode=ambientMode;RenderSettings.ambientSkyColor=sky;
                RenderSettings.ambientEquatorColor=equator;RenderSettings.ambientGroundColor=ground;RenderSettings.ambientLight=ambient;
                RenderSettings.ambientIntensity=ambientIntensity;RenderSettings.fog=fog;RenderSettings.fogColor=fogColor;RenderSettings.fogMode=fogMode;
                RenderSettings.fogDensity=fogDensity;RenderSettings.fogStartDistance=fogStart;RenderSettings.fogEndDistance=fogEnd;

                var fit=cam.GetComponent<SanctuaryCameraFit>();
                if(fit!=null)fit.enabled=false;
                cam.orthographic=false;
                var pose=DioramaCameraMath.PoseOf(DioramaAnchor.Meadow);
                var p=pose.Position;
                cam.fieldOfView=pose.Fov;
                cam.nearClipPlane=DioramaCameraMath.NearClip;cam.farClipPlane=DioramaCameraMath.FarClip;
                cam.transform.SetPositionAndRotation(new Vector3(p.X,p.Y,p.Z),Quaternion.Euler(pose.Pitch,pose.Yaw,0f));
                cam.clearFlags=clear;cam.backgroundColor=background;
                if(cameraSky!=null)
                {
                    var s=cam.GetComponent<Skybox>();
                    if(s==null)s=cam.gameObject.AddComponent<Skybox>();
                    s.material=cameraSky;
                    cam.clearFlags=CameraClearFlags.Skybox;
                }
                cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            }
        }
    }
}
