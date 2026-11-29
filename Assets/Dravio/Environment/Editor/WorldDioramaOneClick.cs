using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio.EnvironmentArt.EditorTools
{
    // One menu item for the whole 3D world preview: builds or opens the diorama scene, then runs every finishing pass in order
    // (Phase 2 materials + Phase 3 modules, close-up fixes 3.1, spec patch 3.2, VFX, island camera) and saves it.
    // Each pass already skips itself when its marker exists, so running this again only finishes what is missing.
    public static partial class WorldDioramaSilhouettePreviewBuilder
    {
        const string Title="Dravio · Thế giới 3D";

        [MenuItem("Dravio/Open 3D World", priority = 1)]
        public static void OpenFullWorld()
        {
            if(!EnsureFullWorld())return;
            if(EditorUtility.DisplayDialog(Title,"Đã dựng xong và lưu thế giới 3D (bản xem cảnh).\nMuốn chơi trong thế giới 3D: Dravio > Open Game.\n\nBấm Play ngay?","Play","Để sau"))
                EditorApplication.EnterPlaymode();
        }

        /// <summary>Path of the finished diorama scene (for the 3D game scene builder).</summary>
        public static string FullWorldScenePath=>ScenePath;

        /// <summary>
        /// Builds or finishes the diorama preview scene and saves it, leaving it open. False (after a Vietnamese dialog) when a step failed.
        /// </summary>
        public static bool EnsureFullWorld()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode){EditorUtility.DisplayDialog(Title,"Dừng Play Mode trước rồi bấm lại.","OK");return false;}
            if(EditorApplication.isCompiling){EditorUtility.DisplayDialog(Title,"Unity đang biên dịch script. Chờ xong rồi bấm lại.","OK");return false;}
            try
            {
                if(!Step("Mở hoặc dựng diorama",CreateOrOpen,()=>SceneManager.GetActiveScene().path==ScenePath,
                    "Không mở được scene diorama. Lưu hoặc đóng các scene đang sửa, rồi xem Console."))return false;
                if(!Step("Vật liệu Phase 2 và mô-đun Phase 3",ApplyPhase3,()=>Meadow()?.Find("Phase3_Modules/MeadowFinish")!=null,
                    "Bước vật liệu/mô-đun không xong. Thường do shader còn lỗi import: xem Console."))return false;
                if(!Step("Sửa cận cảnh 3.1",ApplyCloseupFixes,()=>Meadow()?.Find(CloseupMarker)!=null,
                    "Bước sửa cận cảnh 3.1 không xong: xem Console."))return false;
                if(!Step("Bản vá mục 11 (3.2)",ApplySpecSection11Patch,()=>Meadow()?.Find(SpecPatchMarker)!=null,
                    "Bước bản vá 3.2 không xong: xem Console."))return false;
                EditorUtility.DisplayProgressBar(Title,"Hiệu ứng và camera",.9f);
                Dravio.EditorTools.DioramaVfxPlacer.PlaceAll();
                Dravio.EditorTools.DioramaVfxPlacer.AddIslandCamera();
                var scene=SceneManager.GetActiveScene();
                ApplyUploadedModels(scene);
                TerrainBeautyPass.Apply(scene);
                if(scene.isDirty && !EditorSceneManager.SaveScene(scene))return false;
                return true;
            }
            catch(Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title,"Có lỗi khi dựng thế giới 3D:\n"+e.Message+"\n\nChi tiết trong Console.","OK");
                return false;
            }
            finally{EditorUtility.ClearProgressBar();}
        }

        static Transform Meadow()
        {
            foreach(var g in SceneManager.GetActiveScene().GetRootGameObjects())if(g.name=="03_Zone1_OriginMeadow")return g.transform;
            return null;
        }

        static bool Step(string label,Action run,Func<bool> done,string failure)
        {
            if(done())return true;
            EditorUtility.DisplayProgressBar(Title,label,.3f);
            run();
            if(done())return true;
            EditorUtility.ClearProgressBar();
            EditorUtility.DisplayDialog(Title,failure,"OK");
            return false;
        }
    }
}
