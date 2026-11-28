using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dravio.EnvironmentArt.EditorTools
{
    public static partial class WorldDioramaSilhouettePreviewBuilder
    {
        const string Env="Assets/Dravio/Environment/";
        const string FinishFolder=Folder+"/Phase3Finish";

        static Bounds VisibleBounds(GameObject obj)
        {
            var all=obj.GetComponentsInChildren<Renderer>();
            if(all.Length==0) throw new InvalidDataException(obj.name);
            var bounds=all[0].bounds;
            foreach(var r in all) bounds.Encapsulate(r.bounds);
            return bounds;
        }

        static Material Paint(string name,string tint,string shade="#5B6894")
        {
            var shader=Shader.Find("Dravio/Diorama/SG_Dravio_StylizedSurface");
            if(shader==null) throw new InvalidDataException("Diorama surface shader missing");
            var material=Phase2VistaMaterial(FinishFolder,name,shader);
            material.SetColor("_BaseColor",Hex(tint));
            material.SetColor("_ShadowTint",Hex(shade));
            material.SetFloat("_VertexAO",0);
            material.SetFloat("_MossCoverage",0);
            material.SetFloat("_RimStrength",.035f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void FinishModules(Transform modules)
        {
            if(modules.Find("MeadowFinish")!=null) return;
            var scene=modules.gameObject.scene;
            var meadow=modules.parent;
            Transform Zone(string name)=>Array.Find(scene.GetRootGameObjects(),o=>o.name==name).transform;
            var sky=Zone("05_Zone3_SkyAstral");
            var vista=Zone("07_Zone5_CloudSea_And_Vista");
            var models=Env+"Models/";
            var paths=new[]{models+"Diorama_CottagePainted.fbx",models+"Diorama_Canopy.fbx",
                models+"Diorama_AmberButterfly.fbx",models+"Diorama_MeadowFence.fbx",
                Env+"Prefabs/SM_ENV_Flower_Patch_Gold.prefab",Env+"Prefabs/SM_ENV_Flower_Patch_Pink.prefab",
                "Assets/Dravio/Character/Imported/Dragons/droplet/Unstaged/DRG_droplet_Unstaged_LODs.fbx"};
            var assets=Array.ConvertAll(paths,p=>AssetDatabase.LoadAssetAtPath<GameObject>(p));
            for(int i=0;i<assets.Length;i++) if(assets[i]==null) throw new FileNotFoundException(paths[i]);
            var terrain=JsonUtility.FromJson<TerrainData>(File.ReadAllText(Env+"WorldDiorama/Phase1bTerrain.json"));
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            try
            {
                if(!AssetDatabase.IsValidFolder(FinishFolder)) AssetDatabase.CreateFolder(Folder,"Phase3Finish");
                var finish=Child(modules,"MeadowFinish",Vector3.zero);
                Undo.RegisterCreatedObjectUndo(finish.gameObject,"Finish meadow modules");
                GameObject Add(int index,Vector3 foot,float height,float yaw=0)
                {
                    var obj=(GameObject)PrefabUtility.InstantiatePrefab(assets[index],scene);
                    Undo.RegisterCreatedObjectUndo(obj,"Install meadow asset");
                    obj.transform.SetParent(finish,false);
                    obj.transform.Rotate(Vector3.up,yaw,Space.World);
                    float scale=height/Mathf.Max(.001f,VisibleBounds(obj).size.y);
                    obj.transform.localScale*=scale;
                    var b=VisibleBounds(obj);
                    obj.transform.position+=foot-new Vector3(b.center.x,b.min.y,b.center.z);
                    return obj;
                }
                void Hide(GameObject obj)
                {
                    Undo.RecordObject(obj,"Replace previous visual"); obj.SetActive(false);
                }
                var rock=Paint("WarmBedrock","#8F7E70","#5B525A");
                var wall=Paint("WarmTimber","#8F5E38");
                var roof=Paint("BlueTile","#497A7E");
                var glass=Paint("AmberPanes","#FFBE66");
                glass.SetTexture("_EmissionMap",Texture2D.whiteTexture);
                glass.SetColor("_EmissionColor",Hex("#FFBE66")*2);
                var leaf=Paint("CanopyLeaf","#78A75C");
                var pink=Paint("CherryCanopy","#EB9DB9");
                var bark=Paint("TreeBark","#7D563B");
                var gold=Paint("ButterflyGold","#FBC849");
                void Colorize(GameObject obj,Func<Renderer,Material,Material> pick)
                {
                    foreach(var r in obj.GetComponentsInChildren<Renderer>(true))
                    {
                        Undo.RecordObject(r,"Assign meadow palette");
                        var slots=r.sharedMaterials;
                        for(int i=0;i<slots.Length;i++) slots[i]=pick(r,slots[i]);
                        r.sharedMaterials=slots;
                    }
                }
                Transform Existing(string file)
                {
                    foreach(Transform child in modules)
                    {
                        string path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(child.gameObject);
                        if(path.EndsWith("/"+file,StringComparison.Ordinal)) return child;
                    }
                    throw new InvalidDataException("Missing installed module: "+file);
                }
                var original=Existing("SM_ENV_Fairytale_Cottage.fbx");
                var cottage=meadow.Find("Landmarks/LM_SanctuaryCottage");
                var house=Add(0,cottage.position,VisibleBounds(original.gameObject).size.y);
                Colorize(house,(r,m)=>m.name.Contains("Roof")?roof:m.name.Contains("Glass")?glass:
                    m.name.Contains("Planter")?leaf:m.name.Contains("Foundation")?rock:wall);
                Hide(original.gameObject);
                foreach(Transform old in cottage) if(old.gameObject.activeSelf) Hide(old.gameObject);
                foreach(Transform old in modules)
                    if(old.name.StartsWith("SM_ENV_Rock_Warm_Stack"))
                    {
                        if(Mathf.Abs(old.position.y+7)<.01f && old.position.x>-22) Hide(old.gameObject);
                        else Colorize(old.gameObject,(r,m)=>rock);
                    }
                foreach(var src in terrain.meshes)
                {
                    if(src.name!="Main_Plateau" && (src.zone!=3 || src.name.StartsWith("PLOT"))) continue;
                    var target=(src.zone==3?sky:meadow).Find(src.name);
                    var filter=target.GetComponent<MeshFilter>();
                    Undo.RecordObject(filter,"Bevel island cliffs"); filter.sharedMesh=CliffMesh(src);
                    var r=target.GetComponent<MeshRenderer>();
                    Undo.RecordObject(r,"Tint island cliff"); r.sharedMaterials=new[]{r.sharedMaterials[0],rock};
                }
                foreach(Transform old in vista)
                {
                    if(!old.name.StartsWith("VistaPeak_")) continue;
                    var id=old.name.Split('_');
                    int layer=int.Parse(id[1]), peak=int.Parse(id[2]);
                    var ridge=Child(finish,old.name+"_Ridge",old.position+new Vector3(-8,0,18));
                    var mesh=RidgeMesh(layer,peak);
                    ridge.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                    ridge.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Paint("Ridge"+layer,new[]{"#8FAAB9","#A7BECA","#BBD0DA"}[layer]);
                    Hide(old.gameObject);
                }
                var cherry=meadow.Find("Landmarks/LM_CherryBlossom");
                var canopy=Add(1,cherry.position,5.3f);
                Colorize(canopy,(r,m)=>m.name.Contains("Leaf")?pink:bark);
                foreach(Transform old in cherry) Hide(old.gameObject);
                var red=Existing("EmberlingLivingVisual.prefab");
                var nest=meadow.Find("Landmarks/LM_DragonNest").position;
                Undo.RecordObject(red,"Scale founder dragon");
                red.localScale*=1.9f;
                var rb=VisibleBounds(red.gameObject);
                red.position+=nest+Vector3.up*.45f-new Vector3(rb.center.x,rb.min.y,rb.center.z);
                var blue=Add(6,nest+new Vector3(3.6f,.15f,1.7f),rb.size.y*.64f);
                blue.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(red.position-blue.transform.position,Vector3.up));
                red.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(blue.transform.position-red.position,Vector3.up));
                var scales=Paint("DropletBlue","#7BC7E5");
                var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(paths[6].Replace("_LODs.fbx","_BaseColor.png"));
                if(tex!=null) scales.SetTexture("_BaseMap",tex);
                Colorize(blue,(r,m)=>scales);
                for(int i=0;i<5;i++)
                {
                    var butterfly=Add(2,nest+new Vector3(.7f*i-1.4f,1.3f+.4f*Mathf.Sin(i),2.1f+.8f*Mathf.Cos(i)),.34f,39*i);
                    Colorize(butterfly,(r,m)=>r.name.Contains("Body")?bark:gold);
                }
                var main=Array.Find(terrain.meshes,m=>m.name=="Main_Plateau");
                // Breaks in the rail leave the cottage, falls and plot approaches open.
                foreach(int i in new[]{3,4,5,9,10,12,13})
                {
                    var a=main.position+main.vertices[i]*.91f;
                    var b=main.position+main.vertices[(i+1)%16]*.91f;
                    var direction=b-a;
                    var mid=(a+b)*.5f;
                    var fence=Add(3,mid,1,Mathf.Atan2(-direction.z,direction.x)*Mathf.Rad2Deg);
                    Colorize(fence,(r,m)=>wall);
                    Add(4+i%2,mid-Vector3.Normalize(new Vector3(mid.x,0,mid.z-2))*.85f,.48f,i*37);
                }
                foreach(var root in new[]{meadow,sky})
                foreach(var r in root.GetComponentsInChildren<Renderer>())
                {
                    if(!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                    Undo.RecordObject(r,"Enable meadow shadows"); r.shadowCastingMode=ShadowCastingMode.On; r.receiveShadows=true;
                }
                var cam=Zone("02_Camera_Rig").Find("Overview_Diorama");
                if(!cam.GetComponent<DioramaShadowRange>()) Undo.AddComponent<DioramaShadowRange>(cam.gameObject);
                var sun=Zone("01_Lighting_And_Sky").Find("Sun_DirectionalLight").GetComponent<Light>();
                Undo.RecordObject(sun,"Soft meadow shadows"); sun.shadows=LightShadows.Soft;
                AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
                Undo.CollapseUndoOperations(group);
            }
            catch { Undo.RevertAllDownToGroup(group); throw; }
        }
        static Mesh SaveGeometry(string name,List<Vector3> vertices,List<int> cap,List<int> sides)
        {
            var mesh=new Mesh{name=name};
            mesh.SetVertices(vertices);
            mesh.subMeshCount=cap==null?1:2;
            if(cap!=null) mesh.SetTriangles(cap,0);
            mesh.SetTriangles(sides,mesh.subMeshCount-1);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,FinishFolder+"/"+name+".asset");
            return mesh;
        }

        static Mesh CliffMesh(TerrainMesh src)
        {
            string name=src.name+"_Basalt";
            var cached=AssetDatabase.LoadAssetAtPath<Mesh>(FinishFolder+"/"+name+".asset");
            if(cached!=null) return cached;
            const int corners=16, n=corners*3;
            var v=new List<Vector3>(); var cap=new List<int>(); var sides=new List<int>();
            float depth=src.zone==3?Mathf.Abs(src.vertices[64].y):15;
            // Each authored corner gets two short bevel spans. The first ring
            // follows the plot-bearing perimeter; relief grows below the lip.
            var levels=new[]{0f,.036f,.10f,.29f,.32f,.53f,.57f,.78f,.82f,1f};
            var radii=src.zone==3?new[]{1f,1.015f,.98f,.89f,.83f,.72f,.64f,.46f,.39f,.08f}
                :new[]{1f,1.018f,1.025f,1f,.96f,.95f,.88f,.83f,.79f,.63f};
            for(int row=0;row<levels.Length;row++)
            for(int j=0;j<corners;j++)
            for(int k=-1;k<=1;k++)
            {
                var p=Vector3.Lerp(src.vertices[j],src.vertices[(j+k+corners)%corners],.09f);
                float relief=Mathf.Sin(j*2.37f+row*.63f)*.055f*Mathf.Sin(levels[row]*Mathf.PI);
                p*=radii[row]+relief;
                p.y=-depth*levels[row]+Mathf.Sin(j*1.71f+row*.32f)*depth*.047f*Mathf.Sin(levels[row]*Mathf.PI);
                v.Add(p);
            }
            for(int j=0;j<v.Count-n;j++)
            {
                int next=(j/n)*n+(j+1)%n;
                sides.AddRange(new[]{j,next,next+n,j,next+n,j+n});
            }
            // Separate the horizontal cap normals from the cliff face normals.
            int rim=v.Count; for(int j=0;j<n;j++) v.Add(v[j]);
            int centre=v.Count; v.Add(Vector3.zero);
            int bottom=v.Count; v.Add(Vector3.down*depth);
            for(int j=0;j<n;j++)
            {
                int next=(j+1)%n;
                cap.AddRange(new[]{centre,rim+next,rim+j});
                sides.AddRange(new[]{bottom,(levels.Length-1)*n+j,(levels.Length-1)*n+next});
            }
            return SaveGeometry(name,v,cap,sides);
        }

        static Mesh RidgeMesh(int layer,int peak)
        {
            string name="HorizonRidge_"+layer+"_"+peak;
            var cached=AssetDatabase.LoadAssetAtPath<Mesh>(FinishFolder+"/"+name+".asset");
            if(cached!=null) return cached;
            var v=new List<Vector3>(); var triangles=new List<int>();
            float seed=layer*17+peak*5;
            for(int i=0;i<=16;i++)
            {
                float t=i/16f;
                float envelope=Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*t)),.72f);
                if(i==16) envelope=0;
                float h=(14+layer*4+(peak%3)*3)*1.4f*.6f;
                float height=h*envelope*(.55f+.65f*Mathf.PerlinNoise(seed+t*3.5f,3.7f));
                float x=(t-.5f)*65;
                v.Add(new Vector3(x,-4,-13));
                v.Add(new Vector3(x,height*.47f,-5+1.3f*Mathf.Sin(seed+t*11)));
                v.Add(new Vector3(x,height,2+3*Mathf.Sin(seed+t*8)));
                v.Add(new Vector3(x,-4,15));
                if(i==0) continue;
                for(int k=0;k<3;k++)
                {
                    int a=(i-1)*4+k;
                    triangles.AddRange(new[]{a,a+1,a+5,a,a+5,a+4});
                }
            }
            return SaveGeometry(name,v,null,triangles);
        }
    }
}
