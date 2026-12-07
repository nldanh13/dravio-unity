using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace Dravio.EditorTools
{
    public static class DravioMobileAssetAudit
    {
        const string Report="Logs/DravioMobileAssetAudit.md";
        static Mesh MeshOf(Renderer r)
        {
            if(r is SkinnedMeshRenderer skin)return skin.sharedMesh;
            if(r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var filter))return filter.sharedMesh;
            return null;
        }
        static long Triangles(Renderer r)
        {
            var m=MeshOf(r);if(m==null)return 0;
            long count=0;
            for(int i=0;i<m.subMeshCount;i++)
                if(m.GetTopology(i)==MeshTopology.Triangles)count+=(long)m.GetIndexCount(i)/3;
            return count;
        }
        static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
        static string Cell(string s)=>s.Replace("|","/").Replace("\n"," ").Replace("\r"," ");
        sealed class Row
        {
            public string Name;
            public MobileAssetBudget.Kind Kind;
            public long[] Tris;
            public string Notes;
        }
        [MenuItem("Dravio/Công cụ/Hiệu năng/P2 - Audit vật thể scene",priority=43)]
        static void SceneAudit()
        {
            var scene=SceneManager.GetActiveScene();
            if(!scene.IsValid()||!scene.isLoaded)return;
            Audit(scene.name,scene.GetRootGameObjects());
        }
        [MenuItem("Dravio/Công cụ/Hiệu năng/P2 - Audit vật thể đã chọn",priority=44)]
        static void SelectionAudit()
        {
            var selected=Selection.gameObjects.Distinct().ToArray();
            var roots=selected.Where(g=>!selected.Any(p=>p!=g&&g.transform.IsChildOf(p.transform))).ToArray();
            if(roots.Length==0){Debug.LogWarning("Dravio P2: chọn prefab hoặc vật thể trước.");return;}
            Audit("Selection",roots);
        }
        static void Audit(string scope,GameObject[] roots)
        {
            var all=roots.SelectMany(g=>g.GetComponentsInChildren<Renderer>(true))
                .Where(r=>MeshOf(r)!=null).Distinct().ToArray();
            var allowed=new HashSet<Renderer>(all);
            var groups=roots.SelectMany(g=>g.GetComponentsInChildren<LODGroup>(true)).Distinct().ToArray();
            var grouped=new HashSet<Renderer>();
            var rows=new List<Row>();
            var overlaps=0;
            foreach(var g in groups)
            {
                var levels=g.GetLODs();
                if(levels.Length==0)continue;
                var members=levels.SelectMany(l=>l.renderers).Where(r=>r!=null&&allowed.Contains(r)).Distinct().ToArray();
                if(members.Length==0)continue;
                foreach(var r in members)if(!grouped.Add(r))overlaps++;
                var tris=levels.Select(l=>MobileAssetBudget.SumUnique(l.renderers.Where(r=>r!=null&&allowed.Contains(r)),Triangles)).ToArray();
                var flags=new List<string>();
                if(!g.enabled)flags.Add("LOD disabled");
                if(levels.Any(l=>l.renderers.Any(r=>r==null)))flags.Add("null LOD renderer");
                if(levels.Any(l=>!l.renderers.Any(r=>r!=null)))flags.Add("empty LOD level");
                for(int i=1;i<tris.Length;i++)if(!MobileAssetBudget.GoodReduction(tris[i-1],tris[i]))flags.Add("weak reduction LOD"+i);
                AddRow(PathOf(g.transform),g.name,tris,members,flags,rows);
            }
            // Aggregate ungrouped parts of each prefab instance, otherwise report each standalone renderer.
            var loose=all.Where(r=>!grouped.Contains(r)).GroupBy(r=>PrefabUtility.GetNearestPrefabInstanceRoot(r.gameObject)??r.gameObject);
            foreach(var set in loose)
            {
                var members=set.ToArray();
                var name=PathOf(set.Key.transform);
                AddRow(name,set.Key.name,new[]{MobileAssetBudget.SumUnique(members,Triangles)},members,new List<string>(),rows);
            }
            var materials=all.SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Distinct().ToArray();
            var textures=new HashSet<Texture>();
            foreach(var m in materials)foreach(int id in m.GetTexturePropertyNameIDs())
            {var t=m.GetTexture(id);if(t!=null)textures.Add(t);}
            var repeats=all.OfType<MeshRenderer>().Where(r=>r.gameObject.isStatic&&r.sharedMaterials.Length==1&&r.sharedMaterial!=null)
                .GroupBy(r=>(mesh:MeshOf(r),material:r.sharedMaterial)).Where(g=>g.Count()>=3).OrderByDescending(g=>g.Count());
            var sb=new StringBuilder();
            sb.AppendLine("# Dravio P2 asset audit — "+Cell(scope));
            sb.AppendLine("Authored meshes, including inactive objects and alternate LODs. Not visible triangles, FPS or draw calls. Category names are hints; partial selections/prefabs need manual review.");
            sb.AppendLine("Mesh renderers: "+all.Length+"; LOD groups: "+groups.Length+"; unique materials: "+materials.Length+"; unique textures: "+textures.Count+"; cross-group renderer overlaps: "+overlaps+".");
            sb.AppendLine("\n## Asset/LOD budgets (largest near geometry first)");
            sb.AppendLine("| Object | Category hint | LOD0 | LOD1 | LOD2 | Notes |\n|---|---|---:|---:|---:|---|");
            foreach(var row in rows.OrderByDescending(r=>r.Tris[0]).ThenBy(r=>r.Name,StringComparer.Ordinal))
            {
                string Level(int i)=>row.Tris.Length<=i?"—":row.Tris[i].ToString();
                sb.AppendLine("| "+Cell(row.Name)+" | "+row.Kind+" | "+Level(0)+" | "+Level(1)+" | "+Level(2)+" | "+Cell(row.Notes)+" |");
            }
            sb.AppendLine("\n## Oversized textures (imported dimensions, not GPU memory)");
            sb.AppendLine("| Texture | Dimensions |\n|---|---|");
            foreach(var t in textures.Where(t=>Math.Max(t.width,t.height)>1024).OrderByDescending(t=>(long)t.width*t.height))
            {
                var path=AssetDatabase.GetAssetPath(t);
                sb.AppendLine("| "+Cell(string.IsNullOrEmpty(path)?t.name:path)+" | "+t.width+" × "+t.height+" |");
            }
            sb.AppendLine("\n## Repeated static mesh/material pairs (instancing candidates, not verified batches)");
            sb.AppendLine("| Mesh | Material | Instances | Instancing enabled |\n|---|---|---:|---|");
            foreach(var g in repeats)sb.AppendLine("| "+Cell(g.Key.mesh.name)+" | "+Cell(g.Key.material.name)+" | "+g.Count()+" | "+g.Key.material.enableInstancing+" |");
            sb.AppendLine("\nNo importer, material, collider, prefab or scene changes. Use Profiler/Frame Debugger on target device for real measurements.");
            Directory.CreateDirectory("Logs");
            File.WriteAllText(Report,sb.ToString(),new UTF8Encoding(false));
            Debug.Log("[Dravio P2] "+rows.Count+" rows; report: "+Path.GetFullPath(Report));
            if(EditorUtility.DisplayDialog("Dravio P2",rows.Count+" nhóm vật thể. Báo cáo: "+Report,"Mở báo cáo","Đóng"))
                EditorUtility.OpenWithDefaultApp(Path.GetFullPath(Report));
        }
        static void AddRow(string path,string name,long[] tris,Renderer[] members,List<string> flags,List<Row> rows)
        {
            var kind=MobileAssetBudget.Guess(name);
            if(kind==MobileAssetBudget.Kind.Unknown)flags.Add("classify manually");
            for(int i=0;i<Math.Min(3,tris.Length);i++)
                if(MobileAssetBudget.Over(kind,i,tris[i]))flags.Add("LOD"+i+" > "+MobileAssetBudget.Limit(kind,i));
            if(MobileAssetBudget.NeedsLod(tris[0],tris.Length))flags.Add("review missing LOD");
            int slots=members.Max(r=>r.sharedMaterials.Length);
            if(slots>1)flags.Add("max "+slots+" material slots/renderer");
            if(members.Any(r=>r is SkinnedMeshRenderer))flags.Add("skinned: manual only");
            rows.Add(new Row{Name=path,Kind=kind,Tris=tris,Notes=string.Join("; ",flags)});
        }
    }
}
