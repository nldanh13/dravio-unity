using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Dravio.EditorTools
{
    /// <summary>
    /// Dravio > Công cụ > Hiệu năng > Báo cáo hiệu năng scene: counts what the open scene asks the GPU to draw and
    /// compares it with the phone and PC budgets of <see cref="PerfBudgetPolicy"/>. Run it in Play mode to include
    /// the dragons and runtime effects. Lists the heaviest objects and textures so it is clear what to optimise.
    /// Writes Logs/DravioPerformanceReport.md (not tracked by git) and logs a summary. Read-only: changes nothing.
    /// </summary>
    public static class DravioPerformanceReport
    {
        const string Title="Dravio · Hiệu năng";
        const string OutPath="Logs/DravioPerformanceReport.md";

        sealed class Item{public string Path;public long Tris;public bool Skinned;public int Materials;}

        [MenuItem("Dravio/Công cụ/Hiệu năng/Báo cáo hiệu năng scene",priority=40)]
        static void Run()
        {
            try
            {
                string text=Build(out string summary);
                Directory.CreateDirectory(Path.GetDirectoryName(OutPath));
                File.WriteAllText(OutPath,text,new UTF8Encoding(false));
                Debug.Log("[Dravio Perf] "+summary+"\nChi tiết: "+Path.GetFullPath(OutPath));
                if(EditorUtility.DisplayDialog(Title,summary+"\n\nBáo cáo đầy đủ: "+OutPath,"Mở báo cáo","Đóng"))
                    EditorUtility.OpenWithDefaultApp(Path.GetFullPath(OutPath));
            }
            catch(Exception e){Debug.LogException(e);EditorUtility.DisplayDialog(Title,"Không tạo được báo cáo: "+e.Message,"OK");}
        }

        [MenuItem("Dravio/Công cụ/Hiệu năng/Bật hoặc tắt ô FPS (F3)",priority=41)]
        static void ToggleFps()=>DravioFpsOverlay.Toggle();

        static long Triangles(Mesh m)
        {
            if(m==null)return 0;
            long n=0;
            for(int i=0;i<m.subMeshCount;i++)
                if(m.GetTopology(i)==MeshTopology.Triangles)n+=(long)m.GetIndexCount(i)/3;
            return n;
        }

        static long BatchedTriangles(Mesh m,int first,int count)
        {
            long n=0;
            for(int i=first;i<first+count && i<m.subMeshCount;i++)
                if(m.GetTopology(i)==MeshTopology.Triangles)n+=(long)m.GetIndexCount(i)/3;
            return n;
        }

        static string PathOf(Transform t)
        {
            var sb=new StringBuilder(t.name);
            for(var p=t.parent;p!=null;p=p.parent)sb.Insert(0,p.name+"/");
            return sb.ToString();
        }

        static string Build(out string summary)
        {
            // Renderers that only show at a lower LOD are counted apart: near the camera only LOD0 draws.
            var lodHidden=new HashSet<Renderer>();
            int lodGroups=0;
            foreach(var g in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude))
            {
                if(!g.enabled)continue;lodGroups++;
                var lods=g.GetLODs();
                for(int i=1;i<lods.Length;i++)foreach(var r in lods[i].renderers)if(r!=null)lodHidden.Add(r);
            }

            var items=new List<Item>();
            var materials=new HashSet<Material>();
            var shaders=new HashSet<Shader>();
            int shadowCasters=0,skinned=0,renderersCount=0;
            var drawInputs=new List<(bool isStatic,IReadOnlyList<int> materials)>();
            long lowerLodTris=0;
            foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if(!r.enabled || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer)continue;
                Mesh mesh=null;
                if(r is SkinnedMeshRenderer smr)mesh=smr.sharedMesh;
                else{var mf=r.GetComponent<MeshFilter>();if(mf!=null)mesh=mf.sharedMesh;} // Unity null: no ?. on components
                // In Play mode static batching swaps in one shared "Combined Mesh": count only this renderer's sub-meshes.
                long meshTris=r.isPartOfStaticBatch && r is MeshRenderer batched && mesh!=null
                    ?BatchedTriangles(mesh,batched.subMeshStartIndex,r.sharedMaterials.Length):Triangles(mesh);
                if(lodHidden.Contains(r)){lowerLodTris+=meshTris;continue;}
                renderersCount++;
                if(r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.Off)shadowCasters++;
                if(r is SkinnedMeshRenderer)skinned++;
                foreach(var m in r.sharedMaterials)if(m!=null){materials.Add(m);if(m.shader!=null)shaders.Add(m.shader);}
                items.Add(new Item{Path=PathOf(r.transform),Tris=meshTris,Skinned=r is SkinnedMeshRenderer,Materials=r.sharedMaterials.Length});
                bool isStatic=r.isPartOfStaticBatch || (!(r is SkinnedMeshRenderer) && GameObjectUtility.GetStaticEditorFlags(r.gameObject).HasFlag(StaticEditorFlags.BatchingStatic));
                drawInputs.Add((isStatic,r.sharedMaterials.Select(m=>m!=null?m.GetInstanceID():0).ToArray()));
            }

            // Textures referenced by the materials in use (what the scene actually loads).
            var textures=new HashSet<Texture>();
            foreach(var m in materials)
                foreach(int id in m.GetTexturePropertyNameIDs()){var t=m.GetTexture(id);if(t!=null)textures.Add(t);}
            var texList=textures.Select(t=>(t,bytes:Profiler.GetRuntimeMemorySizeLong(t))).OrderByDescending(x=>x.bytes).ToList();
            long texBytes=texList.Sum(x=>x.bytes);

            var particles=Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude);
            long maxParticles=particles.Sum(p=>(long)p.main.maxParticles);
            var lights=Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l=>l.enabled).ToList();
            int shadowLights=lights.Count(l=>l.shadows!=LightShadows.None);

            long tris=items.Sum(i=>i.Tris);
            // Upper bound on draw calls before batching: one per renderer sub-material.
            int drawRaw=items.Sum(i=>Math.Max(1,i.Materials));
            int drawEstimate=PerfBudgetPolicy.DrawsAfterStaticBatching(drawInputs);
            int staticRenderers=drawInputs.Count(d=>d.isStatic);

            var sb=new StringBuilder();
            var scene=SceneManager.GetActiveScene();
            sb.AppendLine("# Báo cáo hiệu năng · "+scene.name);
            sb.AppendLine();
            sb.AppendLine("Tạo lúc "+DateTime.Now.ToString("yyyy-MM-dd HH:mm")+(Application.isPlaying?" · **đang Play** (gồm rồng và hiệu ứng lúc chạy)":" · **chưa Play** (chưa có rồng và hiệu ứng lúc chạy: chạy lại khi đang Play để đủ số)")+
                " · đồ họa "+DravioQualityRuntime.Current+".");
            sb.AppendLine();
            sb.AppendLine("Số đếm theo những gì scene yêu cầu vẽ, khi camera ở gần (chỉ tính LOD0). Số thật trên máy còn phụ thuộc camera nhìn thấy gì và mức gộp batch; xem ô FPS (F3) khi chạy trên điện thoại.");
            sb.AppendLine();
            sb.AppendLine("## Tổng quan so với ngân sách");
            sb.AppendLine();
            sb.AppendLine("| Hạng mục | Scene | "+string.Join(" | ",Enum.GetValues(typeof(PerfBudgetPolicy.Target)).Cast<PerfBudgetPolicy.Target>().Select(t=>PerfBudgetPolicy.TargetName(t,true)))+" |");
            sb.AppendLine("|---|---|---|---|---|");
            void Row(string name,double value,Func<PerfBudgetPolicy.Budget,double> budget,Func<double,string> show)
            {
                var cells=Enum.GetValues(typeof(PerfBudgetPolicy.Target)).Cast<PerfBudgetPolicy.Target>()
                    .Select(t=>{double b=budget(PerfBudgetPolicy.For(t));return show(b)+" ("+PerfBudgetPolicy.Mark(PerfBudgetPolicy.Check(value,b))+")";});
                sb.AppendLine("| "+name+" | "+show(value)+" | "+string.Join(" | ",cells)+" |");
            }
            Row("Tam giác (LOD0)",tris,b=>b.Triangles,v=>PerfBudgetPolicy.Compact((long)v));
            Row("Lượt vẽ ước tính (sau gộp tĩnh)",drawEstimate,b=>b.Batches,v=>((long)v).ToString());
            Row("Vật đổ bóng",shadowCasters,b=>b.ShadowCasters,v=>((long)v).ToString());
            Row("Hệ hạt",particles.Length,b=>b.ParticleSystems,v=>((long)v).ToString());
            Row("Đèn",lights.Count,b=>b.Lights,v=>((long)v).ToString());
            Row("Bộ nhớ ảnh (MB)",texBytes/1048576.0,b=>b.TextureMemoryMb,v=>v.ToString("0"));
            sb.AppendLine();
            sb.AppendLine("Lượt vẽ trước gộp: "+drawRaw+" · "+staticRenderers+" renderer tĩnh được gộp theo vật liệu (đánh dấu Batching Static).");
            sb.AppendLine();
            sb.AppendLine("Khác: "+renderersCount+" renderer · "+skinned+" có xương (rồng) · "+materials.Count+" vật liệu · "+shaders.Count+" shader · "+
                lodGroups+" LOD group (thêm "+PerfBudgetPolicy.Compact(lowerLodTris)+" tam giác ở LOD xa, không vẽ cùng lúc) · tối đa "+maxParticles+" hạt · "+shadowLights+" đèn có bóng.");
            sb.AppendLine();
            sb.AppendLine("## 20 vật nặng nhất (tam giác)");
            sb.AppendLine();
            sb.AppendLine("| # | Vật | Tam giác | Vật liệu | Ghi chú |");
            sb.AppendLine("|---|---|---|---|---|");
            int k=1;
            foreach(var i in items.OrderByDescending(x=>x.Tris).Take(20))
                sb.AppendLine("| "+(k++)+" | `"+i.Path+"` | "+PerfBudgetPolicy.Compact(i.Tris)+" | "+i.Materials+" | "+(i.Skinned?"có xương":"")+" |");
            sb.AppendLine();
            sb.AppendLine("## 15 ảnh tốn bộ nhớ nhất");
            sb.AppendLine();
            sb.AppendLine("| # | Ảnh | Kích thước | Bộ nhớ |");
            sb.AppendLine("|---|---|---|---|");
            k=1;
            foreach(var (t,bytes) in texList.Take(15))
                sb.AppendLine("| "+(k++)+" | `"+(AssetDatabase.GetAssetPath(t) is string p && p.Length>0?p:t.name)+"` | "+t.width+"×"+t.height+" | "+(bytes/1048576.0).ToString("0.0")+" MB |");
            sb.AppendLine();
            sb.AppendLine("Bộ nhớ ảnh trong Editor thường lớn hơn trên điện thoại (Editor giữ bản gốc; bản build nén ASTC).");

            var mid=PerfBudgetPolicy.For(PerfBudgetPolicy.Target.MobileMid);
            summary=scene.name+(Application.isPlaying?" (đang Play)":" (chưa Play)")+": "+PerfBudgetPolicy.Compact(tris)+" tam giác ("+
                PerfBudgetPolicy.Mark(PerfBudgetPolicy.Check(tris,mid.Triangles))+" cho điện thoại tầm trung), ~"+drawEstimate+" lượt vẽ, "+
                shadowCasters+" vật đổ bóng, "+particles.Length+" hệ hạt, ảnh "+(texBytes/1048576)+" MB.";
            return sb.ToString();
        }
    }
}
