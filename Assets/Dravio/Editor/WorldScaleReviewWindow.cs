using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Dravio.Character;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio.EditorTools
{
    // Read-only: never changes transform, collider, importer or scene.
    public sealed class WorldScaleReviewWindow : EditorWindow
    {
        const string CatalogPath="Assets/Dravio/Character/Data/DragonVisualCatalog.asset";
        string report="Chọn scene Open Game hoặc Online, rồi bấm Đo kích thước.";
        Vector2 scroll;
        static string F(float n)=>n.ToString("0.00",CultureInfo.InvariantCulture);
        static string V(Vector3 n)=>F(n.x)+" × "+F(n.y)+" × "+F(n.z);
        static string PathOf(Transform t)
        {
            string p=t.name;while(t.parent!=null){t=t.parent;p=t.name+"/"+p;}return p;
        }
        [MenuItem("Dravio/Công cụ/World Scale Review")]
        public static void Open()=>GetWindow<WorldScaleReviewWindow>("World Scale");
        void OnGUI()
        {
            EditorGUILayout.HelpBox("Đo theo mét. Chỉ kiểm kê, không tự scale. Chọn thêm vật thể để đo dù tên không có trong manifest.",MessageType.Info);
            if(GUILayout.Button("Đo scene + catalog rồng",GUILayout.Height(32)))Scan();
            if(GUILayout.Button("Sao chép báo cáo"))EditorGUIUtility.systemCopyBuffer=report;
            scroll=EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.TextArea(report,GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }
        // Conservative root-oriented envelope, with physical world scale.
        static bool Measure(Transform root,out Bounds result,out int count)
        {
            result=default;count=0;
            Quaternion inverse=Quaternion.Inverse(root.rotation);
            foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if(renderer==null||!renderer.enabled)continue;
                Bounds local;
                if(renderer is SkinnedMeshRenderer skinned)
                {
                    if(skinned.sharedMesh==null)continue;
                    local=skinned.localBounds;
                }
                else if(renderer is MeshRenderer)
                {
                    var filter=renderer.GetComponent<MeshFilter>();if(filter==null||filter.sharedMesh==null)continue;
                    local=filter.sharedMesh.bounds;
                }
                else continue;
                if(local.size.sqrMagnitude<=1e-10f)continue;
                for(int i=0;i<8;i++)
                {
                    Vector3 p=local.center+Vector3.Scale(local.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                    p=inverse*(renderer.transform.TransformPoint(p)-root.position);
                    if(i==0&&count==0)result=new Bounds(p,Vector3.zero);else result.Encapsulate(p);
                }
                count++;
            }
            return count>0;
        }
        static string Deviation(float actual,float target)
        {
            if(target<=0||float.IsNaN(actual)||float.IsInfinity(actual))return "chưa có mốc";
            float ratio=actual/target;
            return F(ratio*100)+"%"+(ratio<.85f||ratio>1.15f?" [REVIEW]":"");
        }
        void Scan()
        {
            var scene=SceneManager.GetActiveScene();
            if(!scene.IsValid()||!scene.isLoaded){report="Không có scene đang mở.";return;}
            var sb=new StringBuilder();
            sb.AppendLine("DRAVIO WORLD SCALE — "+scene.path+" | "+(EditorApplication.isPlaying?"Play Mode":"Edit Mode"));
            sb.AppendLine("W×H×D (m), trục root. Hộp bao xấp xỉ, kể cả renderer ẩn trong hierarchy, không gồm VFX. REVIEW = lệch >15% mốc cũ, chưa phải lỗi.");
            var transforms=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
            sb.AppendLine("\nSCENE — landmark / prop / plot / preview hero");
            int found=0;
            foreach(var t in transforms)
            {
                if(!DioramaAssetManifest.TryGet(t.name,out var spec))continue;
                if(!Measure(t,out var bounds,out var n)){sb.AppendLine(PathOf(t)+" | không đo được");continue;}
                found++;
                var size=bounds.size;
                sb.AppendLine(PathOf(t)+" | "+(t.gameObject.activeInHierarchy?"active":"hidden")+" | "+V(size)+" | mốc "+V(new Vector3(spec.SizeX,spec.SizeY,spec.SizeZ))+
                    " | "+(spec.ScaleByLength?"dài "+Deviation(Mathf.Max(size.x,size.z),spec.SizeX):"cao "+Deviation(size.y,spec.SizeY))+" | pivot đáy "+F(bounds.min.y)+" | renderers "+n+" | colliders "+t.GetComponentsInChildren<Collider>(true).Length);
            }
            sb.AppendLine("Matched assets: "+found+". Tên không khớp manifest không tự gán kích thước.");
            sb.AppendLine("\nSELECTED OBJECTS — đo mọi vật thể chọn trong scene");
            foreach(var t in Selection.transforms.Where(t=>t.gameObject.scene==scene))
                if(Measure(t,out var b,out int n))sb.AppendLine(PathOf(t)+" | "+V(b.size)+" | pivot đáy "+F(b.min.y)+" | renderers "+n);
            var catalog=AssetDatabase.LoadAssetAtPath<DragonVisualCatalog>(CatalogPath);
            sb.AppendLine("\nLIVING DRAGONS — prefab bounds và motion metadata (không dùng hero preview)");
            if(catalog==null)sb.AppendLine("Catalog chưa được import.");
            else foreach(var e in catalog.entries.Where(e=>e!=null).OrderBy(e=>e.speciesId,StringComparer.Ordinal).ThenBy(e=>e.stage))
            {
                string size=e.prefab!=null&&Measure(e.prefab.transform,out var b,out _) ? V(b.size):"chưa đo được";
                var m=e.motion;
                string motion=m==null||m.bodyLength<=0||m.bodyWidth<=0||m.bodyHeight<=0?"chưa đo":V(new Vector3(m.bodyLength,m.bodyHeight,m.bodyWidth));
                sb.AppendLine(e.speciesId+" / "+e.stage+" | prefab "+size+" | thân L×H×W "+motion+" | "+(m==null?"": "sải cánh "+F(m.flightSpan)+"; ground "+F(m.groundLength)+"×"+F(m.groundWidth))+" | "+(e.approved?"approved":"review"));
            }
            sb.AppendLine("\nCAMERAS");
            foreach(var cam in transforms.Select(t=>t.GetComponent<Camera>()).Where(c=>c!=null))
                sb.AppendLine(PathOf(cam.transform)+" | active="+cam.isActiveAndEnabled+" | "+(cam.orthographic?"ortho "+F(cam.orthographicSize):"FOV "+F(cam.fieldOfView))+" | mask "+cam.cullingMask);
            report=sb.ToString();
        }
    }
}
