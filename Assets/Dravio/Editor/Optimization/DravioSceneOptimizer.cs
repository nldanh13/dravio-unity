using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Dravio.EditorTools
{
    /// <summary>
    /// Dravio > Công cụ > Hiệu năng > Tối ưu scene cho điện thoại (owner request after the performance report):
    ///  1. Large textures (above 2048) of the glTFast cherry tree are read back, saved as compressed 2048 PNGs and
    ///     used by copied materials (glTFast keeps embedded textures uncompressed: 4096² cost ~149 MB);
    ///  2. the cherry tree gets a LODGroup with a vertex-clustered LOD1 (~25% of the triangles) for overview zoom;
    ///  3. small static props (largest side under 2.5 m) stop casting shadows; trees, buildings and dragons keep them.
    /// Every scene change is recorded for Undo (Ctrl+Z); assets go to Assets/Dravio/Art/Optimized. Run it again safely:
    /// finished steps are skipped. A before/after summary is written to Logs/DravioOptimization.md.
    /// Extra lights are handled at runtime per quality tier (DravioLightBudget), not here.
    /// </summary>
    public static class DravioSceneOptimizer
    {
        const string Title="Dravio · Tối ưu";
        const string OutDir="Assets/Dravio/Art/Optimized";
        const string LogPath="Logs/DravioOptimization.md";
        const int MaxTexture=2048;
        /// <summary>Props whose largest side is under this stop casting shadows (2.5 m: rocks, bushes, decor; trees, buildings and dragons keep theirs).</summary>
        const float SmallProp=2.5f;
        const float Lod1Share=.25f;
        const string CherryRoot="CherrySourceGLB_v8";

        [MenuItem("Dravio/Công cụ/Hiệu năng/Tối ưu scene cho điện thoại",priority=42)]
        static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode){EditorUtility.DisplayDialog(Title,"Thoát Play Mode trước rồi chạy lại (thay đổi trong Play Mode không được lưu).","OK");return;}
            if(!EditorUtility.DisplayDialog(Title,
                "Tối ưu scene đang mở:\n• ảnh lớn của cây anh đào → 2048 có nén\n• thêm LOD cho cây anh đào\n• vật nhỏ (< 2,5 m) thôi đổ bóng\n\nHoàn tác được bằng Ctrl+Z. Nhớ lưu scene sau khi xem lại.","Tối ưu","Thôi"))return;
            var log=new StringBuilder();
            var scene=EditorSceneManager.GetActiveScene();
            log.AppendLine("# Tối ưu scene · "+scene.name+" · "+DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            log.AppendLine();
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Dravio: tối ưu scene");
            try
            {
                Directory.CreateDirectory(OutDir);
                EditorUtility.DisplayProgressBar(Title,"Ảnh cây anh đào",.2f);
                long saved=CherryTextures(log);
                EditorUtility.DisplayProgressBar(Title,"LOD cây anh đào",.5f);
                int lodTris=CherryLod(log);
                EditorUtility.DisplayProgressBar(Title,"Bóng đổ vật nhỏ",.8f);
                int shadows=SmallShadows(log);
                Undo.CollapseUndoOperations(group);
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
                File.WriteAllText(LogPath,log.ToString(),new UTF8Encoding(false));
                string summary="Ảnh: tiết kiệm ~"+(saved/1048576)+" MB · LOD1 cây: "+(lodTris>0?PerfBudgetPolicy.Compact(lodTris)+" tam giác":"đã có / bỏ qua")+
                    " · "+shadows+" vật nhỏ thôi đổ bóng.\n\nXem lại rồi lưu scene (Ctrl+S). Chạy lại Báo cáo hiệu năng để so sánh.";
                Debug.Log("[Dravio Optimize] "+summary.Replace("\n"," ")+" Chi tiết: "+Path.GetFullPath(LogPath));
                EditorUtility.DisplayDialog(Title,summary,"OK");
            }
            catch(Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title,"Có lỗi: "+e.Message+"\nCác bước đã làm vẫn hoàn tác được bằng Ctrl+Z.","OK");
            }
            finally{EditorUtility.ClearProgressBar();}
        }

        static IEnumerable<Transform> CherryRoots()
        {
            foreach(var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if(t.name==CherryRoot && t.gameObject.scene.IsValid())yield return t;
        }

        // ---------------- 1. textures ----------------

        static long CherryTextures(StringBuilder log)
        {
            long saved=0;
            var replaced=new Dictionary<Material,Material>();
            foreach(var root in CherryRoots())
            foreach(var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats=r.sharedMaterials;bool changed=false;
                for(int i=0;i<mats.Length;i++)
                {
                    var src=mats[i];if(src==null)continue;
                    if(AssetDatabase.GetAssetPath(src).StartsWith(OutDir,StringComparison.Ordinal))continue; // already optimised
                    if(!replaced.TryGetValue(src,out var copy))
                    {
                        copy=OptimisedCopy(src,log,ref saved);
                        replaced[src]=copy;
                    }
                    if(copy!=null){mats[i]=copy;changed=true;}
                }
                if(changed){Undo.RecordObject(r,"Dravio optimise materials");r.sharedMaterials=mats;}
            }
            if(replaced.Count==0)log.AppendLine("- Ảnh cây anh đào: không có gì cần đổi (đã tối ưu hoặc không có cây trong scene).");
            return saved;
        }

        /// <summary>Copy of <paramref name="src"/> whose textures above <see cref="MaxTexture"/> point at compressed PNG copies; null when nothing is large.</summary>
        static Material OptimisedCopy(Material src,StringBuilder log,ref long saved)
        {
            var big=new List<(int id,string name,Texture tex)>();
            foreach(int id in src.GetTexturePropertyNameIDs())
            {
                var t=src.GetTexture(id);
                if(t is Texture2D && Math.Max(t.width,t.height)>MaxTexture)big.Add((id,Name(src,id),t));
            }
            if(big.Count==0)return null;
            var copy=new Material(src){name=src.name+"_Mobile"};
            foreach(var (id,prop,tex) in big)
            {
                bool normal=prop.IndexOf("normal",StringComparison.OrdinalIgnoreCase)>=0 || prop.IndexOf("bump",StringComparison.OrdinalIgnoreCase)>=0;
                bool linear=normal || prop.IndexOf("metal",StringComparison.OrdinalIgnoreCase)>=0 || prop.IndexOf("occlusion",StringComparison.OrdinalIgnoreCase)>=0;
                long before=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(tex);
                var asset=SaveDownscaled(tex,src.name+"_"+(prop.Length>0?prop.TrimStart('_'):id.ToString()),normal,linear);
                if(asset==null)continue;
                copy.SetTexture(id,asset);
                long after=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(asset);
                saved+=Math.Max(0,before-after);
                log.AppendLine("- `"+src.name+"`."+prop+": "+tex.width+"×"+tex.height+" ("+(before/1048576)+" MB) → `"+AssetDatabase.GetAssetPath(asset)+"` "+asset.width+"×"+asset.height+" ("+(after/1048576)+" MB)");
            }
            string path=AssetDatabase.GenerateUniqueAssetPath(OutDir+"/"+Safe(copy.name)+".mat");
            AssetDatabase.CreateAsset(copy,path);
            return copy;
        }

        static string Name(Material m,int id)
        {
            foreach(var n in m.GetTexturePropertyNames())if(Shader.PropertyToID(n)==id)return n;
            return "";
        }

        static string Safe(string s){foreach(char c in Path.GetInvalidFileNameChars())s=s.Replace(c,'_');return s.Replace(' ','_');}

        /// <summary>Reads a (possibly non-readable) texture through the GPU at ≤2048, saves a PNG with a compressed import.</summary>
        static Texture2D SaveDownscaled(Texture tex,string name,bool normal,bool linear)
        {
            float scale=Math.Min(1f,MaxTexture/(float)Math.Max(tex.width,tex.height));
            int w=Math.Max(4,(int)(tex.width*scale)),h=Math.Max(4,(int)(tex.height*scale));
            var rt=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,linear?RenderTextureReadWrite.Linear:RenderTextureReadWrite.sRGB);
            var prev=RenderTexture.active;
            Texture2D read=null;
            try
            {
                Graphics.Blit(tex,rt);
                RenderTexture.active=rt;
                read=new Texture2D(w,h,TextureFormat.RGBA32,false,linear);
                read.ReadPixels(new Rect(0,0,w,h),0,0);read.Apply();
                string path=AssetDatabase.GenerateUniqueAssetPath(OutDir+"/"+Safe(name)+".png");
                File.WriteAllBytes(path,read.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
                var imp=(TextureImporter)AssetImporter.GetAtPath(path);
                imp.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
                imp.sRGBTexture=!linear;
                imp.maxTextureSize=MaxTexture;
                imp.mipmapEnabled=true;
                imp.isReadable=false;
                imp.alphaIsTransparency=!linear;
                imp.textureCompression=TextureImporterCompression.Compressed;
                var android=imp.GetPlatformTextureSettings("Android");
                android.overridden=true;android.maxTextureSize=MaxTexture;android.format=TextureImporterFormat.ASTC_6x6;
                imp.SetPlatformTextureSettings(android);
                imp.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            finally
            {
                RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);
                if(read!=null)Object.DestroyImmediate(read);
            }
        }

        // ---------------- 2. LOD ----------------

        static int CherryLod(StringBuilder log)
        {
            int made=0;
            foreach(var root in CherryRoots())
            {
                if(root.GetComponentInChildren<LODGroup>(true)!=null){log.AppendLine("- LOD cây `"+root.name+"`: đã có nhóm LOD, bỏ qua.");continue;}
                var lod0=root.GetComponentsInChildren<MeshRenderer>(false).Where(r=>r.enabled&&r.GetComponent<MeshFilter>()!=null&&r.GetComponent<MeshFilter>().sharedMesh!=null).ToList();
                if(lod0.Count==0)continue;
                var lod1=new List<Renderer>();
                foreach(var r in lod0)
                {
                    var mesh=r.GetComponent<MeshFilter>().sharedMesh;
                    if(mesh.subMeshCount!=1||r.sharedMaterials.Length!=1||mesh.GetTopology(0)!=MeshTopology.Triangles){lod1.Add(r);continue;}
                    var simple=Simplify(mesh,log);
                    if(simple==null){lod1.Add(r);continue;}
                    var go=new GameObject(r.name+"_LOD1");
                    Undo.RegisterCreatedObjectUndo(go,"Dravio LOD1");
                    go.transform.SetParent(r.transform.parent,false);
                    go.transform.localPosition=r.transform.localPosition;go.transform.localRotation=r.transform.localRotation;go.transform.localScale=r.transform.localScale;
                    go.layer=r.gameObject.layer;
                    go.AddComponent<MeshFilter>().sharedMesh=simple;
                    // The LOD1 mesh has one sub-mesh: it uses the first material.
                    var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterials=r.sharedMaterials.Take(1).ToArray();mr.shadowCastingMode=r.shadowCastingMode;
                    lod1.Add(mr);
                    made+=(int)(simple.triangles.Length/3);
                }
                if(lod1.Count==0||lod1.All(r=>lod0.Contains(r)))continue;
                var group=Undo.AddComponent<LODGroup>(root.gameObject);
                // The tree fills a large part of the screen when zoomed in: LOD0 up close, LOD1 at overview zoom.
                group.SetLODs(new[]{new LOD(.35f,lod0.Cast<Renderer>().ToArray()),new LOD(.01f,lod1.ToArray())});
                group.RecalculateBounds();
                log.AppendLine("- LOD cây `"+root.name+"`: LOD0 "+lod0.Count+" renderer, LOD1 "+PerfBudgetPolicy.Compact(made)+" tam giác (chuyển khi cây cao dưới 35% màn hình).");
            }
            return made;
        }

        static Mesh Simplify(Mesh mesh,StringBuilder log)
        {
            Vector3[] v;int[] tri;Vector3[] n;Vector2[] uv;Vector4[] tan;Color[] col;
            try
            {
                if(mesh.isReadable){v=mesh.vertices;tri=mesh.triangles;n=mesh.normals;uv=mesh.uv;tan=mesh.tangents;col=mesh.colors;}
                else ReadThroughMeshData(mesh,out v,out tri,out n,out uv,out tan,out col); // glTFast meshes are not readable
            }
            catch(Exception e){log.AppendLine("- Không đọc được lưới `"+mesh.name+"` ("+e.Message+"): bỏ qua LOD.");return null;}
            if(v==null || v.Length==0 || tri==null || tri.Length==0){log.AppendLine("- Lưới `"+mesh.name+"` không đọc được (Read/Write tắt?): bỏ qua LOD.");return null;}
            var pos=new float[v.Length*3];for(int i=0;i<v.Length;i++){pos[i*3]=v[i].x;pos[i*3+1]=v[i].y;pos[i*3+2]=v[i].z;}
            var r=MeshClusterSimplifier.ToShare(pos,tri,Lod1Share);
            if(r.Triangles.Length<3||r.Triangles.Length>=tri.Length){log.AppendLine("- LOD không hợp lệ hoặc không giảm được lưới; giữ bản gốc.");return null;}
            T[] Pick<T>(T[] src)=>src==null||src.Length!=v.Length?null:r.Kept.Select(k=>src[k]).ToArray();
            var m=new Mesh{name=mesh.name+"_LOD1",indexFormat=r.Kept.Length>65000?IndexFormat.UInt32:IndexFormat.UInt16};
            m.vertices=Pick(v);
            if(Pick(n) is Vector3[] nn)m.normals=nn;
            if(Pick(uv) is Vector2[] uu)m.uv=uu;
            if(Pick(tan) is Vector4[] tt)m.tangents=tt;
            if(Pick(col) is Color[] cc)m.colors=cc;
            m.triangles=r.Triangles;
            if(n==null || n.Length!=v.Length)m.RecalculateNormals();
            m.RecalculateBounds();
            string path=AssetDatabase.GenerateUniqueAssetPath(OutDir+"/"+Safe(m.name)+".asset");
            AssetDatabase.CreateAsset(m,path);
            return m;
        }

        /// <summary>Editor read of a non-readable mesh through MeshData (positions, all sub-mesh triangles, optional attributes).</summary>
        static void ReadThroughMeshData(Mesh mesh,out Vector3[] v,out int[] tri,out Vector3[] n,out Vector2[] uv,out Vector4[] tan,out Color[] col)
        {
            using(var data=Mesh.AcquireReadOnlyMeshData(mesh))
            {
                var d=data[0];int count=d.vertexCount;
                using(var pv=new Unity.Collections.NativeArray<Vector3>(count,Unity.Collections.Allocator.Temp)){d.GetVertices(pv);v=pv.ToArray();}
                n=null;uv=null;tan=null;col=null;
                if(d.HasVertexAttribute(VertexAttribute.Normal))using(var a=new Unity.Collections.NativeArray<Vector3>(count,Unity.Collections.Allocator.Temp)){d.GetNormals(a);n=a.ToArray();}
                if(d.HasVertexAttribute(VertexAttribute.TexCoord0))using(var a=new Unity.Collections.NativeArray<Vector2>(count,Unity.Collections.Allocator.Temp)){d.GetUVs(0,a);uv=a.ToArray();}
                if(d.HasVertexAttribute(VertexAttribute.Tangent))using(var a=new Unity.Collections.NativeArray<Vector4>(count,Unity.Collections.Allocator.Temp)){d.GetTangents(a);tan=a.ToArray();}
                if(d.HasVertexAttribute(VertexAttribute.Color))using(var a=new Unity.Collections.NativeArray<Color>(count,Unity.Collections.Allocator.Temp)){d.GetColors(a);col=a.ToArray();}
                var all=new List<int>();
                for(int s=0;s<d.subMeshCount;s++)
                {
                    var sm=d.GetSubMesh(s);
                    if(sm.topology!=MeshTopology.Triangles)continue;
                    using(var idx=new Unity.Collections.NativeArray<int>(sm.indexCount,Unity.Collections.Allocator.Temp)){d.GetIndices(idx,s,true);all.AddRange(idx);}
                }
                tri=all.ToArray();
            }
        }

        // ---------------- 3. shadows ----------------

        static int SmallShadows(StringBuilder log)
        {
            int count=0;
            var names=new List<string>();
            foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if(!r.gameObject.scene.IsValid() || r.shadowCastingMode==ShadowCastingMode.Off)continue;
                var size=r.bounds.size;
                if(Mathf.Max(size.x,Mathf.Max(size.y,size.z))>=SmallProp)continue;
                Undo.RecordObject(r,"Dravio small shadows");
                r.shadowCastingMode=ShadowCastingMode.Off;
                count++;if(names.Count<40)names.Add(r.name);
            }
            log.AppendLine("- Bóng đổ: "+count+" vật nhỏ hơn "+SmallProp+" m thôi đổ bóng"+(names.Count>0?" (vd: "+string.Join(", ",names.Distinct().Take(15))+")":"")+".");
            return count;
        }
    }
}
