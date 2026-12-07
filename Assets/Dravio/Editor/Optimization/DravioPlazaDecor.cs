using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Dravio.EditorTools
{
    /// <summary>
    /// Dravio > Công cụ > Art > Trang trí quảng trường Đồng Cỏ (owner reference image 2026-12): wooden fences around the
    /// four meadow habitat plots with an opening toward the plaza, flower beds at corners and along the closed sides,
    /// glowing lanterns at every opening and in a ring around the plaza (<see cref="PlazaDecorPolicy"/>).
    /// Phone-friendly: lanterns glow through an emissive material (no real lights), everything is static (batched),
    /// small pieces cast no shadows, assets are shared. One Undo step; run again to rebuild.
    /// </summary>
    public static class DravioPlazaDecor
    {
        const string Title="Dravio · Trang trí";
        const string Zone1="03_Zone1_OriginMeadow";
        const string RootName="Decor_Plaza_v1";
        const string DecorDir="Assets/Dravio/Art/Decor";
        const string FencePath="Assets/Dravio/Environment/Models/Diorama_MeadowFence.fbx";
        const string LanternPath=DecorDir+"/PF_PlazaLantern_v2.prefab"; // v2: one mesh (wood + glow sub-meshes) instead of four parts
        static readonly string[] FlowerPaths=
        {
            "Assets/Dravio/Environment/Prefabs/SM_ENV_Flower_Patch_Pink.prefab",
            "Assets/Dravio/Environment/Prefabs/SM_ENV_Flower_Patch_Gold.prefab",
            "Assets/Dravio/Environment/Prefabs/SM_ENV_Flower_Patch_Blue.prefab",
        };
        static readonly string[] MeadowPlots={"PLOT_M01","PLOT_M02","PLOT_M03","PLOT_M04"};

        [MenuItem("Dravio/Công cụ/Art/Trang trí quảng trường Đồng Cỏ",priority=60)]
        static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode){EditorUtility.DisplayDialog(Title,"Thoát Play Mode trước rồi chạy lại.","OK");return;}
            var scene=EditorSceneManager.GetActiveScene();
            var zone=scene.GetRootGameObjects().FirstOrDefault(g=>g.name==Zone1);
            if(zone==null){EditorUtility.DisplayDialog(Title,"Scene đang mở không có "+Zone1+". Mở scene game 3D (Dravio > Open Game) rồi chạy lại.","OK");return;}
            var old=zone.transform.Find(RootName);
            if(old!=null && !EditorUtility.DisplayDialog(Title,"Đã có "+RootName+". Dựng lại từ đầu?","Dựng lại","Thôi"))return;

            var fence=AssetDatabase.LoadAssetAtPath<GameObject>(FencePath);
            var flowers=FlowerPaths.Select(p=>AssetDatabase.LoadAssetAtPath<GameObject>(p)).ToArray();
            if(fence==null || flowers.Any(f=>f==null)){EditorUtility.DisplayDialog(Title,"Thiếu mô hình hàng rào hoặc bồn hoa trong Assets/Dravio/Environment.","OK");return;}
            var lantern=EnsureLantern();
            if(lantern==null){EditorUtility.DisplayDialog(Title,"Không tạo được đèn lồng (thiếu shader URP Lit?).","OK");return;}

            Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Dravio: trang trí quảng trường");
            if(old!=null)Undo.DestroyObjectImmediate(old.gameObject);

            // Plots as the scene has them (the sect-compound layout may have moved them), sizes from the slot table.
            var plots=new List<PlazaDecorPolicy.Plot>();
            var heights=new Dictionary<string,float>();
            foreach(var id in MeadowPlots)
            {
                if(!DioramaPresentationConfig.TryGetPlot(id,out var slot))continue;
                var t=zone.transform.Find("HabitatPlots_PREVIEW_ONLY/"+id);
                float x=t!=null?t.position.x:slot.Centre.X,z=t!=null?t.position.z:slot.Centre.Z,y=t!=null?t.position.y:slot.Centre.Y;
                plots.Add(new PlazaDecorPolicy.Plot{Id=id,X=x,Z=z,Size=slot.Size,YawDeg=t!=null?t.eulerAngles.y:slot.Yaw});
                heights[id]=y;
            }
            if(plots.Count==0){EditorUtility.DisplayDialog(Title,"Không tìm thấy ô sinh cảnh Đồng Cỏ.","OK");return;}
            float cx=plots.Average(p=>p.X),cz=plots.Average(p=>p.Z);
            float baseY=heights.Values.Average();

            // Fence native length along its longest horizontal axis (scaled per segment to close each side exactly).
            var probe=(GameObject)PrefabUtility.InstantiatePrefab(fence);
            var fb=Bounds(probe);Object.DestroyImmediate(probe);
            bool alongX=fb.size.x>=fb.size.z;
            float native=Mathf.Max(.2f,alongX?fb.size.x:fb.size.z);

            var root=new GameObject(RootName);
            root.transform.SetParent(zone.transform,false);
            Undo.RegisterCreatedObjectUndo(root,"Dravio plaza decor");
            var groups=new Dictionary<PlazaDecorPolicy.Kind,Transform>();
            foreach(PlazaDecorPolicy.Kind k in Enum.GetValues(typeof(PlazaDecorPolicy.Kind)))
            {var g=new GameObject(k.ToString());g.transform.SetParent(root.transform,false);groups[k]=g.transform;}

            int fences=0,blooms=0,lamps=0;
            foreach(var pl in PlazaDecorPolicy.Layout(plots,cx,cz,native,20261202))
            {
                float fallback=heights.TryGetValue(pl.Near??"",out var h)?h:baseY;
                var at=new Vector3(pl.X,GroundY(pl.X,pl.Z,fallback,root.transform),pl.Z);
                GameObject go;
                switch(pl.Kind)
                {
                    case PlazaDecorPolicy.Kind.Fence:
                        go=(GameObject)PrefabUtility.InstantiatePrefab(fence,groups[pl.Kind]);
                        go.transform.SetPositionAndRotation(at,Quaternion.Euler(0f,pl.YawDeg+(alongX?-90f:0f),0f));
                        var s=go.transform.localScale;float k=Mathf.Clamp(pl.Length/native,.6f,1.6f);
                        go.transform.localScale=alongX?new Vector3(s.x*k,s.y,s.z):new Vector3(s.x,s.y,s.z*k);
                        fences++;break;
                    case PlazaDecorPolicy.Kind.Flower:
                        go=(GameObject)PrefabUtility.InstantiatePrefab(flowers[Mathf.Clamp(pl.Variant,0,flowers.Length-1)],groups[pl.Kind]);
                        go.transform.SetPositionAndRotation(at,Quaternion.Euler(0f,pl.YawDeg,0f));
                        blooms++;break;
                    default:
                        go=(GameObject)PrefabUtility.InstantiatePrefab(lantern,groups[pl.Kind]);
                        go.transform.SetPositionAndRotation(at,Quaternion.Euler(0f,pl.YawDeg,0f));
                        lamps++;break;
                }
                // Static for batching; small pieces cast no shadows (the optimisation pass rule).
                foreach(var t in go.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic);
                foreach(var r in go.GetComponentsInChildren<Renderer>(true))r.shadowCastingMode=ShadowCastingMode.Off;
            }
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject=root;
            string msg="Đã đặt "+fences+" đoạn hàng rào, "+blooms+" bồn hoa, "+lamps+" đèn lồng phát sáng (không dùng đèn thật).\n\n"+
                "Xem lại trong Scene, chỉnh tay chỗ đè lên cây/đá nếu có, rồi lưu scene (Ctrl+S). Ctrl+Z để hoàn tác. Chạy lại Báo cáo hiệu năng để kiểm tra ngân sách.";
            Debug.Log("[Dravio Decor] "+msg.Replace("\n"," "));
            EditorUtility.DisplayDialog(Title,msg,"OK");
        }

        static Bounds Bounds(GameObject go)
        {
            var rs=go.GetComponentsInChildren<Renderer>(true);
            if(rs.Length==0)return new Bounds(go.transform.position,Vector3.one);
            var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;
        }

        /// <summary>Ground height under (x, z): the first hit that is not decor, else the plot height.</summary>
        static float GroundY(float x,float z,float fallback,Transform decor)
        {
            foreach(var hit in Physics.RaycastAll(new Vector3(x,fallback+40f,z),Vector3.down,120f,~0,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance))
                if(!hit.transform.IsChildOf(decor))return hit.point.y;
            return fallback;
        }

        /// <summary>Lantern prefab from simple shapes: wooden post and cap, warm emissive lamp (GPU instanced, no light).</summary>
        static GameObject EnsureLantern()
        {
            var existing=AssetDatabase.LoadAssetAtPath<GameObject>(LanternPath);
            if(existing!=null)return existing;
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null)return null;
            Directory.CreateDirectory(DecorDir);
            var wood=AssetDatabase.LoadAssetAtPath<Material>(DecorDir+"/Decor_LanternWood.mat");
            if(wood==null)
            {
                wood=new Material(shader){name="Decor_LanternWood",enableInstancing=true};
                wood.SetColor("_BaseColor",new Color(.42f,.27f,.16f));wood.SetFloat("_Smoothness",.2f);
                AssetDatabase.CreateAsset(wood,DecorDir+"/Decor_LanternWood.mat");
            }
            var glow=AssetDatabase.LoadAssetAtPath<Material>(DecorDir+"/Decor_LanternGlow.mat");
            if(glow==null)
            {
                glow=new Material(shader){name="Decor_LanternGlow",enableInstancing=true};
                glow.SetColor("_BaseColor",new Color(1f,.86f,.55f));
                glow.EnableKeyword("_EMISSION");glow.SetColor("_EmissionColor",new Color(1f,.72f,.32f)*2.2f);
                glow.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
                AssetDatabase.CreateAsset(glow,DecorDir+"/Decor_LanternGlow.mat");
            }

            // Four simple shapes merged into ONE mesh with two sub-meshes (wood, glow): one renderer per lantern.
            var parts=new List<(PrimitiveType type,Vector3 pos,Vector3 scale,bool glow)>
            {
                (PrimitiveType.Cylinder,new Vector3(0f,.55f,0f),new Vector3(.12f,.55f,.12f),false),
                (PrimitiveType.Cube,new Vector3(0f,1.12f,0f),new Vector3(.32f,.05f,.32f),false),
                (PrimitiveType.Cube,new Vector3(0f,1.45f,0f),new Vector3(.36f,.07f,.36f),false),
                (PrimitiveType.Cube,new Vector3(0f,1.28f,0f),new Vector3(.24f,.26f,.24f),true),
            };
            var woodParts=new List<CombineInstance>();var glowParts=new List<CombineInstance>();
            var temps=new List<GameObject>();
            foreach(var (type,pos,scale,isGlow) in parts)
            {
                var tmp=GameObject.CreatePrimitive(type);temps.Add(tmp);
                var ci=new CombineInstance{mesh=tmp.GetComponent<MeshFilter>().sharedMesh,transform=Matrix4x4.TRS(pos,Quaternion.identity,scale)};
                (isGlow?glowParts:woodParts).Add(ci);
            }
            var woodMesh=new Mesh();woodMesh.CombineMeshes(woodParts.ToArray(),true,true);
            var glowMesh=new Mesh();glowMesh.CombineMeshes(glowParts.ToArray(),true,true);
            var mesh=new Mesh{name="SM_PlazaLantern"};
            mesh.CombineMeshes(new[]{new CombineInstance{mesh=woodMesh,transform=Matrix4x4.identity},new CombineInstance{mesh=glowMesh,transform=Matrix4x4.identity}},false,false);
            mesh.RecalculateBounds();
            foreach(var t in temps)Object.DestroyImmediate(t);
            Object.DestroyImmediate(woodMesh);Object.DestroyImmediate(glowMesh);
            if(AssetDatabase.LoadAssetAtPath<Mesh>(DecorDir+"/SM_PlazaLantern.asset")!=null)AssetDatabase.DeleteAsset(DecorDir+"/SM_PlazaLantern.asset");
            AssetDatabase.CreateAsset(mesh,DecorDir+"/SM_PlazaLantern.asset");

            var root=new GameObject("PF_PlazaLantern");
            root.AddComponent<MeshFilter>().sharedMesh=mesh;
            var mr=root.AddComponent<MeshRenderer>();mr.sharedMaterials=new[]{wood,glow};mr.shadowCastingMode=ShadowCastingMode.Off;
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,LanternPath);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
