using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Dravio.EditorTools
{
    // Opt-in prototype for a single simple static prop. Never changes the source mesh/importer.
    public static class DravioStaticPropLod
    {
        const string Folder="Assets/Dravio/Art/Optimized";
        [MenuItem("Dravio/Công cụ/Hiệu năng/P2 - Tạo LOD thử cho vật tĩnh đã chọn",priority=45)]
        static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||Selection.gameObjects.Length!=1)
            {Debug.LogWarning("P2: thoát Play Mode và chọn đúng một vật trang trí tĩnh trong scene.");return;}
            var go=Selection.activeGameObject;
            if(go==null||EditorUtility.IsPersistent(go)||!go.scene.IsValid()||!go.scene.isLoaded||
                go.scene!=UnityEngine.SceneManagement.SceneManager.GetActiveScene()||
                PrefabStageUtility.GetCurrentPrefabStage()!=null||
                !go.activeInHierarchy||!go.isStatic||go.transform.childCount!=0||
                go.GetComponentInParent<LODGroup>(true)!=null||
                go.GetComponentInParent<Animator>(true)!=null||go.GetComponentInParent<Rigidbody>(true)!=null||
                go.GetComponents<Component>().Any(c=>c==null||!(c is Transform||c is MeshRenderer||c is MeshFilter||c is Collider)))
            {Debug.LogWarning("P2: chỉ hỗ trợ vật tĩnh đơn giản, không có LOD, con, animation hay script. Không sửa prefab gốc.");return;}
            var renderer=go.GetComponent<MeshRenderer>();
            var filter=go.GetComponent<MeshFilter>();
            var mesh=filter!=null?filter.sharedMesh:null;
            if(renderer==null||!renderer.enabled||mesh==null||!mesh.isReadable||mesh.subMeshCount!=1||
                mesh.GetTopology(0)!=MeshTopology.Triangles||mesh.blendShapeCount!=0||
                mesh.vertexCount>100000||mesh.GetIndexCount(0)<1200||mesh.GetIndexCount(0)>600000||
                renderer.sharedMaterials.Length!=1||renderer.sharedMaterial==null||renderer.sharedMaterial.renderQueue>=2450||
                renderer.HasPropertyBlock()||renderer.lightmapIndex>=0||renderer.realtimeLightmapIndex>=0||
                (GameObjectUtility.GetStaticEditorFlags(go)&StaticEditorFlags.ContributeGI)!=0||
                mesh.GetVertexAttributes().Any(a=>!Supported(a)))
            {Debug.LogWarning("P2: bỏ qua mesh không đọc được, nhiều material/submesh, alpha, lightmap hoặc vertex channel phức tạp.");return;}
            if(!EditorUtility.DisplayDialog("Dravio P2","Tạo LOD1 (~40%) và LOD2 (~10%) cho "+go.name+"?\nChỉ dùng cho vật trang trí; xem lại UV, silhouette và bóng trước khi lưu. Mesh gốc và collider giữ nguyên.","Tạo thử","Hủy"))return;
            Mesh m1=null,m2=null;string p1=null,p2=null;
            int undo=-1;
            try
            {
                m1=Simplify(mesh,.4f);m2=Simplify(mesh,.1f);
                long original=mesh.GetIndexCount(0)/3;
                if(m1==null||m2==null||!MobileAssetBudget.GoodReduction(original,m1.GetIndexCount(0)/3)||
                    !MobileAssetBudget.GoodReduction(m1.GetIndexCount(0)/3,m2.GetIndexCount(0)/3))
                    throw new InvalidOperationException("Không tạo được hai mức giảm hợp lệ; giữ nguyên vật thể.");
                if(!AssetDatabase.IsValidFolder(Folder))
                    AssetDatabase.CreateFolder("Assets/Dravio/Art","Optimized");
                if(!AssetDatabase.IsValidFolder(Folder))throw new IOException("Không tạo được thư mục Optimized.");
                string name=string.Concat(mesh.name.Select(c=>char.IsLetterOrDigit(c)||c=='_'?c:'_'));
                p1=AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+name+"_P2_LOD1.asset");
                AssetDatabase.CreateAsset(m1,p1);
                p2=AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+name+"_P2_LOD2.asset");
                AssetDatabase.CreateAsset(m2,p2);
                Undo.IncrementCurrentGroup();undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Dravio P2 static LOD");
                var r1=Child(go,renderer,m1,"P2_LOD1");
                var r2=Child(go,renderer,m2,"P2_LOD2");
                var lod=Undo.AddComponent<LODGroup>(go);
                lod.SetLODs(new[]{new LOD(.25f,new Renderer[]{renderer}),new LOD(.08f,new Renderer[]{r1}),new LOD(0f,new Renderer[]{r2})});
                lod.RecalculateBounds();
                PrefabUtility.RecordPrefabInstancePropertyModifications(lod);
                Undo.CollapseUndoOperations(undo);
                EditorSceneManager.MarkSceneDirty(go.scene);
                AssetDatabase.SaveAssets();
                Debug.Log("[Dravio P2] "+go.name+": "+original+" / "+m1.GetIndexCount(0)/3+" / "+m2.GetIndexCount(0)/3+
                    " triangles. Review all zoom levels, then save scene. Undo leaves generated mesh files for manual cleanup.",go);
            }
            catch(Exception e)
            {
                if(undo>=0)Undo.RevertAllDownToGroup(undo);
                if(p1!=null&&AssetDatabase.LoadAssetAtPath<Mesh>(p1)==m1)AssetDatabase.DeleteAsset(p1);
                if(p2!=null&&AssetDatabase.LoadAssetAtPath<Mesh>(p2)==m2)AssetDatabase.DeleteAsset(p2);
                if(m1!=null&&!EditorUtility.IsPersistent(m1))Object.DestroyImmediate(m1);
                if(m2!=null&&!EditorUtility.IsPersistent(m2))Object.DestroyImmediate(m2);
                Debug.LogWarning("[Dravio P2] "+e.Message,go);
            }
        }
        static bool Supported(VertexAttributeDescriptor a)
        {
            switch(a.attribute)
            {
                case VertexAttribute.Position:
                case VertexAttribute.Normal:return a.dimension==3;
                case VertexAttribute.Tangent:
                case VertexAttribute.Color:return a.dimension==4;
                case VertexAttribute.TexCoord0:return a.dimension==2;
                default:return false;
            }
        }
        static Mesh Simplify(Mesh source,float share)
        {
            var vertices=source.vertices;var triangles=source.triangles;
            var positions=new float[vertices.Length*3];
            for(int i=0;i<vertices.Length;i++)
            {positions[3*i]=vertices[i].x;positions[3*i+1]=vertices[i].y;positions[3*i+2]=vertices[i].z;}
            var reduced=MeshClusterSimplifier.ToShare(positions,triangles,share);
            if(reduced.Triangles.Length<3||reduced.Triangles.Length>=triangles.Length)return null;
            T[] Pick<T>(T[] src)=>src.Length==vertices.Length?reduced.Kept.Select(k=>src[k]).ToArray():null;
            var m=new Mesh{name=source.name+"_P2",indexFormat=reduced.Kept.Length>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            try
            {
                m.vertices=Pick(vertices);
                if(Pick(source.normals) is Vector3[] n)m.normals=n;
                if(Pick(source.tangents) is Vector4[] t)m.tangents=t;
                if(Pick(source.uv) is Vector2[] uv)m.uv=uv;
                if(Pick(source.colors) is Color[] c)m.colors=c;
                m.triangles=reduced.Triangles;
                if(m.normals.Length==0)m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
            catch{Object.DestroyImmediate(m);throw;}
        }
        static MeshRenderer Child(GameObject parent,MeshRenderer source,Mesh mesh,string name)
        {
            var child=new GameObject(name){layer=parent.layer};
            Undo.RegisterCreatedObjectUndo(child,"P2 LOD child");
            Undo.SetTransformParent(child.transform,parent.transform,"P2 LOD parent");
            child.transform.localPosition=Vector3.zero;
            child.transform.localRotation=Quaternion.identity;
            child.transform.localScale=Vector3.one;
            var f=Undo.AddComponent<MeshFilter>(child);f.sharedMesh=mesh;
            var r=Undo.AddComponent<MeshRenderer>(child);
            r.sharedMaterial=source.sharedMaterial;
            r.shadowCastingMode=source.shadowCastingMode;
            r.receiveShadows=source.receiveShadows;
            r.lightProbeUsage=source.lightProbeUsage;
            r.reflectionProbeUsage=source.reflectionProbeUsage;
            r.probeAnchor=source.probeAnchor;
            r.renderingLayerMask=source.renderingLayerMask;
            r.motionVectorGenerationMode=source.motionVectorGenerationMode;
            r.allowOcclusionWhenDynamic=source.allowOcclusionWhenDynamic;
            GameObjectUtility.SetStaticEditorFlags(child,GameObjectUtility.GetStaticEditorFlags(parent)&StaticEditorFlags.BatchingStatic);
            return r;
        }
    }
}
