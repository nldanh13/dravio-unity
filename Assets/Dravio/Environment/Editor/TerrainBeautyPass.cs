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
    public static class TerrainBeautyPass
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
            return ApplyFinish(scene) || changed;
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

    }
}
