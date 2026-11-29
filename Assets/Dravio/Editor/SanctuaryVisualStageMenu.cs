using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio.EditorTools
{
    /// <summary>
    /// Dravio &gt; Công cụ &gt; Visual Stage: jump the diorama to any progression stage (Act0 .. Act6) without replaying the game, and
    /// build the four cloud veils in the open scene. The jump is a debug override only (kept in EditorPrefs, never in
    /// the save); "Follow Game" removes it.
    /// </summary>
    [InitializeOnLoad]
    internal static class SanctuaryVisualStageMenu
    {
        const string Pref="Dravio.VisualStage.Override";
        const string Root="Dravio/Công cụ/Visual Stage/";

        static SanctuaryVisualStageMenu()
        {
            int v=EditorPrefs.GetInt(Pref,-1);
            if(v>=0 && v<SanctuaryStageEvaluator.All.Length)SanctuaryVisualStage.DebugOverride=(SanctuaryStage)v;
        }

        static void Jump(SanctuaryStage stage)
        {
            SanctuaryVisualStage.DebugOverride=stage;
            EditorPrefs.SetInt(Pref,(int)stage);
            if(!EditorApplication.isPlaying)FrameEditCamera(stage);
            Debug.Log($"Dravio visual stage: {stage} ({SanctuaryStageEvaluator.NameVi(stage)}). Debug override only; Dravio > Công cụ > Visual Stage > Follow Game removes it.");
            SceneView.RepaintAll();
        }

        /// <summary>Edit mode: put the MainCamera on the stage's opening view (Meadow, or Overview once Act6 opens it).</summary>
        static void FrameEditCamera(SanctuaryStage stage)
        {
            var cam=Camera.main;
            if(cam==null || cam.orthographic)return;
            var rig=new DioramaCameraRig(DioramaAnchor.Meadow){Limits=SanctuaryStageEvaluator.Limits(stage)};
            rig.Focus(SanctuaryStageEvaluator.AnchorUnlocked(DioramaAnchor.Overview,stage)?DioramaAnchor.Overview:DioramaAnchor.Meadow,0f);
            var pose=rig.Step(0f);var p=pose.Position;
            Undo.RecordObject(cam.transform,"Visual stage camera");Undo.RecordObject(cam,"Visual stage camera");
            cam.transform.SetPositionAndRotation(new Vector3(p.X,p.Y,p.Z),Quaternion.Euler(pose.Pitch,pose.Yaw,0f));
            cam.fieldOfView=pose.Fov;
        }

        [MenuItem(Root+"Follow Game (clear override)",false,0)]
        static void Follow()
        {
            SanctuaryVisualStage.DebugOverride=null;
            EditorPrefs.DeleteKey(Pref);
            Debug.Log("Dravio visual stage: following the game again (Act6 when no SanctuaryStageDirector is running).");
        }

        [MenuItem(Root+"Jump to Stage/Act0 First Egg",false,20)] static void J0()=>Jump(SanctuaryStage.Act0_FirstEgg);
        [MenuItem(Root+"Jump to Stage/Act0B First Home",false,21)] static void J1()=>Jump(SanctuaryStage.Act0B_FirstHome);
        [MenuItem(Root+"Jump to Stage/Act1A Meadow Companion",false,22)] static void J2()=>Jump(SanctuaryStage.Act1A_MeadowCompanion);
        [MenuItem(Root+"Jump to Stage/Act1B Greenhouse",false,23)] static void J3()=>Jump(SanctuaryStage.Act1B_Greenhouse);
        [MenuItem(Root+"Jump to Stage/Act2A Coastal Mangrove",false,24)] static void J4()=>Jump(SanctuaryStage.Act2A_CoastalMangrove);
        [MenuItem(Root+"Jump to Stage/Act2B Coral Reef",false,25)] static void J5()=>Jump(SanctuaryStage.Act2B_CoralReef);
        [MenuItem(Root+"Jump to Stage/Act3 Abyss Crystal",false,26)] static void J6()=>Jump(SanctuaryStage.Act3_AbyssCrystal);
        [MenuItem(Root+"Jump to Stage/Act4A Sun Gate + Windmill",false,27)] static void J7()=>Jump(SanctuaryStage.Act4A_SunGateWindmill);
        [MenuItem(Root+"Jump to Stage/Act4B Twin Sky Islands",false,28)] static void J8()=>Jump(SanctuaryStage.Act4B_TwinSkyIslands);
        [MenuItem(Root+"Jump to Stage/Act5 Astral Portal",false,29)] static void J9()=>Jump(SanctuaryStage.Act5_AstralPortal);
        [MenuItem(Root+"Jump to Stage/Act6 Ruins + Full View",false,30)] static void J10()=>Jump(SanctuaryStage.Act6_RuinsAndFullView);

        // Veil centres and spread (metres) around the landmarks each veil hides (Phase1Layout positions).
        static readonly (string id,Vector3 centre,Vector3 spread)[] VeilLayout=
        {
            ("Veil_Zone2_Upper",new Vector3(-28f,-3f,-8f),new Vector3(10f,3f,8f)),     // Mangrove Dock + Coral Sanctuary
            ("Veil_Zone2_Abyss",new Vector3(-29f,-13f,-21f),new Vector3(8f,3f,6f)),    // Crystal Shrine
            ("Veil_Zone3_Sky",new Vector3(33f,18f,29f),new Vector3(16f,6f,10f)),       // Windmill, Twin Islands, Astral Portal
            ("Veil_Zone4_Ruins",new Vector3(29f,-7f,-21f),new Vector3(9f,3f,7f)),      // Ruined Gates
        };

        [MenuItem(Root+"Create Cloud Veils In Open Scene",false,60)]
        internal static void CreateVeils()
        {
            if(EditorApplication.isPlaying){EditorUtility.DisplayDialog("Dravio veils","Stop Play mode first.","OK");return;}
            var scene=SceneManager.GetActiveScene();
            var shader=Shader.Find("Dravio/Diorama/Stylized Cloud")??Shader.Find("Universal Render Pipeline/Unlit");
            if(shader==null){Debug.LogError("Dravio veils: no cloud shader found.");return;}
            const string matPath="Assets/Dravio/Art/VFX/M_BiomeCloudVeil.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if(mat==null)
            {
                mat=new Material(shader){name="M_BiomeCloudVeil"};
                if(mat.HasProperty("_Opacity"))mat.SetFloat("_Opacity",.92f);
                AssetDatabase.CreateAsset(mat,matPath);
            }
            var holder=GameObject.Find("10_Progression_Veils");
            if(holder==null){holder=new GameObject("10_Progression_Veils");SceneManager.MoveGameObjectToScene(holder,scene);Undo.RegisterCreatedObjectUndo(holder,"Cloud veils");}
            int made=0;
            foreach(var (id,centre,spread) in VeilLayout)
            {
                if(holder.transform.Find(id)!=null)continue;
                var veil=new GameObject(id);
                Undo.RegisterCreatedObjectUndo(veil,"Cloud veils");
                veil.transform.SetParent(holder.transform,false);
                veil.transform.position=centre;
                for(int i=0;i<16;i++)
                {
                    var puff=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    UnityEngine.Object.DestroyImmediate(puff.GetComponent<Collider>());
                    puff.name="Puff_"+i;
                    puff.transform.SetParent(veil.transform,false);
                    // Deterministic scatter (golden-angle spiral) so re-creating gives the same bank.
                    float a=i*2.39996f,r=Mathf.Sqrt((i+.5f)/16f);
                    puff.transform.localPosition=new Vector3(Mathf.Cos(a)*r*spread.x,(Mathf.Sin(i*1.7f)*.5f)*spread.y,Mathf.Sin(a)*r*spread.z);
                    float size=4.5f+2.5f*Mathf.Abs(Mathf.Sin(i*2.3f));
                    puff.transform.localScale=new Vector3(size,size*.55f,size*.85f);
                    var pr=puff.GetComponent<MeshRenderer>();
                    pr.sharedMaterial=mat;pr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;pr.receiveShadows=false;
                }
                // Tap target for the locked-veil checklist card.
                var box=veil.AddComponent<BoxCollider>();
                box.size=new Vector3(spread.x*2.2f,spread.y*2.5f,spread.z*2.2f);
                veil.AddComponent<BiomeCloudVeil>().veilId=id;
                made++;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"Dravio veils: created {made} (under 10_Progression_Veils). Use Dravio > Công cụ > Visual Stage > Jump to Stage to see them open.");
        }
    }
}
