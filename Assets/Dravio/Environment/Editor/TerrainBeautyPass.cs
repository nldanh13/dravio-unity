using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Dravio.EnvironmentArt.EditorTools
{
    // Visual-only dressing: retain terrain caps, colliders, plot anchors and gameplay data.
    public static partial class TerrainBeautyPass
    {
        const string Folder="Assets/Dravio/Art/TerrainBeautyPass";
        const string Marker="TerrainBeautyPass_v1";
        static readonly string[] Models={"SM_FloatingIsland_Sculpted","SM_Cliff_Wall_Sculpted","SM_Foliage_EdgeClump","SM_Lotus_Cluster"};
        static readonly int[] Budget={3500,2500,900,800};

        [MenuItem("Dravio/Công cụ/Art/Import Terrain Beauty Pass ZIP")]
        static void ImportZip()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            string path=EditorUtility.OpenFilePanel("Dravio optimized terrain ZIP","","zip");
            if(string.IsNullOrEmpty(path))return;
            var names=Models.SelectMany(n=>new[]{n+".obj",n+"_BaseColor.jpg"}).Concat(new[]{"T_Dravio_Grass_Seamless.jpg"}).ToArray();
            // Allow only the exact expected asset entries. Do not extract arbitrary ZIP paths.
            using(var zip=ZipFile.OpenRead(path))
            {
                var entries=names.Select(n=>zip.GetEntry(Folder+"/"+n)).ToArray();
                if(entries.Any(e=>e==null)){Debug.LogError("Terrain Beauty Pass: ZIP missing required assets.");return;}
                Directory.CreateDirectory(Folder);
                for(int i=0;i<names.Length;i++)
                    using(var input=entries[i].Open())
                    using(var output=File.Create(Folder+"/"+names[i]))input.CopyTo(output);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("Terrain Beauty Pass imported. Use Dravio > Open Game or Apply Terrain Beauty Pass on the 3D scene.");
        }

        [MenuItem("Dravio/Công cụ/Worlds/Apply Terrain Beauty Pass")]
        static void ApplyOpenScene()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(Apply(SceneManager.GetActiveScene()))Debug.Log("Terrain Beauty Pass applied. Review the scene and save.");
        }

        static Color Hex(string value){ColorUtility.TryParseHtmlString(value,out var c);return c;}
        static Texture2D Texture(string name,bool repeat)
        {
            string path=Folder+"/"+name+".jpg";
            if(AssetImporter.GetAtPath(path) is TextureImporter i)
            {
                var wrap=repeat?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
                int aniso=repeat?4:2;
                if(i.wrapMode!=wrap || i.anisoLevel!=aniso || !i.sRGBTexture || !i.mipmapEnabled)
                {i.wrapMode=wrap;i.anisoLevel=aniso;i.sRGBTexture=true;i.mipmapEnabled=true;i.SaveAndReimport();}
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material MaterialFor(string name,Shader shader,Texture2D tex,Color tint,Color top,float moss=0f)
        {
            string path=Folder+"/M_"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
            m.SetTexture("_BaseMap",tex);m.SetColor("_BaseColor",tint);
            m.SetColor("_TopColor",top);m.SetFloat("_MossCoverage",moss);
            m.SetFloat("_Smoothness",.08f);m.SetFloat("_Metallic",0f);
            EditorUtility.SetDirty(m);return m;
        }

        static Bounds BoundsOf(GameObject g)
        {
            var rs=g.GetComponentsInChildren<MeshRenderer>(true);
            if(rs.Length==0)throw new InvalidDataException("No renderer: "+g.name);
            Bounds b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;
        }

        static Transform Group(Transform parent,string name)
        {
            var g=new GameObject(name);
            SceneManager.MoveGameObjectToScene(g,parent.gameObject.scene);
            g.transform.SetParent(parent,false);Undo.RegisterCreatedObjectUndo(g,"Terrain Beauty Pass");
            return g.transform;
        }

        // Re-use each original, already positioned cap as the precise surface sampler.
        sealed class Cap
        {
            public readonly MeshFilter Filter;
            public readonly MeshRenderer Renderer;
            public readonly Vector3[] Vertices;
            public readonly int[] Triangles;
            public readonly Bounds Bounds;
            public Cap(Transform t)
            {
                Filter=t.GetComponent<MeshFilter>();Renderer=t.GetComponent<MeshRenderer>();
                var m=Filter.sharedMesh;
                Vertices=m.vertices.Select(v=>t.TransformPoint(v)).ToArray();
                Triangles=m.GetTriangles(0);Bounds=Renderer.bounds;
                if(Triangles.Length==0)throw new InvalidDataException("No terrain cap: "+t.name);
            }
            public bool Height(Vector2 p,out float h)
            {
                h=float.NegativeInfinity;
                for(int i=0;i<Triangles.Length;i+=3)
                {
                    Vector3 a=Vertices[Triangles[i]],b=Vertices[Triangles[i+1]],c=Vertices[Triangles[i+2]];
                    float d=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);
                    if(Mathf.Abs(d)<1e-7f)continue;
                    float u=((b.z-c.z)*(p.x-c.x)+(c.x-b.x)*(p.y-c.z))/d;
                    float v=((c.z-a.z)*(p.x-c.x)+(a.x-c.x)*(p.y-c.z))/d;
                    if(u>=-.0001f && v>=-.0001f && u+v<=1.0001f)
                        h=Mathf.Max(h,u*a.y+v*b.y+(1-u-v)*c.y);
                }
                return !float.IsNegativeInfinity(h);
            }
            public bool Edge(float angle,out Vector3 p,out Vector3 dir)
            {
                dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var c=new Vector2(Bounds.center.x,Bounds.center.z);
                float reach=Bounds.extents.magnitude*1.3f;
                // Search inward from outside; works even when the center is a pond cutout.
                for(int i=0;i<80;i++)
                {
                    var q=c+new Vector2(dir.x,dir.z)*reach*(1-i/80f);
                    if(Height(q,out float y)){p=new Vector3(q.x,y,q.y);return true;}
                }
                p=default;return false;
            }
            public void Dress(Material mat,bool grass,bool removeRock)
            {
                var old=Filter.sharedMesh;
                var copy=Object.Instantiate(old);copy.name=old.name+"_BeautyVisual";
                if(grass)
                {
                    var b=old.bounds;
                    copy.uv=old.vertices.Select(v=>new Vector2(
                        (v.x-b.min.x)/Mathf.Max(.01f,b.size.x),(v.z-b.min.z)/Mathf.Max(.01f,b.size.z))).ToArray();
                }
                if(removeRock && copy.subMeshCount>1)copy.SetTriangles(Array.Empty<int>(),1);
                // Keep the original collider mesh, even if it was linked to the old visual MeshFilter.
                string path=AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+copy.name+".asset");
                AssetDatabase.CreateAsset(copy,path);
                Undo.RecordObject(Filter,"Terrain cap visual");Filter.sharedMesh=copy;
                if(mat!=null){Undo.RecordObject(Renderer,"Terrain cap material");var ms=Renderer.sharedMaterials;ms[0]=mat;Renderer.sharedMaterials=ms;}
            }
        }

        public static bool Apply(Scene scene)
        {
            bool changed=ApplyBase(scene);
            changed=ApplyFinish(scene) || changed;
            changed=ApplyArtV3(scene) || changed;
            changed=ApplyArtV4(scene) || changed;
            changed=ApplyArtV5(scene) || changed;
            changed=ApplyArtV6(scene) || changed;
            changed=ApplyArtV7(scene) || changed;
            changed=ApplyCherrySourceV8(scene) || changed;
            return ApplyCloseupV8(scene) || changed;
        }

        static bool ApplyBase(Scene scene)
        {
            if(!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)return false;
            Transform Root(string n)=>scene.GetRootGameObjects().FirstOrDefault(g=>g.name==n)?.transform;
            var meadow=Root("03_Zone1_OriginMeadow");var ocean=Root("04_Zone2_AquaticAbyss");
            var sky=Root("05_Zone3_SkyAstral");var ruins=Root("06_Zone4_RuinedPlateau");
            if(meadow==null || ocean==null || sky==null || ruins==null || meadow.Find(Marker)!=null)return false;
            var models=Models.Select(n=>AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+n+".obj")).ToArray();
            if(models.Any(m=>m==null))return false; // optional pack: existing games still open normally
            var shader=Shader.Find("Dravio/Diorama/SG_Dravio_StylizedSurface");
            if(shader==null)throw new InvalidDataException("Dravio surface shader missing");
            for(int i=0;i<models.Length;i++)
            {
                int tris=models[i].GetComponentsInChildren<MeshFilter>(true).Sum(f=>f.sharedMesh.triangles.Length/3);
                if(tris==0 || tris>Budget[i])throw new InvalidDataException(Models[i]+" exceeds budget: "+tris);
            }
            var textures=Models.Select(n=>Texture(n+"_BaseColor",false)).ToArray();
            var grassTex=Texture("T_Dravio_Grass_Seamless",true);
            if(textures.Any(t=>t==null) || grassTex==null)throw new InvalidDataException("Missing optimized terrain textures");
            var main=new Cap(meadow.Find("Main_Plateau"));
            var terraces=new[]{"Coastal_Terrace","Reef_Terrace","Crystal_Abyss"}.Select(n=>new Cap(ocean.Find(n))).ToArray();
            var islands=new[]{"Windmill_Island","Twin_Island_Left","Twin_Island_Right","Astral_Island"}.Select(n=>new Cap(sky.Find(n))).ToArray();
            var ruin=new Cap(ruins.Find("Ruined_Plateau"));
            var pond=meadow.Find("Landmarks/LM_LotusPond");
            if(pond==null || pond.Find("WaterBasin")==null)throw new InvalidDataException("Lotus pond missing");

            var mats=Models.Select((n,i)=>MaterialFor(n,shader,textures[i],Color.white,Color.white)).ToArray();
            var slate=MaterialFor("RuinsSculpted",shader,textures[0],Hex("#47545C"),Hex("#3F5249"),.18f);
            var slateCap=MaterialFor("RuinsCap",shader,Texture2D.whiteTexture,Hex("#47545C"),Hex("#3F5249"),1f);
            var grass=MaterialFor("Grass",shader,grassTex,Color.white,Color.white);
            grass.SetTextureScale("_BaseMap",new Vector2(8,8));EditorUtility.SetDirty(grass);
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Terrain Beauty Pass");
            int cliffCount=0,foliageCount=0;
            try
            {
                var mGroup=Group(meadow,Marker);var oGroup=Group(ocean,Marker);
                var sGroup=Group(sky,Marker);var rGroup=Group(ruins,Marker);
                GameObject Place(int id,Transform group,Vector3 target,Vector3 size,float yaw,Material mat,bool top)
                {
                    var g=(GameObject)PrefabUtility.InstantiatePrefab(models[id],scene);
                    Undo.RegisterCreatedObjectUndo(g,"Place terrain art");
                    g.transform.SetParent(group,true);g.transform.rotation=Quaternion.Euler(0,yaw,0);
                    var b=BoundsOf(g);
                    // Fit in local asset axes, then rotate and align its measured world bounds.
                    if(id==1)PositiveCliffScaleV8(g.transform);
                    g.transform.rotation=Quaternion.identity;b=BoundsOf(g);
                    g.transform.localScale=Vector3.Scale(g.transform.localScale,new Vector3(
                        size.x/Mathf.Max(.001f,b.size.x),size.y/Mathf.Max(.001f,b.size.y),size.z/Mathf.Max(.001f,b.size.z)));
                    g.transform.rotation=Quaternion.Euler(0,yaw,0);b=BoundsOf(g);
                    g.transform.position+=target-new Vector3(b.center.x,top?b.max.y:b.min.y,b.center.z);
                    foreach(var r in g.GetComponentsInChildren<MeshRenderer>(true))
                    {r.sharedMaterials=Enumerable.Repeat(mat,r.sharedMaterials.Length).ToArray();r.receiveShadows=true;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
                    foreach(var c in g.GetComponentsInChildren<Collider>(true))c.enabled=false;
                    return g;
                }
                // Preserve the cap on every floating landform and replace only the old cliff facets.
                void Island(Cap c,Transform group,Material mat,Material capMaterial)
                {
                    var b=c.Bounds;float y=c.Triangles.Select(i=>c.Vertices[i].y).OrderBy(v=>v).ElementAt(c.Triangles.Length/2);
                    var target=new Vector3(b.center.x,y-.12f,b.center.z);
                    Place(0,group,target,new Vector3(b.size.x*1.04f,Mathf.Max(1,y-b.min.y),b.size.z*1.04f),0,mat,true);
                    c.Dress(capMaterial,false,true);
                }
                foreach(var c in islands)Island(c,sGroup,mats[0],null);
                Island(ruin,rGroup,slate,slateCap);
                main.Dress(grass,true,false);
                void Cliffs(Cap c,Transform g,int count)
                {
                    for(int i=0;i<count;i++)
                    {
                        float a=(i+.5f)*2*Mathf.PI/count;
                        if(!c.Edge(a,out var p,out var d))continue;
                        float width=Mathf.Clamp(2*Mathf.PI*Mathf.Max(c.Bounds.extents.x,c.Bounds.extents.z)/count*.95f,2.5f,8f);
                        float height=Mathf.Clamp(p.y-c.Bounds.min.y,2f,8f);
                        Place(1,g,p+d*.25f-Vector3.up*.16f,new Vector3(width,height,Mathf.Min(4,width*.65f)),
                            Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,mats[1],true);
                        cliffCount++;
                    }
                }
                Cliffs(main,mGroup,16);foreach(var c in terraces)Cliffs(c,oGroup,6);
                var protectedPoints=new List<Vector3>();
                foreach(var zone in new[]{meadow,ocean,sky})
                {
                    var plots=zone.Find("HabitatPlots_PREVIEW_ONLY");
                    if(plots!=null)foreach(Transform p in plots)protectedPoints.Add(p.position);
                    var landmarks=zone.Find("Landmarks");
                    if(landmarks!=null)foreach(Transform p in landmarks)protectedPoints.Add(p.position);
                }
                bool Clear(Vector3 p,float radius)=>protectedPoints.All(q=>
                    Vector2.Distance(new Vector2(q.x,q.z),new Vector2(p.x,p.z))>radius || Mathf.Abs(p.y-q.y)>3);
                var used=new List<Vector3>();
                void Foliage(Cap c,Transform g,int count)
                {
                    int placed=0;
                    for(int i=0;i<count*8 && placed<count;i++)
                    {
                        float a=(i*.61803398875f%1)*Mathf.PI*2;
                        if(!c.Edge(a,out var p,out var d))continue;
                        p-=d*(.55f+.25f*(i%4));
                        if(!c.Height(new Vector2(p.x,p.z),out float y))continue;p.y=y;
                        if(!Clear(p,3f) || used.Any(q=>Vector3.Distance(q,p)<1.35f))continue;
                        float w=1.05f+.17f*(i%4);
                        Place(2,g,p-Vector3.up*.03f,new Vector3(w,w*.55f,w),i*137.5f,mats[2],false);
                        used.Add(p);placed++;foliageCount++;
                    }
                }
                Foliage(main,mGroup,32);foreach(var c in islands)Foliage(c,sGroup,4);
                // Five clusters on actual pond water. Avoid the shore pavilion on the east side.
                var water=BoundsOf(pond.Find("WaterBasin").gameObject);
                for(int i=0;i<5;i++)
                {
                    float a=(i+.55f)*2*Mathf.PI/5;
                    var p=new Vector3(water.center.x+Mathf.Cos(a)*water.extents.x*.52f,water.max.y+.015f,
                        water.center.z+Mathf.Sin(a)*water.extents.z*.52f);
                    Place(3,mGroup,p,new Vector3(1.6f,.42f,1.6f),i*137.5f,mats[3],false);
                }
                foreach(Transform child in pond)
                    if(child.name.StartsWith("Lotus_",StringComparison.Ordinal))
                        foreach(var r in child.GetComponentsInChildren<Renderer>(true)){Undo.RecordObject(r,"Replace lotus proxy");r.enabled=false;}
                foreach(var t in meadow.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="LotusPad"))
                    foreach(var r in t.GetComponents<Renderer>()){Undo.RecordObject(r,"Replace flat lotus pad");r.enabled=false;}
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
                Undo.CollapseUndoOperations(undo);
                Debug.Log($"[Dravio Terrain] 5 sculpted landforms, {cliffCount} cliff sections, {foliageCount}/48 foliage clumps, 5 lotus clusters. Review seams and clearances in Play Mode.");
                return true;
            }
            catch{Undo.RevertAllDownToGroup(undo);throw;}
        }
        // A separate migration runs on existing v1 scenes as well as newly generated scenes.
        // Only render geometry changes: cap height, navigation, colliders and landmark anchors stay intact.
        const string FinishMarker="TerrainBeautyFinish_v2";

        static bool ApplyFinish(Scene scene)
        {
            if(!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)return false;
            Transform Root(string n)=>scene.GetRootGameObjects().FirstOrDefault(g=>g.name==n)?.transform;
            var meadow=Root("03_Zone1_OriginMeadow");
            var ocean=Root("04_Zone2_AquaticAbyss");
            var sky=Root("05_Zone3_SkyAstral");
            var ruins=Root("06_Zone4_RuinedPlateau");
            var vista=Root("07_Zone5_CloudSea_And_Vista");
            if(meadow==null || ocean==null || sky==null || ruins==null || vista==null ||
               meadow.Find(Marker)==null || meadow.Find(FinishMarker)!=null)return false;
            var shader=Shader.Find("Dravio/Diorama/SG_Dravio_StylizedSurface");
            var cliff=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+Models[1]+".obj");
            var cliffTexture=Texture(Models[1]+"_BaseColor",false);
            if(shader==null || cliff==null || cliffTexture==null)return false;
            var mossRock=MaterialFor("Finish_RuinsRock",shader,cliffTexture,Hex("#69746C"),Hex("#3F5249"),.24f);
            var warmLip=MaterialFor("Finish_WarmLip",shader,Texture2D.whiteTexture,Hex("#88775F"),Hex("#87965B"),.35f);
            var ruinLip=MaterialFor("Finish_RuinLip",shader,Texture2D.whiteTexture,Hex("#47545C"),Hex("#3F5249"),.4f);
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Terrain Beauty Finish v2");
            try
            {
                var mGroup=Group(meadow,FinishMarker);var oGroup=Group(ocean,FinishMarker);
                var sGroup=Group(sky,FinishMarker);var rGroup=Group(ruins,FinishMarker);
                var vGroup=Group(vista,FinishMarker);
                void MeshObject(Transform parent,string name,List<Vector3> vertices,List<int> triangles,Material material)
                {
                    var mesh=new Mesh{name=name};
                    mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);
                    mesh.RecalculateNormals();mesh.RecalculateBounds();
                    string path=AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+name+".asset");
                    AssetDatabase.CreateAsset(mesh,path);
                    var t=Group(parent,name);
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.receiveShadows=true;
                }

                // Exact boundary of cap triangles. Merge duplicate vertex positions before identifying
                // outer edges, so duplicated flat-shaded vertices cannot produce interior walls.
                void Lip(Cap cap,Transform group,Material mat,float depth)
                {
                    var points=new Dictionary<Vector3Int,int>();
                    var unique=new List<Vector3>();
                    int Key(Vector3 v)
                    {
                        var q=new Vector3Int(Mathf.RoundToInt(v.x*1000),Mathf.RoundToInt(v.y*1000),Mathf.RoundToInt(v.z*1000));
                        if(!points.TryGetValue(q,out int i)){i=unique.Count;points.Add(q,i);unique.Add(v);}
                        return i;
                    }
                    var edges=new Dictionary<(int,int),int>();
                    var oriented=new Dictionary<(int,int),(int,int)>();
                    void Add(int a,int b)
                    {
                        if(a==b)return;
                        var k=a<b?(a,b):(b,a);
                        if(edges.TryGetValue(k,out int n))edges[k]=n+1;
                        else{edges[k]=1;oriented[k]=(a,b);}
                    }
                    for(int i=0;i<cap.Triangles.Length;i+=3)
                    {
                        int a=Key(cap.Vertices[cap.Triangles[i]]),b=Key(cap.Vertices[cap.Triangles[i+1]]),c=Key(cap.Vertices[cap.Triangles[i+2]]);
                        Add(a,b);Add(b,c);Add(c,a);
                    }
                    var v=new List<Vector3>();var tris=new List<int>();
                    // Sort for deterministic geometry and keep a continuous shared lower ring.
                    var lowers=unique.Select(p=>{
                        var d=new Vector3(cap.Bounds.center.x-p.x,0,cap.Bounds.center.z-p.z).normalized;
                        float h=depth*(.85f+.15f*Mathf.PerlinNoise(p.x*.31f,p.z*.31f));
                        return p+d*.18f-Vector3.up*h;
                    }).ToArray();
                    foreach(var e in edges.Where(e=>e.Value==1).OrderBy(e=>e.Key.Item1).ThenBy(e=>e.Key.Item2))
                    {
                        var (a,b)=oriented[e.Key];int k=v.Count;
                        // The original upward cap winding determines outward skirt winding.
                        v.Add(group.InverseTransformPoint(unique[a]-Vector3.up*.025f));
                        v.Add(group.InverseTransformPoint(unique[b]-Vector3.up*.025f));
                        v.Add(group.InverseTransformPoint(lowers[b]));
                        v.Add(group.InverseTransformPoint(lowers[a]));
                        tris.AddRange(new[]{k,k+3,k+2,k,k+2,k+1});
                    }
                    if(tris.Count>0)MeshObject(group,"Lip_"+cap.Filter.name,v,tris,mat);
                }
                Lip(new Cap(meadow.Find("Main_Plateau")),mGroup,warmLip,1.35f);
                foreach(string n in new[]{"Coastal_Terrace","Reef_Terrace","Crystal_Abyss"})
                    Lip(new Cap(ocean.Find(n)),oGroup,warmLip,.85f);
                foreach(string n in new[]{"Windmill_Island","Twin_Island_Left","Twin_Island_Right","Astral_Island"})
                    Lip(new Cap(sky.Find(n)),sGroup,warmLip,1.15f);
                var ruin=new Cap(ruins.Find("Ruined_Plateau"));
                Lip(ruin,rGroup,ruinLip,1.3f);

                // Small, low sculpted debris at the ruin perimeter, clear of the gate footprint.
                var gate=ruins.Find("LM_RuinedGates");
                Bounds? gateBounds=gate!=null?BoundsOf(gate.gameObject):(Bounds?)null;
                int debris=0;
                for(int i=0;i<12;i++)
                {
                    float a=(i+.2f)*2*Mathf.PI/12;
                    if(!ruin.Edge(a,out var p,out var dir))continue;
                    p-=dir*(.8f+.25f*(i%3));
                    if(!ruin.Height(new Vector2(p.x,p.z),out float y))continue;p.y=y;
                    if(gateBounds.HasValue)
                    {
                        var b=gateBounds.Value; b.Expand(new Vector3(2.5f,100,2.5f));
                        if(b.Contains(p))continue;
                    }
                    var g=(GameObject)PrefabUtility.InstantiatePrefab(cliff,scene);
                    Undo.RegisterCreatedObjectUndo(g,"Ruin perimeter relief");
                    g.transform.SetParent(rGroup,true);
                    g.transform.rotation=Quaternion.identity;
                    var box=BoundsOf(g);
                    float w=1.2f+.35f*(i%3),h=.45f+.14f*(i%4);
                    g.transform.localScale=Vector3.Scale(g.transform.localScale,new Vector3(w/Mathf.Max(.001f,box.size.x),h/Mathf.Max(.001f,box.size.y),w*.72f/Mathf.Max(.001f,box.size.z)));
                    g.transform.rotation=Quaternion.Euler(0,i*137.5f,0);box=BoundsOf(g);
                    g.transform.position+=p-Vector3.up*.08f-new Vector3(box.center.x,box.min.y,box.center.z);
                    foreach(var r in g.GetComponentsInChildren<MeshRenderer>(true))
                    {r.sharedMaterials=Enumerable.Repeat(mossRock,r.sharedMaterials.Length).ToArray();r.receiveShadows=true;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
                    foreach(var c in g.GetComponentsInChildren<Collider>(true))c.enabled=false;
                    debris++;
                }

                // Replace the open-ended strip ridges with closed, tapered distant silhouettes.
                // The original strips are hidden, not deleted, and the cloud sea is untouched.
                var oldRidges=meadow.GetComponentsInChildren<MeshRenderer>(true).Concat(vista.GetComponentsInChildren<MeshRenderer>(true))
                    .Where(r=>r.enabled && r.name.StartsWith("VistaPeak_",StringComparison.Ordinal) && r.name.EndsWith("_Ridge",StringComparison.Ordinal)).ToArray();
                int ridgeCount=0;
                foreach(var old in oldRidges)
                {
                    var b=old.bounds;
                    var pieces=old.name.Split('_');
                    int.TryParse(pieces.Length>1?pieces[1]:"0",out int layer);
                    int.TryParse(pieces.Length>2?pieces[2]:"0",out int peak);
                    var mat=old.sharedMaterial;
                    var center=new Vector3(b.center.x-16,b.min.y-2,b.center.z+12);
                    float rx=Mathf.Max(9,b.extents.x*.75f),rz=Mathf.Max(7,b.extents.z*.9f),height=Mathf.Max(5,b.size.y*.68f);
                    var v=new List<Vector3>();var t=new List<int>();
                    const int n=24;
                    for(int ring=0;ring<4;ring++)
                    for(int i=0;i<n;i++)
                    {
                        float a=i*2*Mathf.PI/n;
                        float f=new[]{1f,.79f,.48f,.2f}[ring];
                        float irregular=.88f+.22f*Mathf.PerlinNoise(peak*3+Mathf.Cos(a)*2,layer*3+Mathf.Sin(a)*2);
                        var p=center+new Vector3(Mathf.Cos(a)*rx*f*irregular,height*new[]{0f,.32f,.68f,.9f}[ring]*irregular,Mathf.Sin(a)*rz*f*irregular);
                        v.Add(vGroup.InverseTransformPoint(p));
                    }
                    int top=v.Count;v.Add(vGroup.InverseTransformPoint(center+Vector3.up*height));
                    int bottom=v.Count;v.Add(vGroup.InverseTransformPoint(center-Vector3.up*.35f));
                    for(int i=0;i<n;i++)
                    {
                        int j=(i+1)%n;
                        t.AddRange(new[]{bottom,i,j});
                        for(int ring=0;ring<3;ring++)
                        {
                            int a=ring*n+i,b0=ring*n+j;
                            t.AddRange(new[]{a,a+n,b0+n,a,b0+n,b0});
                        }
                        t.AddRange(new[]{3*n+i,top,3*n+j});
                    }
                    MeshObject(vGroup,"ClosedHorizon_"+layer+"_"+peak,v,t,mat);
                    Undo.RecordObject(old,"Retire open horizon strip");old.enabled=false;
                    ridgeCount++;
                }
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
                Undo.CollapseUndoOperations(undo);
                Debug.Log($"[Dravio Terrain] Finish v2: continuous terrain lips, {debris} ruin relief props, {ridgeCount} closed horizon ridges. Review camera views.");
                return true;
            }
            catch{Undo.RevertAllDownToGroup(undo);throw;}
        }

        const string ArtMarker="TerrainBeautyArt_v3";
        static Texture2D SaveArtTexture(string name,Texture2D image,int aniso)
        {
            string path=Folder+"/"+name+".png";
            File.WriteAllBytes(path,image.EncodeToPNG());Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var imp=AssetImporter.GetAtPath(path) as TextureImporter;
            imp.wrapMode=TextureWrapMode.Repeat;imp.anisoLevel=aniso;imp.sRGBTexture=true;
            imp.mipmapEnabled=true;imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Texture2D SoftGrass()
        {
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(!ImageConversion.LoadImage(tex,File.ReadAllBytes(Folder+"/T_Dravio_Grass_Seamless.jpg")))
            {Object.DestroyImmediate(tex);throw new InvalidDataException("Cannot decode grass texture");}
            var pixels=tex.GetPixels32();
            for(int i=0;i<pixels.Length;i++)
            {
                Color c=pixels[i];float l=.2126f*c.r+.7152f*c.g+.0722f*c.b;
                c=Color.Lerp(c,new Color(l,l,l,c.a),.20f);
                c.r*=.94f;c.g*=.96f;c.b*=.97f;pixels[i]=c;
            }
            tex.SetPixels32(pixels);tex.Apply();return SaveArtTexture("T_Grass_Soft_v3",tex,4);
        }
        static float TileNoise(float x,float y,float f,float seed)
        {
            return Mathf.Lerp(Mathf.Lerp(Mathf.PerlinNoise(x*f+seed,y*f),Mathf.PerlinNoise((x-1)*f+seed,y*f),x),
                Mathf.Lerp(Mathf.PerlinNoise(x*f+seed,(y-1)*f),Mathf.PerlinNoise((x-1)*f+seed,(y-1)*f),x),y);
        }
        static Texture2D RockTexture(bool slate)
        {
            const int n=512;var tex=new Texture2D(n,n,TextureFormat.RGB24,false);
            var pixels=new Color32[n*n];
            var dark=Hex(slate?"#3A4648":"#685747");var light=Hex(slate?"#68716E":"#9B8970");
            var moss=Hex(slate?"#3F5249":"#647C43");
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float u=x/(float)n,v=y/(float)n;
                float broad=TileNoise(u,v,5,17),fine=TileNoise(u,v,31,51);
                float strata=.5f+.5f*Mathf.Sin((v*9+TileNoise(u,v,6,8)*.6f)*2*Mathf.PI);
                float seam=1-Mathf.SmoothStep(0,1,Mathf.Abs(TileNoise(u,v,12,31)-.5f)*35f);
                Color c=Color.Lerp(dark,light,Mathf.Clamp01(broad*.63f+fine*.24f+strata*.13f));
                c=Color.Lerp(c,dark,seam*.35f);
                c=Color.Lerp(c,moss,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.51f,.76f,TileNoise(u,v,7,73)))*.75f);
                pixels[y*n+x]=c;
            }
            tex.SetPixels32(pixels);tex.Apply();return SaveArtTexture(slate?"T_RuinStone_v3":"T_WeatheredCliff_v3",tex,4);
        }

        // Match the original cap boundary; no collider or cap height changes.
        static void BuildShell(Cap cap,Transform parent,Material mat,float depth,bool closeBottom)
        {
            var ids=new Dictionary<Vector3Int,int>();var points=new List<Vector3>();
            int Key(Vector3 p)
            {
                var key=new Vector3Int(Mathf.RoundToInt(p.x*1000),Mathf.RoundToInt(p.y*1000),Mathf.RoundToInt(p.z*1000));
                if(!ids.TryGetValue(key,out int i)){i=points.Count;ids.Add(key,i);points.Add(p);}return i;
            }
            var count=new Dictionary<(int,int),int>();var directed=new Dictionary<(int,int),(int,int)>();
            var capTris=new List<int>();
            void Edge(int a,int b)
            {
                if(a==b)return;var k=a<b?(a,b):(b,a);
                if(count.TryGetValue(k,out int c))count[k]=c+1;else{count[k]=1;directed[k]=(a,b);}
            }
            for(int i=0;i<cap.Triangles.Length;i+=3)
            {
                var a=Key(cap.Vertices[cap.Triangles[i]]);var b=Key(cap.Vertices[cap.Triangles[i+1]]);var c=Key(cap.Vertices[cap.Triangles[i+2]]);
                if(a==b || b==c || a==c)continue;
                if(Vector3.Cross(points[b]-points[a],points[c]-points[a]).y<0){int tmp=b;b=c;c=tmp;}
                capTris.AddRange(new[]{a,b,c});Edge(a,b);Edge(b,c);Edge(c,a);
            }
            var boundary=count.Where(e=>e.Value==1).Select(e=>directed[e.Key]).ToArray();
            if(boundary.Length<3 || count.Any(e=>e.Value>2))throw new InvalidDataException("Invalid cap boundary: "+cap.Filter.name);
            var v=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            var center=points.Aggregate(Vector3.zero,(s,p)=>s+p)/points.Count;
            float[] levels=closeBottom?new[]{0f,.12f,.34f,.61f,.83f,1f}:new[]{0f,.28f,.68f,1f};
            Vector3 Ring(int id,int row)
            {
                var p=points[id];float t=levels[row];
                if(row==0)return p;
                float taper=closeBottom?Mathf.Lerp(1,.28f,Mathf.Pow(t,1.45f)):1f+.035f*Mathf.Sin(t*Mathf.PI)-.035f*t;
                float relief=(Mathf.PerlinNoise(p.x*.6f+row*.42f,p.z*.6f)-.5f)*.10f*Mathf.Sin(t*Mathf.PI);
                var off=new Vector3(p.x-center.x,0,p.z-center.z)*(taper+relief);
                return new Vector3(center.x+off.x,p.y-depth*t,center.z+off.z);
            }
            foreach(var edge in boundary)
            {
                var (a,b)=edge;float width=Vector3.Distance(points[a],points[b]);
                float offset=Mathf.PerlinNoise(points[a].x*.13f,points[a].z*.13f)*2f;
                int start=v.Count;
                for(int row=0;row<levels.Length;row++)
                {
                    v.Add(parent.InverseTransformPoint(Ring(a,row)));v.Add(parent.InverseTransformPoint(Ring(b,row)));
                    uv.Add(new Vector2(offset,levels[row]*depth/3));uv.Add(new Vector2(offset+width/3,levels[row]*depth/3));
                    if(row==0)continue;int k=start+(row-1)*2;
                    triangles.AddRange(new[]{k,k+2,k+3,k,k+3,k+1});
                }
            }
            if(closeBottom)
            {
                int start=v.Count;
                for(int i=0;i<points.Count;i++)
                {var p=Ring(i,levels.Length-1);v.Add(parent.InverseTransformPoint(p));uv.Add(new Vector2(p.x/4,p.z/4));}
                for(int i=0;i<capTris.Count;i+=3)triangles.AddRange(new[]{start+capTris[i],start+capTris[i+2],start+capTris[i+1]});
            }
            SaveVisualMesh(parent,"V3_Shell_"+cap.Filter.name,v,uv,triangles,mat);
        }
        static MeshRenderer SaveVisualMesh(Transform parent,string name,List<Vector3> v,List<Vector2> uv,List<int> tris,Material material)
        {
            var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+name+".asset"));
            var obj=Group(parent,name);obj.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=obj.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.receiveShadows=true;return r;
        }
        static void PaintCap(Cap cap,Material material,float tileMetres)
        {
            var source=cap.Filter.sharedMesh;var mesh=Object.Instantiate(source);mesh.name=source.name+"_ArtV3";
            mesh.uv=cap.Vertices.Select(p=>new Vector2(p.x/tileMetres,p.z/tileMetres)).ToArray();
            AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+mesh.name+".asset"));
            Undo.RecordObject(cap.Filter,"V3 cap UV");cap.Filter.sharedMesh=mesh;
            Undo.RecordObject(cap.Renderer,"V3 cap material");var mats=cap.Renderer.sharedMaterials;mats[0]=material;cap.Renderer.sharedMaterials=mats;
        }
        static void HideArt(Renderer r)
        {if(r!=null && r.enabled){Undo.RecordObject(r,"Retire overlapping V1/V2 art");r.enabled=false;}}
        static bool ApplyArtV3(Scene scene)
        {
            if(!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)return false;
            Transform Root(string n)=>scene.GetRootGameObjects().FirstOrDefault(g=>g.name==n)?.transform;
            var meadow=Root("03_Zone1_OriginMeadow");var ocean=Root("04_Zone2_AquaticAbyss");var sky=Root("05_Zone3_SkyAstral");
            var ruins=Root("06_Zone4_RuinedPlateau");var vista=Root("07_Zone5_CloudSea_And_Vista");
            if(meadow==null || ocean==null || sky==null || ruins==null || vista==null || meadow.Find(FinishMarker)==null || meadow.Find(ArtMarker)!=null)return false;
            var shader=Shader.Find("Dravio/Diorama/SG_Dravio_StylizedSurface");
            var cliff=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+Models[1]+".obj");
            var cliffTex=Texture(Models[1]+"_BaseColor",false);
            if(shader==null || cliff==null || cliffTex==null || !File.Exists(Folder+"/T_Dravio_Grass_Seamless.jpg"))return false;
            var warm=MaterialFor("V3_WarmRock",shader,RockTexture(false),Color.white,Color.white);
            var slate=MaterialFor("V3_RuinStone",shader,RockTexture(true),Color.white,Color.white);
            var grass=MaterialFor("V3_SoftGrass",shader,SoftGrass(),Color.white,Color.white);
            var debrisMat=MaterialFor("V3_RuinDebris",shader,cliffTex,Hex("#79837A"),Hex("#3F5249"),.18f);
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Final Art Pass v3");
            try
            {
                var mg=Group(meadow,ArtMarker);var og=Group(ocean,ArtMarker);var sg=Group(sky,ArtMarker);var rg=Group(ruins,ArtMarker);Group(vista,ArtMarker);
                foreach(var zone in new[]{meadow,ocean,sky,ruins})
                {
                    var old=zone.Find(FinishMarker);
                    if(old!=null)foreach(var r in old.GetComponentsInChildren<Renderer>(true))HideArt(r);
                }
                var main=new Cap(meadow.Find("Main_Plateau"));PaintCap(main,grass,Mathf.Max(.1f,Mathf.Max(main.Bounds.size.x,main.Bounds.size.z)/8f));
                BuildShell(main,mg,warm,1.8f,false);
                foreach(var n in new[]{"Coastal_Terrace","Reef_Terrace","Crystal_Abyss"})BuildShell(new Cap(ocean.Find(n)),og,warm,1.5f,false);
                void CloseIsland(Cap cap,Transform group,Material mat)
                {
                    float top=cap.Triangles.Select(i=>cap.Vertices[i].y).Max();
                    float depth=Mathf.Clamp(top-cap.Vertices.Min(p=>p.y),2.5f,28f);
                    BuildShell(cap,group,mat,depth,true);
                }
                foreach(var n in new[]{"Windmill_Island","Twin_Island_Left","Twin_Island_Right","Astral_Island"})CloseIsland(new Cap(sky.Find(n)),sg,warm);
                var ruin=new Cap(ruins.Find("Ruined_Plateau"));PaintCap(ruin,slate,5f);CloseIsland(ruin,rg,slate);
                foreach(var zone in new[]{sky,ruins})
                {
                    var old=zone.Find(Marker);
                    if(old==null)continue;
                    foreach(Transform child in old)
                        if(child.name.StartsWith(Models[0],StringComparison.Ordinal))
                            foreach(var r in child.GetComponentsInChildren<Renderer>(true))HideArt(r);
                }
                foreach(var zone in new[]{meadow,ocean})
                {
                    var holder=zone.Find(Marker);if(holder==null)continue;int i=0;
                    foreach(Transform tr in holder)
                    {
                        if(!tr.name.StartsWith(Models[1],StringComparison.Ordinal))continue;
                        var before=BoundsOf(tr.gameObject);Undo.RecordObject(tr,"V3 cliff variation");
                        tr.localScale=Vector3.Scale(tr.localScale,new Vector3(1+.12f*Mathf.Sin(i*2.39f),1+.16f*Mathf.Cos(i*1.71f),1+.10f*Mathf.Sin(i*1.9f)));
                        tr.Rotate(0,7*Mathf.Sin(i*2.11f),0,Space.World);var after=BoundsOf(tr.gameObject);
                        tr.position+=new Vector3(before.center.x-after.center.x,before.max.y-after.max.y,before.center.z-after.center.z);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(tr);i++;
                    }
                }
                var gate=ruins.Find("LM_RuinedGates");Bounds? gb=gate!=null?BoundsOf(gate.gameObject):(Bounds?)null;
                int placed=0;var used=new List<Vector3>();
                for(int i=0;i<40 && placed<11;i++)
                {
                    float a=i*2.399963f;if(!ruin.Edge(a,out var p,out var dir))continue;
                    float w=1.6f+.75f*(i%4);p-=dir*(w*.65f+.4f);
                    if(!ruin.Height(new Vector2(p.x,p.z),out float y))continue;p.y=y;
                    if(used.Any(q=>Vector3.Distance(q,p)<2.4f))continue;
                    if(gb.HasValue){var b=gb.Value;b.Expand(new Vector3(w+1,100,w+1));if(b.Contains(p))continue;}
                    var g=(GameObject)PrefabUtility.InstantiatePrefab(cliff,scene);Undo.RegisterCreatedObjectUndo(g,"V3 ruin rock");g.transform.SetParent(rg,true);
                    g.transform.rotation=Quaternion.identity;var bounds=BoundsOf(g);float h=.65f+.32f*(i%4);
                    g.transform.localScale=Vector3.Scale(g.transform.localScale,new Vector3(w/Mathf.Max(.001f,bounds.size.x),h/Mathf.Max(.001f,bounds.size.y),w*.7f/Mathf.Max(.001f,bounds.size.z)));
                    g.transform.rotation=Quaternion.Euler(0,i*137.5f,0);bounds=BoundsOf(g);
                    g.transform.position+=p-Vector3.up*.08f-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                    foreach(var r in g.GetComponentsInChildren<MeshRenderer>(true)){r.sharedMaterials=Enumerable.Repeat(debrisMat,r.sharedMaterials.Length).ToArray();r.receiveShadows=true;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
                    foreach(var c in g.GetComponentsInChildren<Collider>(true))c.enabled=false;
                    used.Add(p);placed++;
                }
                var hills=vista.Find(FinishMarker);
                if(hills!=null)
                {
                    var hazeShader=Shader.Find("Universal Render Pipeline/Unlit");Material haze=null;
                    if(hazeShader!=null)
                    {
                        string path=Folder+"/M_V3_Horizon.mat";haze=AssetDatabase.LoadAssetAtPath<Material>(path);
                        if(haze==null){haze=new Material(hazeShader);AssetDatabase.CreateAsset(haze,path);}
                        haze.SetColor("_BaseColor",Hex("#ADC3D4"));EditorUtility.SetDirty(haze);
                    }
                    foreach(var r in hills.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var tr=r.transform;Undo.RecordObject(tr,"V3 distant horizon");Undo.RecordObject(r,"V3 atmospheric horizon");
                        var b=r.bounds;var dir=Vector3.ProjectOnPlane(b.center-main.Bounds.center,Vector3.up).normalized;
                        var target=b.center+dir*32+Vector3.down*(b.max.y-main.Bounds.center.y+6f);
                        tr.localScale=Vector3.Scale(tr.localScale,new Vector3(1.15f,.72f,1.15f));tr.position+=target-r.bounds.center;
                        if(haze!=null)r.sharedMaterial=haze;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
                    }
                }
                var flow=Shader.Find("Dravio/Diorama/SG_Dravio_WaterfallAndWind");
                var urp=Shader.Find("Universal Render Pipeline/Unlit");
                if(flow!=null && urp!=null)
                {
                    string path=Folder+"/M_V3_WaterfallCurtain.mat";
                    var curtain=AssetDatabase.LoadAssetAtPath<Material>(path);
                    if(curtain==null){curtain=new Material(urp);AssetDatabase.CreateAsset(curtain,path);}
                    curtain.SetColor("_BaseColor",new Color(.24f,.65f,.73f,.64f));
                    curtain.SetFloat("_Surface",1);curtain.SetFloat("_Blend",0);curtain.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    curtain.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);curtain.SetFloat("_ZWrite",0);curtain.SetFloat("_Cull",0);
                    curtain.SetOverrideTag("RenderType","Transparent");curtain.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");curtain.renderQueue=2999;EditorUtility.SetDirty(curtain);
                    foreach(var zone in new[]{meadow,ocean,sky})
                    foreach(var r in zone.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled && r.sharedMaterial!=null && r.sharedMaterial.shader==flow &&
                         (r.name.IndexOf("Waterfall",StringComparison.OrdinalIgnoreCase)>=0 || r.name.StartsWith("Cascade_",StringComparison.Ordinal))).ToArray())
                    {
                        var b=r.bounds;if(b.size.y<.5f)continue;
                        var axis=b.size.x>=b.size.z?Vector3.right:Vector3.forward;float width=Mathf.Max(b.size.x,b.size.z)*1.25f;
                        var parent=zone.Find(ArtMarker);var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
                        for(int row=0;row<=8;row++)
                        {
                            float f=row/8f;var c=new Vector3(b.center.x,Mathf.Lerp(b.max.y,b.min.y,f),b.center.z);
                            float w=width*.5f*Mathf.Lerp(.88f,1f,f);
                            v.Add(parent.InverseTransformPoint(c-axis*w));v.Add(parent.InverseTransformPoint(c+axis*w));uv.Add(new Vector2(0,1-f));uv.Add(new Vector2(1,1-f));
                            if(row>0){int k=(row-1)*2;tri.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3});}
                        }
                        var backing=SaveVisualMesh(parent,"V3_Curtain_"+r.name,v,uv,tri,curtain);backing.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;backing.receiveShadows=false;
                        string matPath=Folder+"/M_V3_Flow_"+r.sharedMaterial.name+".mat";
                        var toned=AssetDatabase.LoadAssetAtPath<Material>(matPath);
                        if(toned==null){toned=new Material(r.sharedMaterial);AssetDatabase.CreateAsset(toned,matPath);}
                        toned.SetColor("_BaseColor",new Color(.22f,.59f,.68f,.48f));EditorUtility.SetDirty(toned);
                        Undo.RecordObject(r,"V3 waterfall highlights");r.sharedMaterial=toned;
                    }
                }
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);Undo.CollapseUndoOperations(undo);
                Debug.Log($"[Dravio Art] V3: closed floating island shells, textured ruin cap, softened grass, {placed} ruin rocks, distant horizon and waterfall curtains.");return true;
            }
            catch{Undo.RevertAllDownToGroup(undo);throw;}
        }

        // V4: sculpted silhouettes are the visible rock. V3 shells remain as a recessed,
        // continuous backing, never again as the primary exterior. This is a scene-only migration.
        const string SculptedMarker="TerrainBeautySculpted_v4";

        static void ShowV4(Renderer r)
        {
            if(r==null || r.enabled)return;
            Undo.RecordObject(r,"Restore sculpted terrain");r.enabled=true;
            if(PrefabUtility.IsPartOfPrefabInstance(r))PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
        static void AssignV4(Renderer r,Material[] mats)
        {
            Undo.RecordObject(r,"V4 terrain materials");r.sharedMaterials=mats;
            if(PrefabUtility.IsPartOfPrefabInstance(r))PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
        static Material CopyV4(string name,Material source)
        {
            string path=Folder+"/M_V4_"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(source);AssetDatabase.CreateAsset(m,path);}
            else {m.shader=source.shader;m.CopyPropertiesFromMaterial(source);}
            EditorUtility.SetDirty(m);return m;
        }
        static void SetV4(Material m,string property,float value){if(m.HasProperty(property))m.SetFloat(property,value);}
        static void ColorV4(Material m,string property,Color value){if(m.HasProperty(property))m.SetColor(property,value);}

        static Texture2D GrassV4()
        {
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(!ImageConversion.LoadImage(tex,File.ReadAllBytes(Folder+"/T_Dravio_Grass_Seamless.jpg")))
            {Object.DestroyImmediate(tex);throw new InvalidDataException("Missing readable grass texture");}
            var p=tex.GetPixels32();float average=0;
            foreach(Color32 q in p)average+=(.2126f*q.r+.7152f*q.g+.0722f*q.b)/255f;
            average/=Mathf.Max(1,p.Length);
            for(int i=0;i<p.Length;i++)
            {
                Color c=p[i];float l=.2126f*c.r+.7152f*c.g+.0722f*c.b;
                float detail=(l-average)*.48f;
                // A muted sage/meadow palette with the original hand-painted detail.
                Color target=Hex("#91AD68");
                target.r=Mathf.Clamp01(target.r+detail);
                target.g=Mathf.Clamp01(target.g+detail);
                target.b=Mathf.Clamp01(target.b+detail);
                target.a=c.a;p[i]=Color.Lerp(c,target,.78f);
            }
            tex.SetPixels32(p);tex.Apply();return SaveArtTexture("T_Grass_Cozy_v4",tex,4);
        }

        // Periodic Voronoi stone blocks, irregular joints and broad moss; no repeated horizontal stripes.
        static Texture2D RuinTextureV4()
        {
            const int n=512,cells=6;
            var tex=new Texture2D(n,n,TextureFormat.RGB24,false);var pixels=new Color32[n*n];
            float Hash(int x,int y,int seed)
            {
                x=(x%cells+cells)%cells;y=(y%cells+cells)%cells;
                unchecked
                {
                    uint h=(uint)(x*374761393+y*668265263+seed*1442695041);
                    h=(h^(h>>13))*1274126177u;return (h^(h>>16))/4294967295f;
                }
            }
            Color dark=Hex("#39454A"),mid=Hex("#566568"),light=Hex("#78817D"),green=Hex("#526A50");
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float u=x/(float)n,v=y/(float)n;
                float px=u*cells+.30f*(TileNoise(u,v,5,22)-.5f),py=v*cells+.30f*(TileNoise(u,v,5,42)-.5f);
                int ix=Mathf.FloorToInt(px),iy=Mathf.FloorToInt(py);
                float first=99,second=99,shade=.5f;
                for(int a=-1;a<=1;a++)for(int b=-1;b<=1;b++)
                {
                    int cx=ix+a,cy=iy+b;
                    float dx=px-(cx+.2f+.6f*Hash(cx,cy,1)),dy=py-(cy+.2f+.6f*Hash(cx,cy,2));
                    float d=dx*dx+dy*dy;
                    if(d<first){second=first;first=d;shade=Hash(cx,cy,3);}
                    else if(d<second)second=d;
                }
                float joint=Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Sqrt(second)-Mathf.Sqrt(first))/.095f));
                float fine=TileNoise(u,v,28,91),broad=TileNoise(u,v,5,23);
                Color stone=Color.Lerp(dark,mid,.55f+.40f*shade);
                stone=Color.Lerp(stone,light,Mathf.Clamp01((fine-.35f)*.46f+broad*.20f));
                stone=Color.Lerp(dark,stone,.25f+.75f*joint);
                float moss=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.47f,.76f,TileNoise(u,v,4,57)+fine*.10f));
                stone=Color.Lerp(stone,green,moss*.65f);
                pixels[y*n+x]=stone;
            }
            tex.SetPixels32(pixels);tex.Apply();return SaveArtTexture("T_Ruins_WeatheredSlabs_v4",tex,4);
        }

        // Recess only the generated backing. Keep the actual cap boundary watertight.
        static void RecessShellV4(MeshFilter filter,Cap cap,Material material)
        {
            var source=filter.sharedMesh;if(source==null)return;
            var mesh=Object.Instantiate(source);mesh.name=source.name+"_RecessV4";
            var vs=mesh.vertices;var world=vs.Select(p=>filter.transform.TransformPoint(p)).ToArray();
            float maxY=world.Max(p=>p.y),minY=world.Min(p=>p.y);
            var c=cap.Triangles.Select(i=>cap.Vertices[i]).Aggregate(Vector3.zero,(sum,p)=>sum+p)/cap.Triangles.Length;
            for(int i=0;i<vs.Length;i++)
            {
                var p=world[i];float d=maxY-p.y;
                // The first few centimetres still meet the cap; then retreat behind sculpted rock.
                float inset=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.04f,Mathf.Min(1.5f,(maxY-minY)*.55f),d));
                float k=Mathf.Lerp(1,.58f,inset);
                p.x=c.x+(p.x-c.x)*k;p.z=c.z+(p.z-c.z)*k;
                // Shorten the backing below the top so the sculpted tip owns the silhouette.
                p.y=maxY-d*Mathf.Lerp(1,.78f,inset);
                vs[i]=filter.transform.InverseTransformPoint(p);
            }
            mesh.vertices=vs;mesh.RecalculateNormals();mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+mesh.name+".asset"));
            Undo.RecordObject(filter,"Recess V3 closure");filter.sharedMesh=mesh;
            var r=filter.GetComponent<MeshRenderer>();if(r!=null)AssignV4(r,new[]{material});
        }

        // Preserve source texture UVs, fit the imported rock to the exact cap bounds and ground line.
        static bool RestoreIslandV4(Cap cap,Transform oldGroup,Transform v3Group,HashSet<Transform> used,Material sculpt,Material seam)
        {
            var candidates=oldGroup.Cast<Transform>().Where(t=>t.name.StartsWith(Models[0],StringComparison.Ordinal) &&
                !used.Contains(t) && t.GetComponentsInChildren<MeshRenderer>(true).Length>0).ToArray();
            if(candidates.Length==0)return false;
            var capPoints=cap.Triangles.Select(i=>cap.Vertices[i]).ToArray();
            var cb=new Bounds(capPoints[0],Vector3.zero);foreach(var p in capPoints)cb.Encapsulate(p);
            var rock=candidates.OrderBy(t=>{
                var b=BoundsOf(t.gameObject);
                return Vector2.Distance(new Vector2(b.center.x,b.center.z),new Vector2(cb.center.x,cb.center.z));
            }).First();
            var before=BoundsOf(rock.gameObject);
            if(Vector2.Distance(new Vector2(before.center.x,before.center.z),new Vector2(cb.center.x,cb.center.z))>Mathf.Max(cb.extents.x,cb.extents.z)*1.5f)return false;
            used.Add(rock);
            var shell=v3Group.Find("V3_Shell_"+cap.Filter.name)?.GetComponent<MeshFilter>();
            float depth=shell!=null?BoundsOf(shell.gameObject).size.y:before.size.y;
            Undo.RecordObject(rock,"Fit sculpted island to cap");
            // Keep a broad irregular shoulder directly below the cap; no cone-shaped replacement.
            rock.localScale=Vector3.Scale(rock.localScale,new Vector3(cb.size.x*.99f/Mathf.Max(.001f,before.size.x),
                Mathf.Max(2,depth*.98f)/Mathf.Max(.001f,before.size.y),cb.size.z*.99f/Mathf.Max(.001f,before.size.z)));
            var after=BoundsOf(rock.gameObject);
            rock.position+=new Vector3(cb.center.x-after.center.x,cb.min.y-.045f-after.max.y,cb.center.z-after.center.z);
            PrefabUtility.RecordPrefabInstancePropertyModifications(rock);
            foreach(var r in rock.GetComponentsInChildren<MeshRenderer>(true))
            {AssignV4(r,Enumerable.Repeat(sculpt,r.sharedMaterials.Length).ToArray());ShowV4(r);}
            if(shell!=null)RecessShellV4(shell,cap,seam);
            return true;
        }

        static GameObject PlaceRockV4(Scene scene,GameObject model,Transform group,Vector3 position,Vector3 size,float yaw,Material material,bool top)
        {
            var g=(GameObject)PrefabUtility.InstantiatePrefab(model,scene);
            Undo.RegisterCreatedObjectUndo(g,"V4 sculpted rock");g.transform.SetParent(group,true);g.transform.rotation=Quaternion.identity;
            if(model.name.StartsWith(Models[1],StringComparison.Ordinal))PositiveCliffScaleV8(g.transform);
            var b=BoundsOf(g);
            g.transform.localScale=Vector3.Scale(g.transform.localScale,new Vector3(size.x/Mathf.Max(.001f,b.size.x),size.y/Mathf.Max(.001f,b.size.y),size.z/Mathf.Max(.001f,b.size.z)));
            g.transform.rotation=Quaternion.Euler(0,yaw,0);b=BoundsOf(g);
            g.transform.position+=position-new Vector3(b.center.x,top?b.max.y:b.min.y,b.center.z);
            foreach(var r in g.GetComponentsInChildren<MeshRenderer>(true))AssignV4(r,Enumerable.Repeat(material,r.sharedMaterials.Length).ToArray());
            foreach(var c in g.GetComponentsInChildren<Collider>(true))c.enabled=false;
            return g;
        }

        // A visual shelf rooted in the island, not a free-floating rectangular podium.
        // Does not change the portal's scale or any gameplay/plot transform.
        static bool SupportPortalV4(Scene scene,Transform sky,Transform group,Cap cap,GameObject cliff,Material stone,Material sculpt)
        {
            var portal=sky.Find("LM_AstralPortal");if(portal==null)return false;
            var body=BoundsOf(portal.gameObject);if(body.size.y<.1f)return false;
            var feet=new List<Vector3>();
            foreach(var f in portal.GetComponentsInChildren<MeshFilter>(true))
            {
                if(f.sharedMesh==null || !f.sharedMesh.isReadable)continue;
                foreach(var q in f.sharedMesh.vertices){var p=f.transform.TransformPoint(q);if(p.y<body.min.y+body.size.y*.18f)feet.Add(p);}
            }
            Bounds foot=body;if(feet.Count>0){foot=new Bounds(feet[0],Vector3.zero);foreach(var p in feet)foot.Encapsulate(p);}
            var center=cap.Triangles.Select(i=>cap.Vertices[i]).Aggregate(Vector3.zero,(sum,p)=>sum+p)/cap.Triangles.Length;
            var p0=new Vector3(foot.center.x,body.min.y,foot.center.z);
            Vector3 inward=Vector3.ProjectOnPlane(center-p0,Vector3.up);
            if(inward.sqrMagnitude<.001f)inward=Vector3.left;
            inward.Normalize();
            // Keep the current approved landmark position. Only add the support under it.
            var half=new Vector2(Mathf.Max(.8f,foot.extents.x)+.12f,Mathf.Max(.8f,foot.extents.z)+.12f);
            var prev=sky.Find("AstralPlacement_v3");if(prev!=null)foreach(var rr in prev.GetComponentsInChildren<Renderer>(true))HideArt(rr);
            // The octagonal top encloses the complete foot AABB (chamfer is outside the footprint).
            float dx=half.x+.22f,dz=half.y+.22f;
            var ring=new[]{new Vector2(-dx,-half.y),new Vector2(-half.x,-dz),new Vector2(half.x,-dz),new Vector2(dx,-half.y),
                           new Vector2(dx,half.y),new Vector2(half.x,dz),new Vector2(-half.x,dz),new Vector2(-dx,half.y)};
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            float depth=Mathf.Clamp(Mathf.Min(dx,dz)*1.6f,2.1f,5f);
            for(int row=0;row<4;row++)
            {
                float f=row/3f,scale=new[]{1f,1.025f,.79f,.48f}[row];
                float shift=f*Mathf.Min(Vector2.Distance(new Vector2(center.x,center.z),new Vector2(p0.x,p0.z))*.75f,Mathf.Max(dx,dz));
                var c=p0+inward*shift-Vector3.up*(depth*f+.015f);
                foreach(var q in ring)
                {
                    var p=c+new Vector3(q.x*scale,0,q.y*scale);
                    vertices.Add(group.InverseTransformPoint(p));uv.Add(new Vector2(p.x/3+p.y*.17f,p.z/3+p.y*.25f));
                }
            }
            int top=vertices.Count;vertices.Add(group.InverseTransformPoint(p0-Vector3.up*.015f));uv.Add(new Vector2(p0.x/3,p0.z/3));
            int bottom=vertices.Count;vertices.Add(group.InverseTransformPoint(p0+inward*Mathf.Min(Vector2.Distance(new Vector2(center.x,center.z),new Vector2(p0.x,p0.z))*.75f,Mathf.Max(dx,dz))-Vector3.up*(depth+.015f)));uv.Add(Vector2.zero);
            for(int i=0;i<8;i++)
            {
                int j=(i+1)%8;tris.AddRange(new[]{top,j,i,bottom,24+i,24+j});
                for(int row=0;row<3;row++){int a=row*8+i,b=row*8+j;tris.AddRange(new[]{a,a+8,b+8,a,b+8,b});}
            }
            SaveVisualMesh(group,"V4_AstralRockShelf",vertices,uv,tris,stone);
            // Two uneven rock buttresses bridge the shelf underside toward the original island.
            var lateral=Vector3.Cross(Vector3.up,inward);
            float width=Mathf.Clamp(Mathf.Min(dx,dz)*1.15f,1.4f,3.3f);
            for(int i=-1;i<=1;i+=2)
            {
                var pos=p0+inward*(Mathf.Min(dx,dz)*.55f)+lateral*i*(Mathf.Min(dx,dz)*.42f)-Vector3.up*.42f;
                PlaceRockV4(scene,cliff,group,pos,new Vector3(width,depth*.82f,width*.82f),i*27f,sculpt,true);
            }
            return true;
        }

        static bool ApplyArtV4(Scene scene)
        {
            if(!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)return false;
            Transform Root(string n)=>scene.GetRootGameObjects().FirstOrDefault(g=>g.name==n)?.transform;
            var meadow=Root("03_Zone1_OriginMeadow");var ocean=Root("04_Zone2_AquaticAbyss");var sky=Root("05_Zone3_SkyAstral");
            var ruins=Root("06_Zone4_RuinedPlateau");var vista=Root("07_Zone5_CloudSea_And_Vista");
            if(meadow==null || ocean==null || sky==null || ruins==null || vista==null ||
               meadow.Find(ArtMarker)==null || meadow.Find(SculptedMarker)!=null)return false;
            var shader=Shader.Find("Dravio/Diorama/SG_Dravio_StylizedSurface");
            var cliff=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+Models[1]+".obj");
            var islandTex=Texture(Models[0]+"_BaseColor",false);var cliffTex=Texture(Models[1]+"_BaseColor",false);
            if(shader==null || cliff==null || islandTex==null || cliffTex==null ||
               !File.Exists(Folder+"/T_Dravio_Grass_Seamless.jpg"))return false;
            var skyOld=sky.Find(Marker);var ruinOld=ruins.Find(Marker);
            var skyV3=sky.Find(ArtMarker);var ruinV3=ruins.Find(ArtMarker);
            if(skyOld==null || ruinOld==null || skyV3==null || ruinV3==null)return false;
            var main=new Cap(meadow.Find("Main_Plateau"));
            var floating=new[]{"Windmill_Island","Twin_Island_Left","Twin_Island_Right","Astral_Island"}.Select(n=>new Cap(sky.Find(n))).ToArray();
            var ruin=new Cap(ruins.Find("Ruined_Plateau"));
            var terrainGrass=MaterialFor("V4_CozyGrass",shader,GrassV4(),Color.white,Color.white);
            SetV4(terrainGrass,"_GroundDetail",.04f);SetV4(terrainGrass,"_RimStrength",.04f);
            SetV4(terrainGrass,"_BrightFantasy",0);
            var capStone=MaterialFor("V4_RuinCap",shader,RuinTextureV4(),Color.white,Hex("#3F5249"),.06f);
            SetV4(capStone,"_GroundDetail",.12f);
            var warmTex=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/T_WeatheredCliff_v3.png");
            var warm=MaterialFor("V4_WarmBacking",shader,warmTex!=null?warmTex:Texture2D.whiteTexture,Hex("#98856E"),Hex("#77865B"),.08f);
            var warmSculpt=MaterialFor("V4_IslandSculpted",shader,islandTex,Hex("#E2DCC5"),Hex("#849661"),.06f);
            var ruinSculpt=MaterialFor("V4_RuinSculpted",shader,islandTex,Hex("#82918D"),Hex("#3F5249"),.12f);
            var slateCliff=MaterialFor("V4_RuinCliff",shader,cliffTex,Hex("#788783"),Hex("#3F5249"),.12f);
            var warmCliff=MaterialFor("V4_CliffSculpted",shader,cliffTex,Hex("#E0D7BD"),Hex("#899B65"),.08f);
            var used=new HashSet<Transform>();int restored=0,relief=0;
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Final Art Pass v4");
            try
            {
                var mg=Group(meadow,SculptedMarker);var og=Group(ocean,SculptedMarker);var sg=Group(sky,SculptedMarker);var rg=Group(ruins,SculptedMarker);
                foreach(var cap in floating)
                {
                    if(RestoreIslandV4(cap,skyOld,skyV3,used,warmSculpt,warm))restored++;
                    else Debug.LogWarning("[Dravio Art v4] Missing sculpted body for "+cap.Filter.name+"; kept closed V3 shell.");
                    PaintCap(cap,terrainGrass,5.8f);
                }
                if(RestoreIslandV4(ruin,ruinOld,ruinV3,used,ruinSculpt,capStone))restored++;
                else Debug.LogWarning("[Dravio Art v4] Missing ruined island body; kept V3 shell.");
                PaintCap(main,terrainGrass,Mathf.Max(.1f,Mathf.Max(main.Bounds.size.x,main.Bounds.size.z)/8f));
                PaintCap(ruin,capStone,9f);

                // Match the visible raised gameplay supports to the meadow/sky grass, not the plots themselves.
                foreach(var zone in new[]{meadow,sky})
                foreach(Transform child in zone)
                {
                    if(!child.name.StartsWith("PLOT_",StringComparison.Ordinal) || !child.name.EndsWith("_Support",StringComparison.Ordinal))continue;
                    var f=child.GetComponent<MeshFilter>();var r=child.GetComponent<MeshRenderer>();
                    if(f!=null && f.sharedMesh!=null && r!=null && f.sharedMesh.GetTriangles(0).Length>0)PaintCap(new Cap(child),terrainGrass,5.8f);
                }
                // Tone the existing detailed cliff modules rather than replace them by a uniform cone.
                foreach(var zone in new[]{meadow,ocean})
                {
                    var holder=zone.Find(Marker);if(holder==null)continue;
                    foreach(Transform child in holder)
                    if(child.name.StartsWith(Models[1],StringComparison.Ordinal))
                    foreach(var r in child.GetComponentsInChildren<MeshRenderer>(true))
                        AssignV4(r,Enumerable.Repeat(warmCliff,r.sharedMaterials.Length).ToArray());
                }
                // Hide v3 ruin pebble props but not the cap/shell. Replace with larger rock strata at uneven intervals.
                foreach(Transform child in ruinV3)
                    if(child.name.StartsWith(Models[1],StringComparison.Ordinal))
                        foreach(var rr in child.GetComponentsInChildren<Renderer>(true))HideArt(rr);
                var gate=ruins.Find("LM_RuinedGates");Bounds? gateBounds=gate!=null?BoundsOf(gate.gameObject):(Bounds?)null;
                var placed=new List<Vector3>();
                for(int i=0;i<42 && relief<8;i++)
                {
                    float a=i*2.399963f;if(!ruin.Edge(a,out var p,out var dir))continue;
                    float w=2.4f+.7f*(i%4);p-=dir*(w*.67f+.2f);
                    if(!ruin.Height(new Vector2(p.x,p.z),out float y))continue;p.y=y;
                    if(placed.Any(q=>Vector3.Distance(q,p)<3.4f))continue;
                    if(gateBounds.HasValue){var b=gateBounds.Value;b.Expand(new Vector3(w+1,100,w+1));if(b.Contains(p))continue;}
                    PlaceRockV4(scene,cliff,rg,p-Vector3.up*.10f,new Vector3(w,.8f+.35f*(i%4),w*.76f),i*137.5f,slateCliff,false);
                    placed.Add(p);relief++;
                }
                bool portalSupported=SupportPortalV4(scene,sky,sg,floating[3],cliff,warm,warmCliff);

                // The distant solid mountains obstruct the UI and read as a floating grey blob.
                // Hide only the named ridge meshes; preserve cloud sea, lighting and skybox.
                foreach(var zone in new[]{meadow,vista})
                foreach(var rr in zone.GetComponentsInChildren<MeshRenderer>(true))
                    if(rr.name.StartsWith("ClosedHorizon_",StringComparison.Ordinal) ||
                       (rr.name.StartsWith("VistaPeak_",StringComparison.Ordinal) && rr.name.EndsWith("_Ridge",StringComparison.Ordinal)) ||
                       (rr.name.StartsWith("VistaPeak_",StringComparison.Ordinal) && rr.transform.parent==vista))
                        HideArt(rr);

                // Local material overrides: no global water shader change and no shared landmark texture edits.
                var waterShader=Shader.Find("Dravio/Diorama/SG_Dravio_StylizedWater");
                if(waterShader!=null)
                {
                    var maps=new Dictionary<Material,Material>();
                    foreach(var zone in new[]{meadow,ocean})
                    foreach(var rr in zone.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if(!rr.enabled)continue;
                        var slots=rr.sharedMaterials;bool changed=false;
                        for(int i=0;i<slots.Length;i++)
                        {
                            var source=slots[i];if(source==null || source.shader!=waterShader)continue;
                            if(!maps.TryGetValue(source,out var m))
                            {
                                m=CopyV4("Water_"+maps.Count,source);
                                Color color=source.GetColor("_BaseColor");
                                Color target=Hex("#579EAB");target.a=color.a;
                                ColorV4(m,"_BaseColor",Color.Lerp(color,target,.82f));
                                SetV4(m,"_RimStrength",.035f);maps.Add(source,m);
                            }
                            slots[i]=m;changed=true;
                        }
                        if(changed)AssignV4(rr,slots);
                    }
                    // The solid abyss rim is rock, not a thick navy water wall.
                    foreach(var n in new[]{"Reef_Terrace","Crystal_Abyss"})
                    {
                        var t=ocean.Find(n);if(t==null)continue;var c=new Cap(t);
                        var mats=c.Renderer.sharedMaterials;if(mats.Length<2)continue;
                        var baseMat=mats[0];
                        if(baseMat!=null && baseMat.shader!=waterShader)
                        {
                            var dark=CopyV4("DeepPool_"+n,baseMat);
                            ColorV4(dark,"_BaseColor",Hex("#386C80"));
                            ColorV4(dark,"_TopColor",Hex("#386C80"));SetV4(dark,"_MossCoverage",0);
                            mats[0]=dark;
                        }
                        mats[1]=warm;AssignV4(c.Renderer,mats);
                        // Give the side material useful world-space UVs rather than a flat beige swatch.
                        var old=c.Filter.sharedMesh;var mesh=Object.Instantiate(old);mesh.name=old.name+"_CoastV4";
                        var uv=old.uv;if(uv.Length!=old.vertexCount)uv=new Vector2[old.vertexCount];
                        foreach(int idx in old.GetTriangles(1)){var p=c.Vertices[idx];uv[idx]=new Vector2((p.x+p.z)/4,p.y/3);}
                        mesh.uv=uv;AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+mesh.name+".asset"));
                        Undo.RecordObject(c.Filter,"Coastal rim UV");c.Filter.sharedMesh=mesh;
                    }
                }
                // Retain animated highlights; soften the v3 curtain backing without affecting wind ribbons.
                foreach(var zone in new[]{meadow,ocean,sky})
                {
                    var old=zone.Find(ArtMarker);if(old==null)continue;
                    foreach(var rr in old.GetComponentsInChildren<MeshRenderer>(true))
                    if(rr.name.StartsWith("V3_Curtain_",StringComparison.Ordinal) && rr.sharedMaterial!=null)
                    {
                        var m=CopyV4("WaterfallCurtain",rr.sharedMaterial);
                        ColorV4(m,"_BaseColor",new Color(.37f,.72f,.75f,.42f));AssignV4(rr,new[]{m});
                    }
                }
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);Undo.CollapseUndoOperations(undo);
                Debug.Log($"[Dravio Art] V4 sculpted restoration: {restored}/5 island bodies, {relief} ruin strata, portal support={portalSupported}. Cloud sea and HUD unchanged.");
                return true;
            }
            catch{Undo.RevertAllDownToGroup(undo);throw;}
        }

        // V5: a full, irregular closed rock core, with the sculpted meshes as visible relief.
        // Existing gameplay cap meshes and colliders are not moved or replaced by this core.
        const string SeamMarker="TerrainBeautySeams_v5";

        static List<Vector3> CapOutlineV5(Cap cap)
        {
            var ids=new Dictionary<Vector3Int,int>();var points=new List<Vector3>();
            int Key(Vector3 p)
            {
                var k=new Vector3Int(Mathf.RoundToInt(p.x*1000),Mathf.RoundToInt(p.y*1000),Mathf.RoundToInt(p.z*1000));
                if(!ids.TryGetValue(k,out int i)){i=points.Count;ids.Add(k,i);points.Add(p);}return i;
            }
            var counts=new Dictionary<(int,int),int>();
            var edges=new Dictionary<(int,int),(int,int)>();
            void Add(int a,int b)
            {
                if(a==b)return;var k=a<b?(a,b):(b,a);
                if(counts.TryGetValue(k,out int count))counts[k]=count+1;
                else{counts[k]=1;edges[k]=(a,b);}
            }
            for(int i=0;i<cap.Triangles.Length;i+=3)
            {
                int a=Key(cap.Vertices[cap.Triangles[i]]),b=Key(cap.Vertices[cap.Triangles[i+1]]),c=Key(cap.Vertices[cap.Triangles[i+2]]);
                if(a==b || b==c || a==c)continue;
                if(Vector3.Cross(points[b]-points[a],points[c]-points[a]).y<0){int tmp=b;b=c;c=tmp;}
                Add(a,b);Add(b,c);Add(c,a);
            }
            var rim=counts.Where(k=>k.Value==1).Select(k=>edges[k.Key]).ToArray();
            if(rim.Length<3 || counts.Any(k=>k.Value>2))throw new InvalidDataException("Nonmanifold cap "+cap.Filter.name);
            var next=new Dictionary<int,int>();
            foreach(var edge in rim)
            {
                if(next.ContainsKey(edge.Item1))throw new InvalidDataException("Branched cap "+cap.Filter.name);
                next.Add(edge.Item1,edge.Item2);
            }
            var loop=new List<Vector3>();int start=rim[0].Item1,at=start;
            do
            {
                if(loop.Count>=rim.Length || !next.TryGetValue(at,out int to))throw new InvalidDataException("Open cap "+cap.Filter.name);
                loop.Add(points[at]);at=to;
            }while(at!=start);
            if(loop.Count!=rim.Length)throw new InvalidDataException("Multiple cap boundaries "+cap.Filter.name);
            return loop;
        }

        static List<Vector3> HullV5(IEnumerable<Vector3> values,float y)
        {
            var pts=values.Select(p=>new Vector2(p.x,p.z)).Distinct().OrderBy(p=>p.x).ThenBy(p=>p.y).ToArray();
            if(pts.Length<3)throw new InvalidDataException("Not enough points for Astral terrain extension");
            float Cross(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
            var h=new List<Vector2>();
            foreach(var p in pts)
            {while(h.Count>=2 && Cross(h[h.Count-2],h[h.Count-1],p)<=0)h.RemoveAt(h.Count-1);h.Add(p);}
            int lower=h.Count;
            for(int i=pts.Length-2;i>=0;i--)
            {var p=pts[i];while(h.Count>lower && Cross(h[h.Count-2],h[h.Count-1],p)<=0)h.RemoveAt(h.Count-1);h.Add(p);}
            h.RemoveAt(h.Count-1);h.Reverse(); // clockwise XZ gives +Y top normals
            return h.Select(p=>new Vector3(p.x,y,p.y)).ToList();
        }

        static Bounds FootBoundsV5(Transform portal)
        {
            var body=BoundsOf(portal.gameObject);
            var feet=new List<Vector3>();
            foreach(var f in portal.GetComponentsInChildren<MeshFilter>(true))
            {
                if(f.sharedMesh==null || !f.sharedMesh.isReadable)continue;
                foreach(var v in f.sharedMesh.vertices)
                {
                    var p=f.transform.TransformPoint(v);
                    if(p.y<=body.min.y+body.size.y*.18f)feet.Add(p);
                }
            }
            if(feet.Count==0)return body;
            var foot=new Bounds(feet[0],Vector3.zero);foreach(var p in feet)foot.Encapsulate(p);
            return foot;
        }

        // Every side ring is continuous, the top and bottom are sealed, and the cap
        // boundary is copied verbatim. Two submeshes separate top turf/stone and rock.
        static void ClosedCoreV5(Transform group,string name,List<Vector3> outline,float depth,Material capMat,Material rock)
        {
            if(outline.Count<3 || depth<=.1f)throw new InvalidDataException("Invalid closed island "+name);
            var dense=new List<Vector3>();
            for(int i=0;i<outline.Count;i++)
            {
                var a=outline[i];var b=outline[(i+1)%outline.Count];
                int n=Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(a,b)/1.1f),2,8);
                for(int j=0;j<n;j++)dense.Add(Vector3.Lerp(a,b,j/(float)n));
            }
            // For the authored radial cap outlines the centroid is inside the polygon.
            var center=outline.Aggregate(Vector3.zero,(sum,p)=>sum+p)/outline.Count;
            var v=new List<Vector3>();var uv=new List<Vector2>();var side=new List<int>();var top=new List<int>();
            float[] level={0,.055f,.19f,.23f,.40f,.46f,.64f,.71f,.86f,1};
            float[] radius={1,1.015f,.96f,.98f,.86f,.89f,.72f,.70f,.51f,.30f};
            float[] arc=new float[dense.Count+1];
            for(int i=0;i<dense.Count;i++)arc[i+1]=arc[i]+Vector3.Distance(dense[i],dense[(i+1)%dense.Count]);
            int stride=dense.Count+1;
            Vector3 Ring(int i,int row)
            {
                var p=dense[i%dense.Count];
                if(row==0)return p;
                float t=level[row];
                float ripple=(Mathf.PerlinNoise(p.x*.34f+row*.27f,p.z*.34f+14)-.5f)*.13f*Mathf.Sin(t*Mathf.PI);
                float k=radius[row]+ripple;
                float lift=(Mathf.PerlinNoise(p.x*.23f,p.z*.23f+row*.4f)-.5f)*depth*.08f*Mathf.Sin(t*Mathf.PI);
                return new Vector3(center.x+(p.x-center.x)*k,p.y-depth*t+lift,center.z+(p.z-center.z)*k);
            }
            for(int row=0;row<level.Length;row++)for(int i=0;i<stride;i++)
            {
                var p=Ring(i,row);v.Add(group.InverseTransformPoint(p));uv.Add(new Vector2(arc[i]/3.4f,level[row]*depth/3.4f));
                if(row>0 && i<stride-1)
                {
                    int a=(row-1)*stride+i,b=a+1,c=row*stride+i,d=c+1;
                    side.AddRange(new[]{a,c,d,a,d,b});
                }
            }
            // Duplicate cap vertices for a clean normal break. Geometric positions match the side rings.
            int topStart=v.Count;
            for(int i=0;i<dense.Count;i++)
            {var p=Ring(i,0);v.Add(group.InverseTransformPoint(p));uv.Add(new Vector2(p.x/5.8f,p.z/5.8f));}
            int topCenter=v.Count;v.Add(group.InverseTransformPoint(center));uv.Add(new Vector2(center.x/5.8f,center.z/5.8f));
            int botStart=v.Count;
            for(int i=0;i<dense.Count;i++)
            {var p=Ring(i,level.Length-1);v.Add(group.InverseTransformPoint(p));uv.Add(new Vector2(p.x/3.4f,p.z/3.4f));}
            int botCenter=v.Count;v.Add(group.InverseTransformPoint(center-Vector3.up*depth));uv.Add(new Vector2(center.x/3.4f,center.z/3.4f));
            for(int i=0;i<dense.Count;i++)
            {
                int j=(i+1)%dense.Count;
                top.AddRange(new[]{topCenter,topStart+i,topStart+j});
                side.AddRange(new[]{botCenter,botStart+j,botStart+i});
            }
            var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.subMeshCount=2;
            mesh.SetTriangles(top,0);mesh.SetTriangles(side,1);mesh.RecalculateNormals();mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+name+".asset"));
            var obj=Group(group,name);obj.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterials=new[]{capMat,rock};renderer.receiveShadows=true;
        }

        static void TextureRockSidesV5(Cap cap,Material rock)
        {
            var old=cap.Filter.sharedMesh;if(old.subMeshCount<2)return;
            var indices=old.GetTriangles(1);if(indices.Length==0)return;
            var mats=cap.Renderer.sharedMaterials;if(mats.Length<2)return;
            var copy=Object.Instantiate(old);copy.name=old.name+"_RockUVV5";
            var uv=old.uv;if(uv.Length!=old.vertexCount)uv=new Vector2[old.vertexCount];
            var top=new HashSet<int>(old.GetTriangles(0));
            // Never overwrite UVs used by the gameplay cap or water submesh.
            foreach(int i in indices)if(!top.Contains(i))
            {var p=cap.Vertices[i];uv[i]=new Vector2((p.x+p.z)/5f,p.y/3.5f);}
            copy.uv=uv;AssetDatabase.CreateAsset(copy,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+copy.name+".asset"));
            Undo.RecordObject(cap.Filter,"V5 rock side UV");cap.Filter.sharedMesh=copy;
            mats[1]=rock;AssignV4(cap.Renderer,mats);
        }

        static int FallsV5(Transform zone,Transform group,Material water)
        {
            var oldV3=zone.Find(ArtMarker);int count=0;
            var originals=zone.GetComponentsInChildren<MeshRenderer>(true).Where(r=>
                r.enabled && (r.name.EndsWith("Waterfall_PROXY",StringComparison.Ordinal) ||
                (r.name.StartsWith("Cascade_",StringComparison.Ordinal) && r.name.EndsWith("_PROXY",StringComparison.Ordinal)))).ToArray();
            foreach(var r in originals)
            {
                var b=r.bounds;if(b.size.y<.35f)continue;
                var axis=b.size.x>=b.size.z?Vector3.right:Vector3.forward;
                var across=Vector3.Cross(Vector3.up,axis);
                float width=Mathf.Max(b.size.x,b.size.z)*1.10f;
                var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
                const int rows=14,cols=6;
                for(int row=0;row<=rows;row++)
                {
                    float f=row/(float)rows;
                    var center=new Vector3(b.center.x,Mathf.Lerp(b.max.y,b.min.y,f),b.center.z)+across*(.035f+Mathf.Sin(f*Mathf.PI)*.09f);
                    float w=width*Mathf.Lerp(.9f,1.08f,f)*(1+.035f*Mathf.Sin(f*12));
                    for(int col=0;col<=cols;col++)
                    {
                        float u=col/(float)cols;
                        var p=center+axis*((u-.5f)*w)+across*(.045f*Mathf.Sin(u*16+f*7));
                        v.Add(group.InverseTransformPoint(p));uv.Add(new Vector2(u,1-f));
                        if(row>0 && col>0)
                        {
                            int d=row*(cols+1)+col,c=d-1,a=c-(cols+1),bb=d-(cols+1);
                            tri.AddRange(new[]{a,c,bb,bb,c,d});
                        }
                    }
                }
                var rr=SaveVisualMesh(group,"V5_Fall_"+r.name,v,uv,tri,water);
                rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;rr.receiveShadows=false;
                HideArt(r);
                if(oldV3!=null)
                {
                    var backing=oldV3.Find("V3_Curtain_"+r.name);
                    if(backing!=null)foreach(var x in backing.GetComponentsInChildren<Renderer>(true))HideArt(x);
                }
                count++;
            }
            return count;
        }

        static bool ApplyArtV5(Scene scene)
        {
            if(!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)return false;
            Transform Root(string n)=>scene.GetRootGameObjects().FirstOrDefault(g=>g.name==n)?.transform;
            var meadow=Root("03_Zone1_OriginMeadow");var ocean=Root("04_Zone2_AquaticAbyss");var sky=Root("05_Zone3_SkyAstral");var ruins=Root("06_Zone4_RuinedPlateau");
            if(meadow==null || ocean==null || sky==null || ruins==null ||
               meadow.Find(SculptedMarker)==null || meadow.Find(SeamMarker)!=null)return false;
            var shader=Shader.Find("Dravio/Diorama/SG_Dravio_StylizedSurface");
            var flow=Shader.Find("Dravio/Diorama/SG_Dravio_WaterfallAndWind");
            var warmTex=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/T_WeatheredCliff_v3.png");
            var slateTex=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/T_RuinStone_v3.png");
            var grass=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_V4_CozyGrass.mat");
            var ruinCap=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_V4_RuinCap.mat");
            if(shader==null || flow==null || warmTex==null || slateTex==null || grass==null || ruinCap==null)return false;
            var skyV3=sky.Find(ArtMarker);var ruinV3=ruins.Find(ArtMarker);var skyV4=sky.Find(SculptedMarker);
            var skyOld=sky.Find(Marker);var ruinOld=ruins.Find(Marker);
            if(skyV3==null || ruinV3==null || skyV4==null || skyOld==null || ruinOld==null)return false;
            var floating=new[]{"Windmill_Island","Twin_Island_Left","Twin_Island_Right","Astral_Island"}.Select(n=>new Cap(sky.Find(n))).ToArray();
            var ruin=new Cap(ruins.Find("Ruined_Plateau"));
            var caps=floating.Concat(new[]{ruin}).ToArray();
            // Preflight exact cap topology before touching scene objects.
            var outlines=caps.Select(CapOutlineV5).ToArray();
            var portal=sky.Find("LM_AstralPortal");
            if(portal==null || BoundsOf(portal.gameObject).size.y<.1f)return false;
            var portalFoot=FootBoundsV5(portal);
            // Grow only the visual landform to the footprint, including a margin around the stone base.
            var astral=outlines[3];
            float y=astral.Average(p=>p.y),margin=.65f;
            var extension=new List<Vector3>(astral);
            float minX=portalFoot.min.x-margin,maxX=portalFoot.max.x+margin,minZ=portalFoot.min.z-margin,maxZ=portalFoot.max.z+margin;
            extension.AddRange(new[]{new Vector3(minX,y,minZ),new Vector3(maxX,y,minZ),new Vector3(maxX,y,maxZ),new Vector3(minX,y,maxZ)});
            outlines[3]=HullV5(extension,y);
            var warm=MaterialFor("V5_ContinuousRock",shader,warmTex,Hex("#DDD2BA"),Hex("#788A51"),.07f);
            var slate=MaterialFor("V5_ContinuousSlate",shader,slateTex,Hex("#A5AEA8"),Hex("#3F5249"),.08f);
            SetV4(warm,"_GroundDetail",.13f);SetV4(slate,"_GroundDetail",.15f);
            string waterPath=Folder+"/M_V5_Waterfall.mat";
            var water=AssetDatabase.LoadAssetAtPath<Material>(waterPath);
            if(water==null){water=new Material(flow);AssetDatabase.CreateAsset(water,waterPath);}
            water.SetColor("_BaseColor",new Color(.32f,.69f,.73f,.84f));water.SetFloat("_Ribbon",0);water.SetFloat("_Speed",.95f);EditorUtility.SetDirty(water);
            var used=new HashSet<Transform>();int restored=0;
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Final Art Pass v5");
            try
            {
                var mg=Group(meadow,SeamMarker);var og=Group(ocean,SeamMarker);var sg=Group(sky,SeamMarker);var rg=Group(ruins,SeamMarker);
                for(int i=0;i<caps.Length;i++)
                {
                    var cap=caps[i];var rim=outlines[i];bool isRuin=i==4;bool isAstral=i==3;
                    var parent=isRuin?rg:sg;var old=isRuin?ruinOld:skyOld;var v3=isRuin?ruinV3:skyV3;
                    var originalOutline=CapOutlineV5(cap);
                    var originalBounds=new Bounds(originalOutline[0],Vector3.zero);foreach(var p in originalOutline)originalBounds.Encapsulate(p);
                    var coreBounds=new Bounds(rim[0],Vector3.zero);foreach(var p in rim)coreBounds.Encapsulate(p);
                    var candidates=old.Cast<Transform>().Where(t=>t.name.StartsWith(Models[0],StringComparison.Ordinal) && !used.Contains(t) &&
                        t.GetComponentsInChildren<MeshRenderer>(true).Length>0).ToArray();
                    var sculpt=candidates.OrderBy(t=>{
                        var b=BoundsOf(t.gameObject);
                        return Vector2.Distance(new Vector2(b.center.x,b.center.z),new Vector2(originalBounds.center.x,originalBounds.center.z));
                    }).FirstOrDefault();
                    if(sculpt!=null)
                    {
                        var b=BoundsOf(sculpt.gameObject);
                        if(Vector2.Distance(new Vector2(b.center.x,b.center.z),new Vector2(originalBounds.center.x,originalBounds.center.z))>Mathf.Max(originalBounds.extents.x,originalBounds.extents.z)*1.5f)sculpt=null;
                    }
                    var oldShell=v3.Find("V3_Shell_"+cap.Filter.name)?.GetComponent<MeshRenderer>();
                    float depth=sculpt!=null?BoundsOf(sculpt.gameObject).size.y:Mathf.Max(2,originalBounds.max.y-cap.Vertices.Min(p=>p.y));
                    // Make a full-width layered core; it must remain wide enough to cover holes in the imported mesh.
                    // Keep the upper skin 8 mm below the existing cap to avoid coplanar z-fighting.
                    ClosedCoreV5(parent,"V5_Closed_"+cap.Filter.name,rim.Select(p=>p-Vector3.up*.008f).ToList(),
                        Mathf.Max(2f,depth*1.02f),isRuin?ruinCap:grass,isRuin?slate:warm);
                    if(oldShell!=null)HideArt(oldShell);
                    if(sculpt!=null)
                    {
                        used.Add(sculpt);
                        if(isAstral)
                        {
                            // Refit the visible sculpted rock to the expanded footprint. Keep height unchanged.
                            var b=BoundsOf(sculpt.gameObject);Undo.RecordObject(sculpt,"Integrate Astral rock extension");
                            sculpt.localScale=Vector3.Scale(sculpt.localScale,new Vector3(coreBounds.size.x*.99f/Mathf.Max(.001f,b.size.x),1,
                                coreBounds.size.z*.99f/Mathf.Max(.001f,b.size.z)));
                            b=BoundsOf(sculpt.gameObject);
                            sculpt.position+=new Vector3(coreBounds.center.x-b.center.x,y-.035f-b.max.y,coreBounds.center.z-b.center.z);
                            if(PrefabUtility.IsPartOfPrefabInstance(sculpt))PrefabUtility.RecordPrefabInstancePropertyModifications(sculpt);
                        }
                        foreach(var rr in sculpt.GetComponentsInChildren<MeshRenderer>(true))ShowV4(rr);
                        restored++;
                    }
                }
                // Retire the separate V4 slab and buttresses; the expanded continuous island now supports the gate.
                foreach(Transform t in skyV4)
                    if(t.name=="V4_AstralRockShelf" || t.name.StartsWith(Models[1],StringComparison.Ordinal))
                        foreach(var rr in t.GetComponentsInChildren<Renderer>(true))HideArt(rr);
                var oldPortal=sky.Find("AstralPlacement_v3");
                if(oldPortal!=null)foreach(var rr in oldPortal.GetComponentsInChildren<Renderer>(true))HideArt(rr);
                // Seat the existing portal directly on the new visual top, preserving its XZ and scale.
                var portalBody=BoundsOf(portal.gameObject);
                Undo.RecordObject(portal,"Ground portal on integrated terrain");
                portal.position+=Vector3.up*(y+.025f-portalBody.min.y);
                if(PrefabUtility.IsPartOfPrefabInstance(portal))PrefabUtility.RecordPrefabInstancePropertyModifications(portal);

                // The visible beige bedrock is an older terrain layer, not the sculpted cliff material.
                TextureRockSidesV5(new Cap(meadow.Find("Main_Plateau")),warm);
                foreach(var n in new[]{"Coastal_Terrace","Reef_Terrace","Crystal_Abyss"})
                    TextureRockSidesV5(new Cap(ocean.Find(n)),warm);
                foreach(var r in ocean.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled && r.name=="TerraceBedrock").ToArray())
                {
                    var f=r.GetComponent<MeshFilter>();if(f==null || f.sharedMesh==null || !f.sharedMesh.isReadable)continue;
                    var mesh=Object.Instantiate(f.sharedMesh);mesh.name=f.sharedMesh.name+"_BedrockV5";
                    mesh.uv=mesh.vertices.Select(p=>{var w=f.transform.TransformPoint(p);return new Vector2((w.x+w.z)/6f,w.y/4f);}).ToArray();
                    AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+mesh.name+".asset"));
                    Undo.RecordObject(f,"Texture old bedrock");f.sharedMesh=mesh;AssignV4(r,Enumerable.Repeat(warm,r.sharedMaterials.Length).ToArray());
                }

                int falls=FallsV5(meadow,mg,water)+FallsV5(ocean,og,water)+FallsV5(sky,sg,water);
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);Undo.CollapseUndoOperations(undo);
                Debug.Log($"[Dravio Art] V5: 5 continuous sealed island cores, {restored}/5 sculpted bodies, integrated Astral terrain, {falls} waterfall curtains. No plot or collider changes.");
                return true;
            }
            catch{Undo.RevertAllDownToGroup(undo);throw;}
        }

        // V6: keep one exact visible terrain skin, with an auditable closed core.
        // The V5 core is retained and refined rather than layering yet another body over it.
        const string VerifiedMarker="TerrainBeautyVerified_v6";
        static Vector3Int WeldKeyV6(Vector3 p)=>new Vector3Int(Mathf.RoundToInt(p.x*1000f),
            Mathf.RoundToInt(p.y*1000f),Mathf.RoundToInt(p.z*1000f));

        // Weld positions for the audit only: texture seams and separate cap normals remain intact.
        // Each undirected edge of an orientable closed mesh must occur exactly twice, in opposite directions.
        static string AuditCoreV6(Mesh mesh)
        {
            if(mesh==null || mesh.subMeshCount!=2)return "Expected a two-submesh island core";
            var vertices=mesh.vertices;var ids=new Dictionary<Vector3Int,int>();var vertexIds=new int[vertices.Length];
            for(int i=0;i<vertices.Length;i++)
            {
                var p=vertices[i];
                if(float.IsNaN(p.x)||float.IsNaN(p.y)||float.IsNaN(p.z)||float.IsInfinity(p.x)||float.IsInfinity(p.y)||float.IsInfinity(p.z))
                    return "Non-finite vertex";
                var k=WeldKeyV6(p);
                if(!ids.TryGetValue(k,out int id)){id=ids.Count;ids.Add(k,id);}vertexIds[i]=id;
            }
            var edges=new Dictionary<(int,int),(int count,int direction)>();
            void Add(int a,int b)
            {
                var k=a<b?(a,b):(b,a);int direction=a<b?1:-1;
                edges.TryGetValue(k,out var value);edges[k]=(value.count+1,value.direction+direction);
            }
            double volume6=0;int faces=0;
            Vector3 origin=mesh.bounds.center;
            for(int sub=0;sub<2;sub++)
            {
                var tris=mesh.GetTriangles(sub);
                if(tris.Length==0 || tris.Length%3!=0)return "Missing or incomplete submesh "+sub;
                for(int i=0;i<tris.Length;i+=3)
                {
                    int x=tris[i],y=tris[i+1],z=tris[i+2];
                    int a=vertexIds[x],b=vertexIds[y],c=vertexIds[z];
                    Vector3 p=vertices[x],q=vertices[y],w=vertices[z];
                    if(a==b || b==c || c==a || Vector3.Cross(q-p,w-p).sqrMagnitude<1e-12f)
                        return "Degenerate triangle in submesh "+sub;
                    Add(a,b);Add(b,c);Add(c,a);
                    volume6+=Vector3.Dot(p-origin,Vector3.Cross(q-origin,w-origin));faces++;
                }
            }
            int open=edges.Values.Count(v=>v.count==1),nonmanifold=edges.Values.Count(v=>v.count>2);
            int winding=edges.Values.Count(v=>v.count==2 && v.direction!=0);
            if(open!=0 || nonmanifold!=0 || winding!=0)
                return $"Open edges={open}, nonmanifold={nonmanifold}, inconsistent winding={winding}";
            if(volume6<=.001)return "Zero/negative signed volume (check outward normals)";
            return null;
        }

        // Only for the five authored flat island caps. All XZ sampling is performed in world space.
        static bool CoveredV6(Mesh mesh,Transform transform,Vector3 point,float level)
        {
            var vertices=mesh.vertices;var tris=mesh.GetTriangles(0);
            const float tolerance=.0002f;
            for(int i=0;i<tris.Length;i+=3)
            {
                var a=transform.TransformPoint(vertices[tris[i]]);
                var b=transform.TransformPoint(vertices[tris[i+1]]);
                var c=transform.TransformPoint(vertices[tris[i+2]]);
                float d=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);
                if(Mathf.Abs(d)<1e-9f)continue;
                float u=((b.z-c.z)*(point.x-c.x)+(c.x-b.x)*(point.z-c.z))/d;
                float v=((c.z-a.z)*(point.x-c.x)+(a.x-c.x)*(point.z-c.z))/d;
                if(u>=-tolerance && v>=-tolerance && u+v<=1+tolerance &&
                   Mathf.Abs(u*a.y+v*b.y+(1-u-v)*c.y-level)<.015f)return true;
            }
            return false;
        }

        // Bring the V5 top ring and its matching side-ring vertices onto the authored level.
        // The full visual core now owns the top as well as the body; no coplanar duplicate cap.
        static Mesh PrepareCoreV6(Cap cap,MeshFilter filter,float tile)
        {
            var old=filter.sharedMesh;
            if(old==null || old.subMeshCount!=2)throw new InvalidDataException("Missing V5 core: "+cap.Filter.name);
            var outline=CapOutlineV5(cap);
            float level=outline.Average(p=>p.y);
            if(outline.Any(p=>Mathf.Abs(p.y-level)>.005f))throw new InvalidDataException("Expected flat island cap: "+cap.Filter.name);
            var mesh=Object.Instantiate(old);
            try
            {
                mesh.name="V6_Verified_"+cap.Filter.name;
                var vertices=mesh.vertices;var uv=mesh.uv;
                if(uv.Length!=vertices.Length)uv=new Vector2[vertices.Length];
                var top=new HashSet<int>(mesh.GetTriangles(0));
                var topKeys=new HashSet<Vector3Int>(top.Select(i=>WeldKeyV6(vertices[i])));
                // Capture keys before modifying positions so both copies of every seam vertex move together.
                var keys=vertices.Select(WeldKeyV6).ToArray();
                for(int i=0;i<vertices.Length;i++)
                {
                    if(!topKeys.Contains(keys[i]))continue;
                    var p=filter.transform.TransformPoint(vertices[i]);p.y=level;
                    vertices[i]=filter.transform.InverseTransformPoint(p);
                    if(top.Contains(i))uv[i]=new Vector2(p.x/tile,p.z/tile);
                }
                mesh.vertices=vertices;mesh.uv=uv;mesh.RecalculateNormals();mesh.RecalculateBounds();
                // Smooth normals only across duplicated side UV seam vertices. Top normals stay separate.
                var normals=mesh.normals;
                var side=new HashSet<int>(mesh.GetTriangles(1));
                var groups=side.GroupBy(i=>WeldKeyV6(vertices[i]));
                foreach(var group in groups)
                {
                    var indices=group.ToArray();
                    if(indices.Length<2)continue;
                    // Do not average the bottom cap with the wall: keep the authored hard break.
                    var a=indices.Where(i=>Mathf.Abs(normals[i].y)<.85f).ToArray();
                    if(a.Length<2)continue;
                    var normal=a.Aggregate(Vector3.zero,(sum,i)=>sum+normals[i]).normalized;
                    if(normal.sqrMagnitude>.001f)foreach(int i in a)normals[i]=normal;
                }
                mesh.normals=normals;
                string error=AuditCoreV6(mesh);
                if(error!=null)throw new InvalidDataException(cap.Filter.name+": "+error);
                // Verify every original cap vertex and triangle centroid lies on the replacement.
                // This also checks the expanded Astral core covers the entire original island.
                for(int i=0;i<cap.Triangles.Length;i+=3)
                {
                    var a=cap.Vertices[cap.Triangles[i]];
                    var b=cap.Vertices[cap.Triangles[i+1]];
                    var c=cap.Vertices[cap.Triangles[i+2]];
                    foreach(var p in new[]{a,b,c,(a+b+c)/3f})
                        if(!CoveredV6(mesh,filter.transform,p,level))
                            throw new InvalidDataException("Replacement does not cover original cap: "+cap.Filter.name);
                }
                return mesh;
            }
            catch{Object.DestroyImmediate(mesh);throw;}
        }

        static bool ApplyArtV6(Scene scene)
        {
            if(!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)return false;
            Transform Root(string n)=>scene.GetRootGameObjects().FirstOrDefault(g=>g.name==n)?.transform;
            var meadow=Root("03_Zone1_OriginMeadow");var sky=Root("05_Zone3_SkyAstral");var ruins=Root("06_Zone4_RuinedPlateau");
            if(meadow==null || sky==null || ruins==null || meadow.Find(SeamMarker)==null || meadow.Find(VerifiedMarker)!=null)return false;
            var skyV5=sky.Find(SeamMarker);var ruinV5=ruins.Find(SeamMarker);
            if(skyV5==null || ruinV5==null)return false;
            var caps=new[]{"Windmill_Island","Twin_Island_Left","Twin_Island_Right","Astral_Island"}
                .Select(n=>new Cap(sky.Find(n))).Concat(new[]{new Cap(ruins.Find("Ruined_Plateau"))}).ToArray();
            var filters=caps.Select((c,i)=>(i==4?ruinV5:skyV5).Find("V5_Closed_"+c.Filter.name)?.GetComponent<MeshFilter>()).ToArray();
            if(filters.Any(f=>f==null || f.sharedMesh==null || f.GetComponent<MeshRenderer>()==null))
            {Debug.LogWarning("[Dravio Art v6] A V5 core is missing; kept current scene unchanged.");return false;}
            var portal=sky.Find("LM_AstralPortal");
            if(portal==null)return false;
            var prepared=new List<Mesh>();bool committed=false;
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Final Art Pass v6: verified terrain");
            try
            {
                // Preflight all five replacements before touching the scene.
                for(int i=0;i<caps.Length;i++)prepared.Add(PrepareCoreV6(caps[i],filters[i],i==4?9f:5.8f));
                var foot=FootBoundsV5(portal);float level=CapOutlineV5(caps[3]).Average(p=>p.y);
                for(int x=0;x<3;x++)for(int z=0;z<3;z++)
                {
                    var p=new Vector3(Mathf.Lerp(foot.min.x,foot.max.x,x*.5f),level,Mathf.Lerp(foot.min.z,foot.max.z,z*.5f));
                    if(!CoveredV6(prepared[3],filters[3].transform,p,level))
                        throw new InvalidDataException("Astral core does not fully support the portal footprint");
                }
                for(int i=0;i<caps.Length;i++)
                {
                    var mesh=prepared[i];
                    AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+mesh.name+".asset"));
                    Undo.RecordObject(filters[i],"Verified closed island");filters[i].sharedMesh=mesh;
                    var rr=filters[i].GetComponent<MeshRenderer>();
                    var mats=rr.sharedMaterials;
                    // Match the exact approved V4 top material rather than introducing another palette.
                    if(mats.Length==2 && caps[i].Renderer.sharedMaterials.Length>0)
                    {mats[0]=caps[i].Renderer.sharedMaterials[0];AssignV4(rr,mats);}
                    ShowV4(rr);
                    // Only the renderer is disabled. The original mesh/collider and gameplay anchors remain untouched.
                    HideArt(caps[i].Renderer);
                }
                var body=BoundsOf(portal.gameObject);
                Undo.RecordObject(portal,"Seat portal on verified terrain");
                portal.position+=Vector3.up*(level+.005f-body.min.y);
                if(PrefabUtility.IsPartOfPrefabInstance(portal))PrefabUtility.RecordPrefabInstancePropertyModifications(portal);
                Group(meadow,VerifiedMarker);Group(sky,VerifiedMarker);Group(ruins,VerifiedMarker);
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);Undo.CollapseUndoOperations(undo);
                committed=true;
                Debug.Log("[Dravio Art v6] 5/5 closed cores verified: zero open/nonmanifold edges, consistent outward winding, original caps covered, 9/9 Astral foot samples covered. Duplicate visual caps retired.");
                return true;
            }
            catch
            {
                Undo.RevertAllDownToGroup(undo);
                throw;
            }
            finally
            {
                // Never destroy an already persistent mesh; Undo restores the scene references on failure.
                if(!committed)foreach(var mesh in prepared)
                    if(mesh!=null && !AssetDatabase.Contains(mesh))Object.DestroyImmediate(mesh);
            }
        }

        [MenuItem("Dravio/Công cụ/Worlds/Validate Terrain Geometry")]
        static void ValidateTerrainGeometryV6()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var scene=SceneManager.GetActiveScene();
            Transform Root(string n)=>scene.GetRootGameObjects().FirstOrDefault(g=>g.name==n)?.transform;
            var sky=Root("05_Zone3_SkyAstral");var ruins=Root("06_Zone4_RuinedPlateau");
            var groups=new[]{sky?.Find(SeamMarker),ruins?.Find(SeamMarker)};
            int total=0,passed=0;
            foreach(var group in groups)
            {
                if(group==null)continue;
                foreach(Transform child in group)
                {
                    if(!child.name.StartsWith("V5_Closed_",StringComparison.Ordinal))continue;
                    total++;var f=child.GetComponent<MeshFilter>();
                    string error=AuditCoreV6(f!=null?f.sharedMesh:null);
                    if(error==null)passed++;
                    else Debug.LogWarning("[Dravio Art audit] "+child.name+": "+error,child);
                }
            }
            if(total==5 && passed==5)Debug.Log("[Dravio Art audit] 5/5 generated island cores are geometrically closed with consistent orientation. Visual inspection is still required.");
            else Debug.LogWarning($"[Dravio Art audit] {passed}/{total} generated cores passed (expected 5). Open Game to apply the latest migration.");
        }

        // V7 replaces the cone-like exterior of the verified V6 core, not its footprint.
        // The original low-poly sculpted island contains open/nonmanifold surfaces; do not
        // use it as a second overlapping skin. A single closed, faceted rock body owns the silhouette.
        const string FacetedMarker="TerrainBeautyFaceted_v7";

        static Texture2D RockReliefTextureV7(bool ruin)
        {
            const int n=512,nx=5,ny=4;
            var tex=new Texture2D(n,n,TextureFormat.RGB24,false);
            var pixels=new Color32[n*n];
            float Hash(int x,int y,int seed)
            {
                x=(x%nx+nx)%nx;y=(y%ny+ny)%ny;
                unchecked
                {
                    uint h=(uint)(x*374761393+y*668265263+seed*1442695041);
                    h=(h^(h>>13))*1274126177u;return (h^(h>>16))/4294967295f;
                }
            }
            Color deep=Hex(ruin?"#303C40":"#594B3B"),mid=Hex(ruin?"#526261":"#927A58");
            Color light=Hex(ruin?"#85918B":"#C0A884"),moss=Hex(ruin?"#405B49":"#647C40");
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float u=x/(float)n,v=y/(float)n;
                float px=u*nx+.42f*(TileNoise(u,v,5,13)-.5f);
                float py=v*ny+.34f*(TileNoise(u,v,5,47)-.5f);
                int ix=Mathf.FloorToInt(px),iy=Mathf.FloorToInt(py);
                float first=99,second=99,shade=.5f;
                for(int dx=-2;dx<=2;dx++)for(int dy=-2;dy<=2;dy++)
                {
                    int cx=ix+dx,cy=iy+dy;
                    float ax=px-(cx+.18f+.64f*Hash(cx,cy,1));
                    float ay=py-(cy+.16f+.68f*Hash(cx,cy,2));
                    float d=ax*ax+ay*ay;
                    if(d<first){second=first;first=d;shade=Hash(cx,cy,3);}
                    else if(d<second)second=d;
                }
                float seam=Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Sqrt(second)-Mathf.Sqrt(first))/.10f));
                float grain=TileNoise(u,v,23,91),broad=TileNoise(u,v,7,27);
                float strata=.5f+.5f*Mathf.Sin((v*4+.25f*(TileNoise(u,v,4,19)-.5f))*2*Mathf.PI);
                Color c=Color.Lerp(deep,mid,.58f+.38f*shade);
                c=Color.Lerp(c,light,Mathf.Clamp01(.25f*grain+.27f*strata+.12f*broad));
                c=Color.Lerp(deep,c,.46f+.54f*seam);
                float growth=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.52f,.79f,TileNoise(u,v,4,62)+.09f*grain));
                c=Color.Lerp(c,moss,growth*(ruin?.66f:.57f));
                pixels[y*n+x]=c;
            }
            tex.SetPixels32(pixels);tex.Apply();
            return SaveArtTexture(ruin?"T_RockRelief_Slate_v7":"T_RockRelief_Warm_v7",tex,4);
        }

        static Mesh FacetedCoreV7(MeshFilter filter,Cap cap,bool ruin,int seed)
        {
            var old=filter.sharedMesh;
            if(old==null || old.subMeshCount!=2)throw new InvalidDataException("Missing verified core: "+cap.Filter.name);
            var oldTop=old.GetTriangles(0);int n=oldTop.Length/3;
            // V5/V6 layout is ten side rings, duplicated top and bottom rim, and their centers.
            int stride=n+1;
            if(n<16 || old.vertexCount!=12*stride)throw new InvalidDataException("Unexpected V6 layout: "+cap.Filter.name);
            var source=old.vertices;var sourceUV=old.uv;
            if(sourceUV.Length!=source.Length)throw new InvalidDataException("Missing V6 UVs");
            var outline=Enumerable.Range(0,n).Select(i=>filter.transform.TransformPoint(source[i])).ToArray();
            var center=outline.Aggregate(Vector3.zero,(sum,p)=>sum+p)/n;
            var bounds=new Bounds(outline[0],Vector3.zero);foreach(var p in outline)bounds.Encapsulate(p);
            if(outline.Any(p=>Mathf.Abs(p.y-center.y)>.005f))throw new InvalidDataException("Nonflat verified top");
            // Sky islands are broken shelves, not symmetric cones. Ruins have a broad deep base.
            float depth=ruin?Mathf.Clamp(Mathf.Min(bounds.size.x,bounds.size.z)*.37f,6.3f,8.1f):
                Mathf.Clamp(Mathf.Min(bounds.size.x,bounds.size.z)*.71f,6.0f,9.1f);
            float[] levels={0,.065f,.19f,.28f,.40f,.51f,.65f,.75f,.88f,1};
            float[] widths=ruin?new[]{1f,1.015f,.97f,.99f,.86f,.90f,.78f,.81f,.65f,.47f}:
                new[]{1f,1.015f,.95f,.98f,.83f,.87f,.71f,.75f,.56f,.39f};
            float[] shades={1f,.93f,.78f,.94f,.75f,.92f,.78f,.89f,.79f,.68f};
            float[] arc=new float[n+1];
            for(int i=0;i<n;i++)arc[i+1]=arc[i]+Vector3.Distance(outline[i],outline[(i+1)%n]);
            var ring=new Vector3[levels.Length,n];var tones=new Color[levels.Length,n];
            for(int row=0;row<levels.Length;row++)for(int i=0;i<n;i++)
            {
                var p=outline[i];float f=levels[row];
                var d=p-center;
                float angle=Mathf.Atan2(d.z,d.x);
                float sector=Mathf.Sin(angle*5+seed*.81f)*.085f+
                    Mathf.Cos(angle*9+seed*1.29f)*.055f+Mathf.Sin(angle*13+seed*.37f)*.028f;
                float rough=(Mathf.PerlinNoise(p.x*.52f+row*.67f,p.z*.52f+seed*2.3f)-.5f)*.085f;
                float k=Mathf.Clamp(widths[row]+(sector+rough)*Mathf.Sin(f*Mathf.PI),.28f,1.025f);
                float relief=(Mathf.Sin(angle*4+row*.55f+seed)+.6f*Mathf.Cos(angle*7-row*.79f))*.019f*depth*Mathf.Sin(f*Mathf.PI);
                var drift=new Vector3(Mathf.Sin(seed*1.7f)*.52f,0,Mathf.Cos(seed*1.7f)*.43f)*f*f;
                ring[row,i]=row==0?p:new Vector3(center.x+d.x*k,center.y-depth*f+relief,center.z+d.z*k)+drift;
                float brightness=Mathf.Clamp01(shades[row]+sector*.36f+rough*.28f);
                tones[row,i]=new Color(brightness,brightness,brightness,1);
            }
            var v=new List<Vector3>();var uv=new List<Vector2>();var colors=new List<Color>();
            var top=new List<int>();var rock=new List<int>();
            int Vertex(Vector3 p,Vector2 t,Color color)
            {
                int index=v.Count;v.Add(filter.transform.InverseTransformPoint(p));uv.Add(t);colors.Add(color);return index;
            }
            // Copy exactly the approved V6 cap triangles/UVs, preserving the Astral extension.
            var map=new Dictionary<int,int>();
            foreach(int i in oldTop)
            {
                if(!map.TryGetValue(i,out int index))
                {
                    index=Vertex(filter.transform.TransformPoint(source[i]),sourceUV[i],Color.white);map.Add(i,index);
                }
                top.Add(index);
            }
            // Quads share positions but not normals with their neighbors, giving the rock
            // crisp natural strata and planes instead of a smooth muddy cone.
            for(int row=0;row<levels.Length-1;row++)for(int i=0;i<n;i++)
            {
                int j=(i+1)%n;
                float u0=arc[i]/5.2f,u1=arc[i+1]/5.2f;
                float v0=levels[row]*depth/4.6f,v1=levels[row+1]*depth/4.6f;
                int a=Vertex(ring[row,i],new Vector2(u0,v0),tones[row,i]);
                int b=Vertex(ring[row,j],new Vector2(u1,v0),tones[row,j]);
                int c=Vertex(ring[row+1,i],new Vector2(u0,v1),tones[row+1,i]);
                int d=Vertex(ring[row+1,j],new Vector2(u1,v1),tones[row+1,j]);
                rock.AddRange(new[]{a,c,d,a,d,b});
            }
            int last=levels.Length-1;
            var bottom=Enumerable.Range(0,n).Select(i=>ring[last,i]).Aggregate(Vector3.zero,(sum,p)=>sum+p)/n;
            int bCenter=Vertex(bottom,new Vector2(bottom.x/5.2f,bottom.z/5.2f),new Color(.64f,.64f,.64f,1));
            var bottomRim=new int[n];
            for(int i=0;i<n;i++)
            {
                var p=ring[last,i];bottomRim[i]=Vertex(p,new Vector2(p.x/5.2f,p.z/5.2f),tones[last,i]);
            }
            for(int i=0;i<n;i++)rock.AddRange(new[]{bCenter,bottomRim[(i+1)%n],bottomRim[i]});
            var mesh=new Mesh{name="V7_Faceted_"+cap.Filter.name};
            try
            {
                if(v.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetColors(colors);
                mesh.subMeshCount=2;mesh.SetTriangles(top,0);mesh.SetTriangles(rock,1);
                mesh.RecalculateNormals();mesh.RecalculateBounds();
                string error=AuditCoreV6(mesh);
                if(error!=null)throw new InvalidDataException(cap.Filter.name+": "+error);
                // The old gameplay geometry must still be covered at its original height.
                for(int i=0;i<cap.Triangles.Length;i+=3)
                {
                    var a=cap.Vertices[cap.Triangles[i]];var b=cap.Vertices[cap.Triangles[i+1]];var c=cap.Vertices[cap.Triangles[i+2]];
                    foreach(var p in new[]{a,b,c,(a+b+c)/3f})
                        if(!CoveredV6(mesh,filter.transform,p,center.y))throw new InvalidDataException("V7 cap coverage: "+cap.Filter.name);
                }
                return mesh;
            }
            catch{Object.DestroyImmediate(mesh);throw;}
        }

        static bool ApplyArtV7(Scene scene)
        {
            if(!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)return false;
            Transform Root(string n)=>scene.GetRootGameObjects().FirstOrDefault(g=>g.name==n)?.transform;
            var meadow=Root("03_Zone1_OriginMeadow");var sky=Root("05_Zone3_SkyAstral");var ruins=Root("06_Zone4_RuinedPlateau");
            if(meadow==null || sky==null || ruins==null || meadow.Find(VerifiedMarker)==null || meadow.Find(FacetedMarker)!=null)return false;
            var skyV5=sky.Find(SeamMarker);var ruinV5=ruins.Find(SeamMarker);
            if(skyV5==null || ruinV5==null)return false;
            var caps=new[]{"Windmill_Island","Twin_Island_Left","Twin_Island_Right","Astral_Island"}
                .Select(n=>new Cap(sky.Find(n))).Concat(new[]{new Cap(ruins.Find("Ruined_Plateau"))}).ToArray();
            var filters=caps.Select((c,i)=>(i==4?ruinV5:skyV5).Find("V5_Closed_"+c.Filter.name)?.GetComponent<MeshFilter>()).ToArray();
            if(filters.Any(f=>f==null || f.sharedMesh==null || f.GetComponent<MeshRenderer>()==null))return false;
            var portal=sky.Find("LM_AstralPortal");var shader=Shader.Find("Dravio/Diorama/SG_Dravio_StylizedSurface");
            if(portal==null || shader==null)return false;
            var prepared=new List<Mesh>();bool committed=false;
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Final Art Pass v7: faceted rock");
            try
            {
                // Validate every replacement before retiring any art in the scene.
                for(int i=0;i<caps.Length;i++)prepared.Add(FacetedCoreV7(filters[i],caps[i],i==4,i+1));
                var foot=FootBoundsV5(portal);float y=CapOutlineV5(caps[3]).Average(p=>p.y);
                for(int x=0;x<3;x++)for(int z=0;z<3;z++)
                {
                    var p=new Vector3(Mathf.Lerp(foot.min.x,foot.max.x,x*.5f),y,Mathf.Lerp(foot.min.z,foot.max.z,z*.5f));
                    if(!CoveredV6(prepared[3],filters[3].transform,p,y))throw new InvalidDataException("V7 Astral footprint coverage");
                }
                var warm=MaterialFor("V7_FacetedWarmRock",shader,RockReliefTextureV7(false),Color.white,Hex("#71864A"),.13f);
                var slate=MaterialFor("V7_FacetedSlate",shader,RockReliefTextureV7(true),Color.white,Hex("#3F5249"),.16f);
                foreach(var m in new[]{warm,slate})
                {
                    SetV4(m,"_VertexAO",.72f);SetV4(m,"_GroundDetail",.075f);SetV4(m,"_RimStrength",.04f);
                    SetV4(m,"_RampSoftness",.32f);EditorUtility.SetDirty(m);
                }
                int triangles=0;
                for(int i=0;i<filters.Length;i++)
                {
                    var mesh=prepared[i];var rr=filters[i].GetComponent<MeshRenderer>();var mats=rr.sharedMaterials;
                    if(mats.Length!=2 || mats[0]==null)throw new InvalidDataException("Missing approved cap material");
                    AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+mesh.name+".asset"));
                    Undo.RecordObject(filters[i],"Faceted terrain body");filters[i].sharedMesh=mesh;
                    AssignV4(rr,new[]{mats[0],i==4?slate:warm});ShowV4(rr);
                    triangles+=(mesh.GetTriangles(0).Length+mesh.GetTriangles(1).Length)/3;
                }
                // Remove the competing, perforated exterior only. Keep source assets, cliff,
                // foliage and ruin decoration objects; they remain available for future art work.
                int hidden=0;
                foreach(var zone in new[]{sky,ruins})
                {
                    var old=zone.Find(Marker);if(old==null)continue;
                    foreach(Transform child in old)
                    if(child.name.StartsWith(Models[0],StringComparison.Ordinal))
                    foreach(var rr in child.GetComponentsInChildren<Renderer>(true))
                    {
                        if(!rr.enabled)continue;HideArt(rr);
                        if(PrefabUtility.IsPartOfPrefabInstance(rr))PrefabUtility.RecordPrefabInstancePropertyModifications(rr);
                        hidden++;
                    }
                }
                Group(meadow,FacetedMarker);Group(sky,FacetedMarker);Group(ruins,FacetedMarker);
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);Undo.CollapseUndoOperations(undo);
                committed=true;
                Debug.Log($"[Dravio Art v7] 5/5 audited faceted rock bodies, {triangles} core triangles, {hidden} overlapping source renderers retired. Original caps and 9/9 Astral footprint samples covered.");
                return true;
            }
            catch{Undo.RevertAllDownToGroup(undo);throw;}
            finally
            {
                if(!committed)foreach(var mesh in prepared)
                    if(mesh!=null && !AssetDatabase.Contains(mesh))Object.DestroyImmediate(mesh);
            }
        }

    }
}
