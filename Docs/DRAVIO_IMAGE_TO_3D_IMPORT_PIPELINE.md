# DRAVIO — QUY CHUẨN & SCRIPT UNITY TỰ ĐỘNG IMPORT MODEL IMAGE-TO-3D

Tài liệu này giải quyết 3 lỗi kinh điển khi chuyển 20 ảnh trong `Dravio_3D_Reference_Assets.zip` sang `.glb` / `.fbx` bằng các công cụ Image-to-3D (Tripo3D, Meshy, Rodin, Hunyuan3D) và đưa vào [**dravio-unity**](https://github.com/nldanh13/dravio-unity): **(1) Lệch Pivot khiến nhà/cây chìm nửa thân xuống đất**, **(2) Sai kích thước tỷ lệ mét**, và **(3) Sai shader PBR mặc định thay vì `SG_Dravio_StylizedSurface`**.

## 1. Quy chuẩn xuất file từ công cụ Image-to-3D

Trước khi kéo model vào `Assets/Dravio/Art/DioramaAssets/`, thiết lập xuất file chuẩn như sau:
* **Định dạng ưu tiên:** `.fbx` (hoặc `.glb` nếu dự án đã cài `com.unity.cloud.gltfast`).
* **Ngân sách lưới (Retopology / Decimate):**
  * Công trình lớn (`LM_SanctuaryCottage`, `LM_GreenhouseTower`, `LM_AstralPortal`): **`3,000 – 4,500 tris`**.
  * Cây cối, Cổng đá, Đền Pha Lê, Phế tích: **`1,800 – 3,500 tris`**.
  * Đạo cụ nhỏ (`SM_Coral_Cluster`, `SM_GlowMushroom_Cluster`, `PF_HabitatPlot_Meadow`): **`800 – 1,500 tris`**.
  * Rồng Hero (`SK_Emberling_Red`, `SK_Dragon_AzureBaby`, `SK_Dragon_WaterAbyss`): **`5,000 – 8,000 tris`** (bật Auto-Rig Quadruped nếu công cụ hỗ trợ).
* **Texture:** Độ phân giải `1024×1024` (công trình/rồng) hoặc `512×512` (đạo cụ nhỏ), chỉ cần lấy **Albedo (BaseColor)** sạch vì ánh sáng mềm sẽ do `SG_Dravio_StylizedSurface` xử lý.

## 2. Cấu trúc thư mục Import tự động trong Unity

Tạo đúng cây thư mục sau để script `DravioDioramaAssetPostprocessor.cs` tự nhận diện tiền tố tên file và xử lý tự động:

```text
Assets/Dravio/Art/DioramaAssets/
├── 01_Zone1_Meadow/       (LM_*, SM_*, PF_*)
├── 02_Zone2_AquaticAbyss/ (LM_*, SM_*)
├── 03_Zone3_SkyAstral/    (LM_*, SM_*)
├── 04_Zone4_RuinedPlateau/(LM_*)
├── 05_Dragons_Hero/       (SK_*)
└── Prefabs_Normalized/    (Nơi Tool sinh Prefab đã căn Pivot đáy + gắn Shader + Collider)
```

## 3. Script Unity Editor tự động chuẩn hóa Model (`DravioDioramaImportTool.cs`)

Đặt file này vào `Assets/Dravio/Editor/DravioDioramaImportTool.cs`. Script cung cấp 2 chức năng:
1. **Tự động cấu hình FBX Import** (`AssetPostprocessor`) cho mọi file thả vào `Assets/Dravio/Art/DioramaAssets/`.
2. **Menu 1 chạm `Dravio > Art > Normalize Imported 3D Assets`**: Tự động tạo Prefab bọc ngoài có **Pivot nằm chính xác tại tâm đáy (`Y = 0`)**, ép đúng **chiều cao chuẩn theo bảng `ASSET_MANIFEST.txt`**, gán **Shader URP Stylized** (giữ nguyên Albedo texture của model 3D), bật `Cast Shadows` và thêm `BoxCollider` gọn nhẹ!

```csharp
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Dravio.EditorTools
{
    public class DravioDioramaAssetPostprocessor : AssetPostprocessor
    {
        private const string TargetRoot = "Assets/Dravio/Art/DioramaAssets/";

        private void OnPreprocessModel()
        {
            if (!assetPath.Replace("\\", "/").StartsWith(TargetRoot)) return;

            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;
            importer.isReadable = false;

            // Rồng (SK_) dùng Generic/Humanoid Rig; Props tĩnh (LM_/SM_/PF_) tắt Animation
            string fileName = Path.GetFileNameWithoutExtension(assetPath);
            if (fileName.StartsWith("SK_"))
            {
                importer.animationType = ModelImporterAnimationType.Generic;
            }
            else
            {
                importer.animationType = ModelImporterAnimationType.None;
                importer.importAnimation = false;
            }
        }
    }

    public static class DravioPrefabNormalizer
    {
        private const string SourceRoot = "Assets/Dravio/Art/DioramaAssets";
        private const string OutputRoot = "Assets/Dravio/Art/DioramaAssets/Prefabs_Normalized";

        // Chiều cao mục tiêu (mét) theo ASSET_MANIFEST.txt
        private static readonly Dictionary<string, float> TargetHeights = new()
        {
            { "LM_SanctuaryCottage", 6.5f },
            { "LM_GreenhouseTower", 10.5f },
            { "LM_SunArchway", 8.0f },
            { "LM_DragonNest", 1.4f },
            { "SM_Tree_CherryBlossom", 9.5f },
            { "SM_Tree_Meadow_A", 8.0f },
            { "SM_Prop_MarketStall", 3.5f },
            { "SM_Prop_PondPierPavilion", 4.0f },
            { "PF_HabitatPlot_Meadow", 0.65f },
            { "LM_MangroveDock", 4.8f },
            { "SM_Coral_Cluster", 2.2f },
            { "LM_CrystalShrine", 7.5f },
            { "SM_GlowMushroom_Cluster", 2.0f },
            { "SM_Prop_WindmillSail", 6.5f },
            { "SM_StoneBridge_Arch", 3.0f },
            { "LM_AstralPortal", 11.0f },
            { "LM_RuinedGates", 7.5f },
            { "SK_Emberling_Red", 3.2f },
            { "SK_Dragon_AzureBaby", 1.5f },
            { "SK_Dragon_WaterAbyss", 2.4f }
        };

        [MenuItem("Dravio/Art/Normalize Imported 3D Assets")]
        public static void NormalizeAllImportedAssets()
        {
            Directory.CreateDirectory(OutputRoot);
            Shader surfaceShader = Shader.Find("Shader Graphs/SG_Dravio_StylizedSurface");
            Shader dragonShader = Shader.Find("Shader Graphs/SG_Dravio_DragonCharacter");

            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { SourceRoot });
            int count = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string assetName = Path.GetFileNameWithoutExtension(path);
                GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (modelPrefab == null) continue;

                GameObject root = new GameObject(assetName);
                GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab);
                visual.transform.SetParent(root.transform, false);

                // 1. Tính Bounds thực tế và chuẩn hóa chiều cao
                Bounds bounds = CalculateWorldBounds(visual);
                if (bounds.size.y > 0.001f && TargetHeights.TryGetValue(assetName, out float targetH))
                {
                    float scaleFactor = targetH / bounds.size.y;
                    visual.transform.localScale *= scaleFactor;
                    bounds = CalculateWorldBounds(visual);
                }

                // 2. Đưa tâm đáy (Bottom-Center) về đúng gốc (0, 0, 0)
                Vector3 bottomCenter = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                visual.transform.position -= bottomCenter;

                // 3. Chuyển Material sang URP Stylized Shader (giữ nguyên Albedo) & bật bóng đổ
                bool isDragon = assetName.StartsWith("SK_");
                Shader targetShader = isDragon && dragonShader != null ? dragonShader : surfaceShader;

                foreach (Renderer r in visual.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    r.receiveShadows = true;

                    if (targetShader != null)
                    {
                        Material[] mats = r.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            if (mats[i] == null) continue;
                            Texture albedo = mats[i].HasProperty("_BaseMap")
                                ? mats[i].GetTexture("_BaseMap")
                                : (mats[i].HasProperty("_MainTex") ? mats[i].GetTexture("_MainTex") : null);

                            string matPath = $"{OutputRoot}/M_{assetName}_{i}.mat";
                            Material stylizedMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                            if (stylizedMat == null)
                            {
                                stylizedMat = new Material(targetShader);
                                AssetDatabase.CreateAsset(stylizedMat, matPath);
                            }
                            if (albedo != null && stylizedMat.HasProperty("_BaseMap"))
                                stylizedMat.SetTexture("_BaseMap", albedo);
                            mats[i] = stylizedMat;
                        }
                        r.sharedMaterials = mats;
                    }
                }

                // 4. Thêm BoxCollider gọn bao quanh Bounds đã chuẩn hóa
                Bounds finalBounds = CalculateWorldBounds(visual);
                BoxCollider col = root.AddComponent<BoxCollider>();
                col.center = finalBounds.center;
                col.size = finalBounds.size;

                string prefabOut = $"{OutputRoot}/{assetName}.prefab";
                PrefabUtility.SaveAsPrefabAsset(root, prefabOut);
                Object.DestroyImmediate(root);
                count++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Dravio] Đã chuẩn hóa xong {count} Prefab 3D vào {OutputRoot}");
        }

        private static Bounds CalculateWorldBounds(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }
    }
}
#endif
```

## 4. Checklist kiểm tra nhanh sau khi chạy Tool
1. Kéo Prefab từ `Prefabs_Normalized/` thả vào `Y = 0` trong `AncientSanctuary.unity` → chân nhà, gốc cây, móng cổng phải **chạm khít mặt cỏ**, không lơ lửng hay chìm đất.
2. Kiểm tra chiều cao `LM_SanctuaryCottage` (`6.5m`) so với `SK_Emberling_Red` (`3.2m`) và `LM_DragonNest` (`1.4m`) có khớp tỷ lệ ảnh mẫu hay không.
3. Kiểm tra đổ bóng mềm xanh tím dưới chân Prefab vừa đặt.
