using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dravio.EditorTools
{
    /// <summary>
    /// Docs/DRAVIO_IMAGE_TO_3D_IMPORT_PIPELINE.md section 3: import settings for every model dropped into
    /// Assets/Dravio/Art/DioramaAssets/. Static props get no rig or animation; SK_ dragons get a Generic rig.
    /// </summary>
    internal sealed class DravioDioramaAssetPostprocessor : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            string path=assetPath.Replace('\\','/');
            if(!path.StartsWith(DioramaAssetManifest.ImportRoot+"/",System.StringComparison.Ordinal) ||
               path.StartsWith(DioramaAssetManifest.NormalizedFolder+"/",System.StringComparison.Ordinal))return;
            if(!(assetImporter is ModelImporter importer))return; // .glb needs glTFast, which brings its own importer
            // Defaults are for a new import only. Existing .meta is the authoritative,
            // versioned art configuration, including deliberately chosen compression and rigs.
            if(!importer.importSettingsMissing)return;
            importer.globalScale=1f;
            importer.useFileScale=true;
            importer.importCameras=false;
            importer.importLights=false;
            importer.meshCompression=ModelImporterMeshCompression.Medium;
            importer.optimizeMeshPolygons=true;
            importer.optimizeMeshVertices=true;
            importer.isReadable=false;
            importer.importBlendShapes=false;
            string name=Path.GetFileNameWithoutExtension(path);
            if(name.StartsWith("SK_",System.StringComparison.Ordinal))
            {
                importer.animationType=ModelImporterAnimationType.Generic;
                importer.importAnimation=true;
            }
            else
            {
                importer.animationType=ModelImporterAnimationType.None;
                importer.importAnimation=false;
            }
        }
    }

    /// <summary>
    /// Dravio &gt; Công cụ &gt; Art &gt; Normalize Imported 3D Assets: wraps each imported model in a prefab with its pivot at the bottom
    /// centre (Y = 0), scaled to the manifest size in metres, on the Dravio stylized shaders (albedo kept), casting
    /// shadows, with a BoxCollider and, for trees and big landmarks, a LODGroup (LOD1 beyond 55 m). Re-running
    /// overwrites the prefabs and keeps their GUIDs, so scene instances update.
    /// </summary>
    internal static class DravioPrefabNormalizer
    {
        const string SurfaceShader="Dravio/Diorama/SG_Dravio_StylizedSurface";
        const string DragonShader="Dravio/Character/Stylized Lit";

        [MenuItem("Dravio/Công cụ/Art/Create Import Folders")]
        static void CreateFolders()
        {
            Ensure(DioramaAssetManifest.ImportRoot);
            foreach(var f in DioramaAssetManifest.Folders)Ensure(DioramaAssetManifest.ImportRoot+"/"+f);
            Ensure(DioramaAssetManifest.NormalizedFolder);
            AssetDatabase.Refresh();
            Debug.Log("Dravio import: folders ready under "+DioramaAssetManifest.ImportRoot+". Drop each .fbx in its zone folder with the manifest name (e.g. LM_SunArchway.fbx).");
        }

        static void Ensure(string folder)
        {
            if(AssetDatabase.IsValidFolder(folder))return;
            int cut=folder.LastIndexOf('/');
            Ensure(folder.Substring(0,cut));
            AssetDatabase.CreateFolder(folder.Substring(0,cut),folder.Substring(cut+1));
        }

        [MenuItem("Dravio/Công cụ/Art/Normalize Imported 3D Assets")]
        public static void NormalizeAll()
        {
            CreateFolders();
            var surface=Shader.Find(SurfaceShader);
            var dragon=Shader.Find(DragonShader);
            if(surface==null){Debug.LogError("Dravio import: shader "+SurfaceShader+" not found.");return;}
            var report=new List<string>();
            var models=AssetDatabase.FindAssets("t:Model",new[]{DioramaAssetManifest.ImportRoot})
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p=>!p.StartsWith(DioramaAssetManifest.NormalizedFolder+"/",System.StringComparison.Ordinal))
                .ToList();
            var byName=models.ToDictionary(p=>Path.GetFileNameWithoutExtension(p),p=>p);
            int made=0;
            foreach(var path in models)
            {
                string name=Path.GetFileNameWithoutExtension(path);
                if(name.EndsWith(DioramaAssetManifest.Lod1Suffix,System.StringComparison.Ordinal))continue; // used by its LOD0
                if(!DioramaAssetManifest.TryGet(name,out var spec)){report.Add($"{name}: not in the manifest, skipped (check the file name)");continue;}
                var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if(model==null)continue;
                byName.TryGetValue(name+DioramaAssetManifest.Lod1Suffix,out var lod1Path);
                report.Add(Normalize(spec,model,lod1Path!=null?AssetDatabase.LoadAssetAtPath<GameObject>(lod1Path):null,spec.Kind==DioramaAssetKind.Dragon && dragon!=null?dragon:surface));
                made++;
            }
            var missing=DioramaAssetManifest.All.Where(s=>!byName.ContainsKey(s.Name)).Select(s=>s.Name).ToList();
            AssetDatabase.SaveAssets();
            Debug.Log($"Dravio import: {made} prefab(s) in {DioramaAssetManifest.NormalizedFolder}\n - "+string.Join("\n - ",report)+
                      (missing.Count>0?$"\nNot imported yet ({missing.Count}): {string.Join(", ",missing)}":""));
        }

        static string Normalize(DioramaAssetSpec spec,GameObject model,GameObject lod1Model,Shader shader)
        {
            var root=new GameObject(spec.Name);
            try
            {
                var visual=(GameObject)PrefabUtility.InstantiatePrefab(model);
                visual.name="LOD0";
                visual.transform.SetParent(root.transform,false);
                // 1. Metres: scale to the manifest height (static) or body length (dragons).
                var b=Bounds(visual);
                float k=DioramaAssetManifest.ScaleFor(spec,b.size.x,b.size.y,b.size.z);
                visual.transform.localScale*=k;
                // 2. Pivot at the bottom centre.
                b=Bounds(visual);
                visual.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);
                b=Bounds(visual);
                int tris=Triangles(visual);
                Restyle(spec,visual,shader);

                GameObject lod1=null;
                if(lod1Model!=null)
                {
                    lod1=(GameObject)PrefabUtility.InstantiatePrefab(lod1Model);
                    lod1.name="LOD1";
                    lod1.transform.SetParent(root.transform,false);
                    var lb=Bounds(lod1);
                    lod1.transform.localScale*=DioramaAssetManifest.ScaleFor(spec,lb.size.x,lb.size.y,lb.size.z);
                    lb=Bounds(lod1);
                    lod1.transform.position-=new Vector3(lb.center.x,lb.min.y,lb.center.z);
                    Restyle(spec,lod1,shader);
                }
                // 3. Collider (static props only: dragons get theirs from the gameplay rig).
                if(spec.Kind!=DioramaAssetKind.Dragon)
                {
                    var col=root.AddComponent<BoxCollider>();
                    col.center=b.center;col.size=b.size;
                }
                // 4. LOD: LOD0 → LOD1 beyond 55 m (45% tris model when provided), culled when tiny.
                if(spec.WantsLod)
                {
                    var group=root.AddComponent<LODGroup>();
                    float t1=DravioQualityTiers.Lod1Threshold(b.size.y);
                    var r0=visual.GetComponentsInChildren<Renderer>(true);
                    var lods=lod1!=null
                        ?new[]{new LOD(t1,r0),new LOD(DravioQualityTiers.CullThreshold,lod1.GetComponentsInChildren<Renderer>(true))}
                        :new[]{new LOD(DravioQualityTiers.CullThreshold,r0)};
                    group.SetLODs(lods);
                    group.fadeMode=LODFadeMode.None;
                    group.RecalculateBounds();
                }
                string outPath=$"{DioramaAssetManifest.NormalizedFolder}/{spec.Name}.prefab";
                PrefabUtility.SaveAsPrefabAsset(root,outPath);
                string verdict=DioramaAssetManifest.TriangleVerdict(spec,tris);
                return $"{spec.Name}: x{k:0.###} → {b.size.x:0.0}×{b.size.y:0.0}×{b.size.z:0.0} m, {tris} tris ({verdict}, budget {spec.TrisMin}-{spec.TrisMax})"+
                       (spec.WantsLod?(lod1!=null?", LOD1 model used":", no _LOD1 model yet (LOD0 only)"):"");
            }
            finally{Object.DestroyImmediate(root);}
        }

        /// <summary>Dravio stylized materials with the model's albedo; shadows per the manifest rule.</summary>
        static void Restyle(DioramaAssetSpec spec,GameObject visual,Shader shader)
        {
            foreach(var r in visual.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode=spec.CastsShadow?ShadowCastingMode.On:ShadowCastingMode.Off;
                r.receiveShadows=true;
                var mats=r.sharedMaterials;
                if(mats.Length==0)mats=new Material[1];
                for(int i=0;i<mats.Length;i++)
                {
                    var src=mats[i];
                    string matPath=$"{DioramaAssetManifest.NormalizedFolder}/M_{spec.Name}_{i}.mat";
                    var m=AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if(m==null){m=new Material(shader){name="M_"+spec.Name+"_"+i};AssetDatabase.CreateAsset(m,matPath);}
                    else if(m.shader!=shader)m.shader=shader;
                    if(src!=null)
                    {
                        var albedo=src.HasProperty("_BaseMap")?src.GetTexture("_BaseMap"):src.HasProperty("_MainTex")?src.GetTexture("_MainTex"):null;
                        if(albedo!=null && m.HasProperty("_BaseMap"))m.SetTexture("_BaseMap",albedo);
                        if(albedo==null && m.HasProperty("_BaseColor"))
                            m.SetColor("_BaseColor",src.HasProperty("_BaseColor")?src.GetColor("_BaseColor"):src.HasProperty("_Color")?src.GetColor("_Color"):Color.white);
                    }
                    // Prepared display meshes ship a separate albedo from the original GLB.
                    var baked=AssetDatabase.LoadAssetAtPath<Texture2D>($"{DioramaAssetManifest.ImportRoot}/{spec.Folder}/{spec.Name}_BaseColor.jpg");
                    if(baked!=null)
                    {
                        if(m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap",baked);
                        else if(m.HasProperty("_MainTex")) m.SetTexture("_MainTex",baked);
                        if(m.HasProperty("_BaseColor")) m.SetColor("_BaseColor",Color.white);
                    }
                    EditorUtility.SetDirty(m);
                    mats[i]=m;
                }
                r.sharedMaterials=mats;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
        }

        static Bounds Bounds(GameObject go)
        {
            var rs=go.GetComponentsInChildren<Renderer>(true);
            if(rs.Length==0)return new Bounds(go.transform.position,Vector3.one);
            var b=rs[0].bounds;
            for(int i=1;i<rs.Length;i++)b.Encapsulate(rs[i].bounds);
            return b;
        }

        static int Triangles(GameObject go)
        {
            long n=0;
            foreach(var f in go.GetComponentsInChildren<MeshFilter>(true))if(f.sharedMesh!=null)n+=Tris(f.sharedMesh);
            foreach(var s in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(s.sharedMesh!=null)n+=Tris(s.sharedMesh);
            return (int)n;
        }
        static long Tris(Mesh m){long n=0;for(int i=0;i<m.subMeshCount;i++)n+=m.GetIndexCount(i)/3;return n;}
    }
}
