using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Dravio.EnvironmentArt.EditorTools
{
    // Isolated authoring preview. No gameplay components, collider, host,
    // scene registration, unlock logic, or modification of an existing scene.
    public static partial class WorldDioramaSilhouettePreviewBuilder
    {
        const string DataPath = "Assets/Dravio/Environment/WorldDiorama/Phase1Layout.json";
        const string Folder = "Assets/Dravio/Environment/Previews/WorldDiorama_Phase1c_Reframed";
        const string ScenePath = Folder + "/WorldDiorama_SilhouettePreview.unity";
        [Serializable] sealed class Entry { public string id; public int zone; public Vector3 position, size; public float yaw; }
        [Serializable] sealed class Anchor { public string id; public Vector3 target; public float distance, fov; }
        [Serializable] sealed class Layout { public int version; public Entry[] landmarks, plots; public Anchor[] anchors; public float pitch, yaw, nearClip, farClip; }
        [Serializable] sealed class TerrainData { public int version; public TerrainMesh[] meshes; }
        [Serializable] sealed class TerrainMesh { public string name, topMaterial, rockMaterial; public int zone; public Vector3 position; public Vector3[] vertices; public int[] topIndices, rockIndices; }
        [Serializable] sealed class SilhouetteData { public int version; public LandmarkProxy[] landmarks; }
        [Serializable] sealed class LandmarkProxy { public string id; public int zone; public Vector3 position; public ProxyPart[] parts; }
        [Serializable] sealed class ProxyPart { public string shape,name,material; public Vector3 position,size; public float rz; }
        static void Shape(Transform parent,ProxyPart part,Material material)
        {
            var type=part.shape=="box"?PrimitiveType.Cube:part.shape=="sphere"?PrimitiveType.Sphere:
                part.shape=="cylinder"?PrimitiveType.Cylinder:throw new InvalidDataException("Unknown proxy primitive");
            var o=GameObject.CreatePrimitive(type);
            SceneManager.MoveGameObjectToScene(o,parent.gameObject.scene);
            o.name=part.name; o.transform.SetParent(parent,false); o.transform.localPosition=part.position;
            o.transform.localRotation=Quaternion.Euler(0,0,part.rz);
            o.transform.localScale=type==PrimitiveType.Cylinder?new Vector3(part.size.x,part.size.y*.5f,part.size.z):part.size;
            Object.DestroyImmediate(o.GetComponent<Collider>());
            o.GetComponent<Renderer>().sharedMaterial=material;
        }
        static Vector3 DioramaVertex(TerrainMesh mesh,int index)
        {
            var v=mesh.vertices[index];
            if(mesh.name=="Main_Plateau") v.y*=1.5f;
            if(mesh.name=="Ruined_Plateau") v=Vector3.Scale(v,new Vector3(1.8f,1.4f,1.6f));
            return v;
        }
        static void Landform(Transform parent, TerrainMesh src, System.Collections.Generic.Dictionary<string, Material> mats)
        {
            // Duplicate each triangle's corners: flat rock facets and a separate grass cap.
            var vertices = new System.Collections.Generic.List<Vector3>();
            var top = new System.Collections.Generic.List<int>();
            var rock = new System.Collections.Generic.List<int>();
            void Add(int[] indices, System.Collections.Generic.List<int> dst)
            {
                foreach (int i in indices) { if (i < 0 || i >= src.vertices.Length) throw new InvalidDataException("Terrain index"); dst.Add(vertices.Count); vertices.Add(DioramaVertex(src,i)); }
            }
            Add(src.topIndices, top); Add(src.rockIndices, rock);
            var mesh = new Mesh { name = src.name };
            mesh.SetVertices(vertices); mesh.subMeshCount = 2;
            mesh.SetTriangles(top,0); mesh.SetTriangles(rock,1);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Folder + "/" + src.name + ".asset");
            var obj = Child(parent,src.name,src.position);
            obj.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats[src.topMaterial], mats[src.rockMaterial] };
        }
        static void LocalLight(Transform root,string name,Vector3 position,string color,float intensity,float range)
        {
            var l=Child(root,name,position).gameObject.AddComponent<Light>();
            l.type=LightType.Point; l.color=Hex(color); l.intensity=intensity; l.range=range; l.shadows=LightShadows.None;
        }
        static void VolumeSetup(Transform root)
        {
            var profile=ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile,Folder+"/DioramaPreviewVolume.asset");
            var tone=profile.Add<Tonemapping>(true); tone.mode.value=TonemappingMode.Neutral;
            var color=profile.Add<ColorAdjustments>(true); color.postExposure.value=.15f; color.contrast.value=8; color.saturation.value=12;
            var smh=profile.Add<ShadowsMidtonesHighlights>(true);
            smh.shadows.value=new Vector4(.94f,.96f,1.04f,0); smh.highlights.value=new Vector4(1.03f,1.01f,.96f,0);
            var bloom=profile.Add<Bloom>(true); bloom.threshold.value=1.08f; bloom.intensity.value=.42f; bloom.scatter.value=.65f; bloom.tint.value=Hex("#E6F8FF"); bloom.highQualityFiltering.value=true;
            var vignette=profile.Add<Vignette>(true); vignette.color.value=Hex("#142238"); vignette.intensity.value=.14f; vignette.smoothness.value=.45f;
            foreach(var c in profile.components) { AssetDatabase.AddObjectToAsset(c,profile); EditorUtility.SetDirty(c); }
            EditorUtility.SetDirty(profile);
            var volume=Child(root,"URP_GlobalVolume",Vector3.zero).gameObject.AddComponent<Volume>(); volume.isGlobal=true; volume.sharedProfile=profile;
        }
        static Color Hex(string hex) { if (!ColorUtility.TryParseHtmlString(hex, out var c)) throw new ArgumentException(hex); return c; }
        static Transform Root(Scene scene, string name)
        {
            var o = new GameObject(name);
            SceneManager.MoveGameObjectToScene(o, scene);
            return o.transform;
        }
        static Transform Child(Transform parent, string name, Vector3 pos)
        {
            var o = new GameObject(name);
            SceneManager.MoveGameObjectToScene(o, parent.gameObject.scene);
            o.transform.SetParent(parent, false); o.transform.localPosition = pos;
            return o.transform;
        }
        static Material Mat(Shader shader, string name, string color)
        {
            var m = new Material(shader) { name = name };
            m.SetColor("_BaseColor", Hex(color)); m.SetFloat("_Smoothness", .08f);
            m.SetFloat("_Metallic", 0);
            AssetDatabase.CreateAsset(m, Folder + "/" + name + ".mat"); return m;
        }
        static Transform Box(Transform parent, string name, Vector3 centre, Vector3 size, Material mat)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SceneManager.MoveGameObjectToScene(o, parent.gameObject.scene);
            o.name = name; o.transform.SetParent(parent, false);
            o.transform.localPosition = centre; o.transform.localScale = size;
            Object.DestroyImmediate(o.GetComponent<Collider>());
            o.GetComponent<Renderer>().sharedMaterial = mat;
            return o.transform;
        }
        static Camera View(Transform root, string name, Vector3 target, float distance, float fov, Layout l)
        {
            var t = Child(root, name, Vector3.zero);
            var rotation = Quaternion.Euler(l.pitch, l.yaw, 0);
            t.SetPositionAndRotation(target - rotation * Vector3.forward * distance, rotation);
            var cam = t.gameObject.AddComponent<Camera>();
            cam.orthographic = false; cam.fieldOfView = fov;
            cam.nearClipPlane = l.nearClip; cam.farClipPlane = l.farClip;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Hex("#9FD5FA");
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            return cam;
        }
        static void Check(Layout l)
        {
            if (l == null || l.version != 1 || l.landmarks == null || l.landmarks.Length != 13 ||
                l.plots == null || l.plots.Length != 12 || l.anchors == null || l.anchors.Length != 5)
                throw new InvalidDataException("Phase 1 layout contract mismatch");
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var e in l.landmarks)
                ValidateEntry(e, ids);
            foreach (var e in l.plots)
                ValidateEntry(e, ids);
        }
        static void ValidateEntry(Entry e, System.Collections.Generic.HashSet<string> ids)
        {
            if (e == null || string.IsNullOrEmpty(e.id) || !ids.Add(e.id) || e.zone < 1 || e.zone > 4 ||
                e.size.x <= 0 || e.size.y <= 0 || e.size.z <= 0) throw new InvalidDataException("Invalid layout entry");
        }

        // Apply only to the already generated, isolated preview. Original URP Lit
        // materials and flat meshes are preserved; new assets live in a subfolder.
        [MenuItem("Dravio/Công cụ/Worlds/Apply Phase 2 Materials to Diorama Preview")]
        public static void ApplyPhase2()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || SceneManager.sceneCount != 1)
            { Debug.LogError("Open the isolated WorldDiorama_SilhouettePreview scene first."); return; }
            var surface = Shader.Find("Dravio/Diorama/SG_Dravio_StylizedSurface");
            var foliage = Shader.Find("Dravio/Diorama/Stylized Foliage");
            var water = Shader.Find("Dravio/Diorama/SG_Dravio_StylizedWater");
            var crystal = Shader.Find("Dravio/Diorama/Stylized Crystal");
            var cloud = Shader.Find("Dravio/Diorama/Stylized Cloud");
            var sky = Shader.Find("Dravio/Diorama/SG_Dravio_CloudAndDualSky");
            var flow=Shader.Find("Dravio/Diorama/SG_Dravio_WaterfallAndWind");
            foreach (var shader in new[]{surface,foliage,water,crystal,cloud,sky,flow})
            if (shader == null || ShaderUtil.ShaderHasError(shader))
            { Debug.LogError("Phase 2 shader missing or has import errors; no assignments made."); return; }
            var terrainAsset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Dravio/Environment/WorldDiorama/Phase1bTerrain.json");
            if (terrainAsset == null) throw new InvalidDataException("Missing terrain data");
            var terrain = JsonUtility.FromJson<TerrainData>(terrainAsset.text);
            if (terrain == null || terrain.meshes == null || terrain.meshes.Length != 21)
                throw new InvalidDataException("Unexpected terrain data");
            const string candidate = Folder + "/Phase2Atmosphere";
            if (!AssetDatabase.IsValidFolder(candidate)) AssetDatabase.CreateFolder(Folder, "Phase2Atmosphere");
            var replacements = new System.Collections.Generic.Dictionary<Material,Material>();
            var materialChanges = new System.Collections.Generic.List<(MeshRenderer renderer,Material[] materials)>();
            var meshChanges = new System.Collections.Generic.List<(MeshFilter filter,Mesh mesh)>();
            var sourceMeshes = new System.Collections.Generic.Dictionary<string,TerrainMesh>();
            foreach (var m in terrain.meshes) sourceMeshes.Add(m.name,m);
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var materials = renderer.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < materials.Length; ++i)
                    {
                        var old = materials[i];
                        if (old == null) continue;
                        string path = AssetDatabase.GetAssetPath(old);
                        // Upgrade the previous crystal pilot even if Phase 2 was already applied.
                        if (path == candidate + "/Greybox_Crystal_P2.mat")
                        {
                            old = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Greybox_Crystal.mat");
                            if (old == null) throw new InvalidDataException("Original crystal material missing");
                            path = AssetDatabase.GetAssetPath(old);
                        }
                        if(path.StartsWith(Folder+"/Phase2/",StringComparison.Ordinal))
                        {
                            var original=old.name.Split(new[]{"_P2"},StringSplitOptions.None)[0];
                            var source=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/"+original+".mat");
                            if(source!=null){old=source; path=AssetDatabase.GetAssetPath(source);}
                        }
                        if (old.name == "Greybox_CloudOpaque") continue; // giant opaque plane stays disabled
                        if (!path.StartsWith(Folder + "/",StringComparison.Ordinal) ||
                            path.StartsWith(candidate + "/",StringComparison.Ordinal) ||
                            Path.GetDirectoryName(path).Replace('\\','/') != Folder ||
                            (!old.name.StartsWith("Greybox_") && !old.name.StartsWith("Proxy_"))) continue;
                        if (!replacements.TryGetValue(old,out var next))
                        {
                            var target = old.name == "Greybox_Cherry" ? foliage :
                                         old.name == "Greybox_Falls" ? flow : old.name == "Greybox_WaterOpaque" ? water :
                                         old.name == "Greybox_Crystal" ? crystal : surface;
                            string suffix = target == crystal ? "_P2Crystal" : "_P2";
                            string dst = candidate + "/" + old.name + suffix + ".mat";
                            next = AssetDatabase.LoadAssetAtPath<Material>(dst);
                            if (next == null)
                            {
                                next = new Material(target) { name = old.name + suffix };
                                next.SetColor("_BaseColor",old.GetColor("_BaseColor"));
                                if(target==surface) next.SetFloat("_MossCoverage",old.name=="Greybox_CliffWarm" || old.name=="Greybox_Slate" ? .78f : 0);
                                if(target!=flow)
                                {
                                    next.SetColor("_AmbientFloor",Hex("#A7B5C9"));
                                    next.SetColor("_ShadowTint",Hex("#5B6894"));
                                    next.SetFloat("_AmbientStrength",.72f);
                                    next.SetFloat("_RampSoftness",.48f);
                                    next.SetFloat("_VertexAO",0);
                                    next.SetFloat("_GroundDetail",old.name.Contains("Grass") ? .18f : .10f);
                                    next.SetFloat("_RimStrength",.035f);
                                    next.SetFloat("_WindStrength",0); // existing primitives have no authored wind weights
                                }
                                if (target == crystal) { next.SetFloat("_CrystalGlow",1.85f); next.SetFloat("_CrystalEdge",.28f); }
                                AssetDatabase.CreateAsset(next,dst);
                            }
                            if (next.shader != target) throw new InvalidDataException("Existing candidate shader mismatch: "+dst);
                            replacements.Add(old,next);
                        }
                        materials[i]=next; changed=true;
                    }
                    if (changed) materialChanges.Add((renderer,materials));
                }
                foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    var old=filter.sharedMesh;
                    if(old==null || !sourceMeshes.TryGetValue(old.name,out var src)) continue;
                    if(AssetDatabase.GetAssetPath(old)!=Folder+"/"+src.name+".asset") continue;
                    string dst=candidate+"/"+src.name+"_Smooth.asset";
                    var next=AssetDatabase.LoadAssetAtPath<Mesh>(dst);
                    if(next==null)
                    {
                        // Separate cap from cliff normals. Keep all original positions,
                        // indices and material boundaries; smooth cliff facets only.
                        var vertices=new System.Collections.Generic.List<Vector3>();
                        var caps=new System.Collections.Generic.List<int>();
                        var cliffs=new System.Collections.Generic.List<int>();
                        void Append(int[] source,System.Collections.Generic.List<int> indices)
                        {
                            var map=new System.Collections.Generic.Dictionary<int,int>();
                            foreach(var k in source)
                            {
                                if(!map.TryGetValue(k,out int j))
                                { j=vertices.Count; vertices.Add(DioramaVertex(src,k)); map.Add(k,j); }
                                indices.Add(j);
                            }
                        }
                        Append(src.topIndices,caps); Append(src.rockIndices,cliffs);
                        next=new Mesh { name=src.name+"_Smooth" };
                        next.SetVertices(vertices);next.subMeshCount=2;
                        next.SetTriangles(caps,0);next.SetTriangles(cliffs,1);
                        next.RecalculateNormals();next.RecalculateBounds();
                        AssetDatabase.CreateAsset(next,dst);
                    }
                    meshChanges.Add((filter,next));
                }
            }
            // Preflight generated vista assets and the exact preview hierarchy.
            var vista = Array.Find(scene.GetRootGameObjects(),o=>o.name=="07_Zone5_CloudSea_And_Vista");
            var rig = Array.Find(scene.GetRootGameObjects(),o=>o.name=="02_Camera_Rig");
            if(vista==null||rig==null)throw new InvalidDataException("Preview roots missing");
            var overview = rig.transform.Find("Overview_Diorama");
            if(overview==null)throw new InvalidDataException("Preview overview camera missing");
            var cloudMat = Phase2VistaMaterial(candidate,"Diorama_Cloud",cloud);
            var skyMat = Phase2VistaMaterial(candidate,"Diorama_DualSky",sky);
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply Diorama Phase 2");
            foreach(var item in materialChanges)
            { Undo.RecordObject(item.renderer,"Phase 2 material"); item.renderer.sharedMaterials=item.materials; }
            foreach(var item in meshChanges)
            { Undo.RecordObject(item.filter,"Phase 2 smooth mesh"); item.filter.sharedMesh=item.mesh; }
            foreach(var cam in rig.GetComponentsInChildren<Camera>(true))
            {
                var cameraData=cam.GetUniversalAdditionalCameraData();
                Undo.RecordObject(cameraData,"Phase 2 depth and bloom");
                cameraData.requiresDepthTexture=true;
                cameraData.renderPostProcessing=true;
                cam.allowHDR=true;
                var skybox = cam.GetComponent<Skybox>();
                if(skybox==null) skybox=Undo.AddComponent<Skybox>(cam.gameObject);
                Undo.RecordObject(skybox,"Diorama skybox"); skybox.material=skyMat;
                Undo.RecordObject(cam,"Diorama sky clear"); cam.clearFlags=CameraClearFlags.Skybox;
            }
            // All positions are absolute so applying twice preserves the approved layout.
            var ruins=Array.Find(scene.GetRootGameObjects(),o=>o.name=="06_Zone4_RuinedPlateau");
            Undo.RecordObject(ruins.transform,"Frame ruined arches");
            var plateau=ruins.transform.Find("Ruined_Plateau");
            Undo.RecordObject(plateau,"Reduce ruin footprint");
            plateau.localScale=new Vector3(.85f,1,.85f);
            var stone=Phase2VistaMaterial(candidate,"RuinsSlate",surface);
            stone.SetColor("_BaseColor",Hex("#47545C"));
            stone.SetColor("_TopColor",Hex("#3F5249"));
            stone.SetColor("_ShadowTint",Hex("#5B6894"));
            stone.SetFloat("_MossCoverage",1);
            EditorUtility.SetDirty(stone);
            var plateauRenderer=plateau.GetComponent<MeshRenderer>();
            Undo.RecordObject(plateauRenderer,"Weathered slate");
            plateauRenderer.sharedMaterials=new[]{stone,stone};
            ruins.transform.position=new Vector3(16,6,14);
            var anchor=rig.transform.Find("CameraAnchors/RuinedPlateau");
            if(anchor!=null)
            {
                Undo.RecordObject(anchor,"Ruins inspection camera");
                anchor.position=ruins.transform.position+new Vector3(28,-8,-20)-anchor.forward*38;
            }
            foreach(Transform child in vista.transform)
            {
                if(child.name.StartsWith("VistaPeak_"))
                {
                    var indices=child.name.Split('_');
                    int layer=int.Parse(indices[1]), peak=int.Parse(indices[2]);
                    Undo.RecordObject(child,"Extend mountain range");
                    child.position=new Vector3(-44-peak*20-layer*14,-12,35-peak*5+layer*10);
                    child.localScale=new Vector3(2.6f,1.4f,1.7f);
                }
                if(child.name=="CloudBank" || child.name=="Phase2_CloudVista")
                {
                    Undo.RecordObject(child.gameObject,"Replace old cloud banks");
                    child.gameObject.SetActive(false);
                }
            }
            if(vista.transform.Find("Phase2_CloudSea")==null)
            {
                var bank=Child(vista.transform,"Phase2_CloudSea",Vector3.zero);
                Undo.RegisterCreatedObjectUndo(bank.gameObject,"Build cloud sea");
                for(int row=0;row<5;row++)
                for(int col=0;col<6;col++)
                {
                    var card=GameObject.CreatePrimitive(PrimitiveType.Quad);
                    card.name="SoftBank";
                    Object.DestroyImmediate(card.GetComponent<Collider>());
                    card.transform.SetParent(bank,false);
                    card.transform.localPosition=new Vector3(-63+col*23+(row%2)*7,-12+(col+row*2)%4*2,-32+row*20);
                    card.transform.localRotation=Quaternion.Euler(90,((col+2*row)%3-1)*13,0);
                    card.transform.localScale=new Vector3(63,47,1);
                    var renderer=card.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial=cloudMat;
                    renderer.shadowCastingMode=ShadowCastingMode.Off;
                }
            }
            var cloudSea=vista.transform.Find("Phase2_CloudSea");
            var route=cloudSea.Find("Sun arch rising wind");
            if(route==null) route=Child(cloudSea,"Sun arch rising wind",Vector3.zero);
            var ribbon=route.GetComponent<LineRenderer>() ?? Undo.AddComponent<LineRenderer>(route.gameObject);
            Undo.RecordObject(ribbon,"Extend sky route");
            ribbon.useWorldSpace=true; ribbon.positionCount=73;
            ribbon.startWidth=1.65f; ribbon.endWidth=.56f;
            ribbon.textureMode=LineTextureMode.Stretch;
            var wind=Phase2VistaMaterial(candidate,"WindRibbon",flow);
            wind.SetColor("_BaseColor",new Color(.7f,.95f,1,.8f));
            wind.SetFloat("_Speed",-.55f); wind.SetFloat("_Ribbon",1); EditorUtility.SetDirty(wind);
            ribbon.sharedMaterial=wind;
            var stops=new[]{new Vector3(4,5,11),new Vector3(19,14,20),new Vector3(32,19,28),new Vector3(48,27,38)};
            for(int i=0;i<73;i++)
            {
                int segment=Math.Min(i/24,2);
                float t=(i-segment*24)/24f;
                var point=Vector3.Lerp(stops[segment],stops[segment+1],t);
                point+=new Vector3(Mathf.Sin(t*Mathf.PI*2)*1.4f,Mathf.Sin(t*Mathf.PI)*2.2f,0);
                ribbon.SetPosition(i,point);
            }
            foreach(var root in scene.GetRootGameObjects())
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                bool window=renderer.name.StartsWith("Window_") && renderer.transform.parent.name=="LM_SanctuaryCottage";
                bool portal=renderer.name=="PortalCore";
                if(!window && !portal) continue;
                var glow=Phase2VistaMaterial(candidate,window?"AmberWindow":"AstralCore",surface);
                var tint=Hex(window?"#FFB45A":"#70BDFF");
                glow.SetColor("_BaseColor",tint);
                glow.SetTexture("_EmissionMap",Texture2D.whiteTexture);
                glow.SetColor("_EmissionColor",tint*3.4f);
                EditorUtility.SetDirty(glow);
                Undo.RecordObject(renderer,"Bloom source");
                renderer.sharedMaterial=glow;
            }
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"Phase 2 applied: {materialChanges.Count} renderers, {meshChanges.Count} terrain meshes. Review Game View before saving the scene. Undo restores original references.");
        }

        static Material Phase2VistaMaterial(string folder,string name,Shader shader)
        {
            string path=folder+"/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(shader){name=name};AssetDatabase.CreateAsset(m,path);}
            if(m.shader!=shader)throw new InvalidDataException("Vista material shader mismatch: "+path);
            return m;
        }

        [MenuItem("Dravio/Công cụ/Worlds/Apply Phase 3 Modular Assets")]
        public static void ApplyPhase3()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode || scene.path!=ScenePath || SceneManager.sceneCount!=1)
            { Debug.LogWarning("Open the reframed diorama in Edit Mode."); return; }
            var roots=scene.GetRootGameObjects();
            var meadow=Array.Find(roots,g=>g.name=="03_Zone1_OriginMeadow").transform;
            var installed=meadow.Find("Phase3_Modules");
            if(installed!=null) { FinishModules(installed); return; }
            const string env="Assets/Dravio/Environment/";
            string[] paths={
                env+"Models/Origin_VIS3c/SM_ENV_Fairytale_Cottage.fbx",
                env+"Models/Diorama_Greenhouse.fbx",
                env+"Prefabs/SM_ENV_Gate_Ancient.prefab",
                env+"Zones/Ocean/Prefabs/SM_ENV_Ocean_Coral_Branch.prefab",
                env+"Models/Diorama_Canopy.fbx",
                env+"Prefabs/SM_ENV_Rock_Warm_Stack.prefab",
                "Assets/Dravio/Art/Imported/Prefabs/EmberlingLivingVisual.prefab"
            };
            var assets=Array.ConvertAll(paths,path=>AssetDatabase.LoadAssetAtPath<GameObject>(path));
            for(int i=0;i<assets.Length;i++)
                if(assets[i]==null) throw new FileNotFoundException(paths[i]);
            ApplyPhase2();
            var vista=Array.Find(roots,g=>g.name=="07_Zone5_CloudSea_And_Vista");
            if(vista.transform.Find("Phase2_CloudSea")==null) return;
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            try
            {
                var modules=Child(meadow,"Phase3_Modules",Vector3.zero);
                Undo.RegisterCreatedObjectUndo(modules.gameObject,"Install modular assets");
                GameObject Place(int index,Vector3 foot,Vector3 envelope)
                {
                    var model=(GameObject)PrefabUtility.InstantiatePrefab(assets[index],scene);
                    Undo.RegisterCreatedObjectUndo(model,"Place module");
                    model.transform.SetParent(modules,false);
                    var renderers=model.GetComponentsInChildren<Renderer>();
                    if(renderers.Length==0) throw new InvalidDataException(paths[index]);
                    if(index==1 || index==4)
                    {
                        var lit=Shader.Find("Universal Render Pipeline/Lit");
                        foreach(var renderer in renderers)
                        {
                            var slots=renderer.sharedMaterials;
                            for(int i=0;i<slots.Length;i++)
                            {
                                string slot=slots[i]!=null?slots[i].name:"Timber";
                                string hex=slot.Contains("Glass")?"#91CDC9":slot.Contains("Leaf")?"#72A754":"#805636";
                                var mat=Phase2VistaMaterial(Folder+"/Phase2Atmosphere","Module"+hex.Substring(1),lit);
                                mat.SetColor("_BaseColor",Hex(hex));
                                mat.SetFloat("_Smoothness",slot.Contains("Glass")?.78f:.2f);
                                EditorUtility.SetDirty(mat);
                                slots[i]=mat;
                            }
                            renderer.sharedMaterials=slots;
                        }
                    }
                    Bounds bounds=renderers[0].bounds;
                    foreach(var r in renderers) bounds.Encapsulate(r.bounds);
                    Vector3 size=bounds.size;
                    float scale=Mathf.Min(envelope.x/Mathf.Max(.001f,size.x),envelope.y/Mathf.Max(.001f,size.y),envelope.z/Mathf.Max(.001f,size.z));
                    var bottom=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                    model.transform.position=foot+(model.transform.position-bottom)*scale;
                    model.transform.localScale*=scale;
                    return model;
                }
                void Hide(Transform t)
                {
                    Undo.RecordObject(t.gameObject,"Replace proxy");
                    t.gameObject.SetActive(false);
                }
                var aquatic=Array.Find(roots,g=>g.name=="04_Zone2_AquaticAbyss").transform;
                var landmarks=meadow.Find("Landmarks");
                void Replace(Transform target,int asset,Vector3 size)
                {
                    Place(asset,target.position,size);
                    foreach(Transform child in target) Hide(child);
                }
                var cottage=landmarks.Find("LM_SanctuaryCottage");
                Replace(cottage,0,new Vector3(6,5,5));
                // Keep emissive glazing on the visible front facade of the new cottage.
                foreach(Transform window in cottage)
                    if(window.name.StartsWith("Window_"))
                    {
                        Undo.RecordObject(window.gameObject,"Keep amber window");
                        window.gameObject.SetActive(true);
                    }
                Replace(landmarks.Find("LM_GreenhouseTower"),1,new Vector3(4.4f,5,4.8f));
                Replace(landmarks.Find("LM_SunArchway"),2,new Vector3(5,6,3));
                var coral=aquatic.Find("Landmarks/LM_CoralSanctuary");
                foreach(Transform cluster in coral)
                {
                    Place(3,cluster.position-Vector3.up*.35f,new Vector3(2.1f,2.4f,2.1f));
                    Hide(cluster);
                }
                foreach(Transform child in meadow)
                {
                    if(child.name=="RimTrunk")
                    {
                        Place(4,child.position-Vector3.up,new Vector3(4.5f,4.7f,4.5f));
                        Hide(child);
                    }
                    if(child.name=="Canopy") Hide(child);
                }
                foreach(Transform shoulder in aquatic)
                    if(shoulder.name=="TerraceBedrock")
                        Place(5,shoulder.position+new Vector3(-4,0,-3),new Vector3(8,5,7));
                for(int i=0;i<7;i++)
                {
                    float angle=(195+20*i)*Mathf.Deg2Rad;
                    Place(5,new Vector3(20*Mathf.Cos(angle),-7,2+15*Mathf.Sin(angle)),new Vector3(7,6,6));
                }
                Place(6,landmarks.Find("LM_DragonNest").position+Vector3.up*.5f,new Vector3(2.6f,2,2.6f));
                FinishModules(modules);
                EditorSceneManager.MarkSceneDirty(scene);
                Undo.CollapseUndoOperations(group);
            }
            catch { Undo.RevertAllDownToGroup(group); throw; }
        }

        [MenuItem("Dravio/Công cụ/Worlds/Capture Reframed Game View")]
        public static void CaptureGameView()
        {
            if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ScenePath)
            {
                Debug.LogWarning("Open the reframed preview and enter Play Mode before capturing.");
                return;
            }
            var path = EditorUtility.SaveFilePanel("Save Game View", "", "Dravio-Diorama", "png");
            if (!string.IsNullOrEmpty(path)) ScreenCapture.CaptureScreenshot(path);
        }

        [MenuItem("Dravio/Công cụ/Worlds/Create Diorama Phase 1c Silhouette Preview")]
        public static void CreateOrOpen()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            for (int i = 0; i < SceneManager.sceneCount; ++i)
                if (SceneManager.GetSceneAt(i).isDirty || string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path))
                { Debug.LogWarning("Save or close all untitled/modified scenes first."); return; }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            { EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); return; }
            if (Directory.Exists(Folder) || AssetDatabase.IsValidFolder(Folder))
            { Debug.LogError("Preview folder already exists; inspect manually. No overwrite."); return; }
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(DataPath);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (asset == null || shader == null) { Debug.LogError("Layout or URP Lit missing."); return; }
            var layout = JsonUtility.FromJson<Layout>(asset.text); Check(layout);
            var terrainAsset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Dravio/Environment/WorldDiorama/Phase1bTerrain.json");
            if(terrainAsset==null) { Debug.LogError("Terrain data missing"); return; }
            var terrain=JsonUtility.FromJson<TerrainData>(terrainAsset.text);
            if(terrain==null||terrain.version!=1||terrain.meshes==null||terrain.meshes.Length!=21) throw new InvalidDataException("Terrain contract mismatch");
            var silhouetteAsset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Dravio/Environment/WorldDiorama/Phase1cSilhouettes.json");
            if(silhouetteAsset==null) { Debug.LogError("Silhouette data missing"); return; }
            var silhouette=JsonUtility.FromJson<SilhouetteData>(silhouetteAsset.text);
            if(silhouette==null||silhouette.version!=1||silhouette.landmarks==null||silhouette.landmarks.Length!=13)
                throw new InvalidDataException("Silhouette data mismatch");
            foreach(var e in layout.landmarks)
            {
                var g=Array.Find(silhouette.landmarks,p=>p.id==e.id);
                if(g==null||g.zone!=e.zone||g.position!=e.position||g.parts==null)throw new InvalidDataException("Landmark anchor mismatch");
            }
            var previous = SceneManager.GetActiveScene();
            Scene scene = default;
            try
            {
                Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                var systems = Root(scene, "00_Systems_PREVIEW_ONLY");
                var lighting = Root(scene, "01_Lighting_And_Sky");
                var cameraRoot = Root(scene, "02_Camera_Rig");
                var zones = new[] { Root(scene, "03_Zone1_OriginMeadow"), Root(scene, "04_Zone2_AquaticAbyss"), Root(scene, "05_Zone3_SkyAstral"), Root(scene, "06_Zone4_RuinedPlateau"), Root(scene, "07_Zone5_CloudSea_And_Vista") };
                Root(scene, "08_VFX_Atmosphere_PLACEHOLDERS");
                Root(scene, "09_Dragons_And_Navigation_PLACEHOLDERS");
                // Unpopulated gameplay/volume/VFX placeholders are intentional.
                Child(systems, "NoGameplayAuthority", Vector3.zero);
                var grass = Mat(shader, "Greybox_Grass", "#88C449");
                var warmRock = Mat(shader, "Greybox_CliffWarm", "#8F7E70");
                var water = Mat(shader, "Greybox_WaterOpaque", "#2FD9E8");
                var falls = Mat(shader,"Greybox_Falls","#1286B5");
                var deep = Mat(shader, "Greybox_Abyss", "#0F2342");
                var sky = Mat(shader, "Greybox_SkyGrass", "#92B852");
                var slate = Mat(shader, "Greybox_Slate", "#47545C");
                var cloud = Mat(shader, "Greybox_CloudOpaque", "#CBEFFF");
                var sand = Mat(shader, "Greybox_Plot", "#D4B47E");
                var wood = Mat(shader, "Greybox_Wood", "#8F5E38");
                var cherry = Mat(shader, "Greybox_Cherry", "#F69DC2");
                var ivory = Mat(shader, "Greybox_Astral", "#DCE8FF");
                var coral = Mat(shader, "Greybox_Coral", "#F25C7E");
                var cyan = Mat(shader, "Greybox_Crystal", "#22F2FF");
                var mats=new System.Collections.Generic.Dictionary<string, Material> {
                    {"Grass",grass},{"WarmRock",warmRock},{"Water",water},{"Abyss",deep},{"SkyGrass",sky},{"Slate",slate},{"Sand",sand}
                };
                var ruinsOffset = new Vector3(20,0,4);
                zones[3].position = ruinsOffset;
                foreach(var m in terrain.meshes)
                {
                    Landform(zones[m.zone-1],m,mats);
                }
                mats.Add("Wood",wood); mats.Add("Cherry",cherry); mats.Add("Ivory",ivory); mats.Add("Coral",coral); mats.Add("Crystal",cyan);
                mats.Add("Gold",Mat(shader,"Proxy_Gold","#FFD966"));
                mats.Add("Canvas",Mat(shader,"Proxy_Canvas","#EAD4A6"));
                mats.Add("Roof",Mat(shader,"Proxy_Roof","#497A7E"));
                mats.Add("GlassProxy",Mat(shader,"Proxy_GlassOpaque","#A5D5D0"));
                // Thin opaque waterfall placeholders; flow/foam deferred to shader phase.
                Box(zones[0],"Lotus_Waterfall_PROXY",new Vector3(9.5f,-4,-12.9f),new Vector3(3.2f,7.2f,.32f),falls);
                Box(zones[1],"Cascade_01_PROXY",new Vector3(-29,-5.85f,-10),new Vector3(3.6f,5.3f,.32f),falls);
                Box(zones[1],"Cascade_02_PROXY",new Vector3(-31,-12.5f,-19),new Vector3(3.6f,8,.32f),falls);
                Box(zones[1],"Cascade_03_PROXY",new Vector3(-28,-17.8f,-28),new Vector3(2.8f,2.6f,.32f),falls);
                Box(zones[2],"Twin_Bridge_PROXY",new Vector3(32,16.3f,28),new Vector3(4.5f,.6f,2.6f),ivory);
                Box(zones[2],"Twin_Waterfall_PROXY",new Vector3(32,9.6f,26.6f),new Vector3(1.8f,13.4f,.32f),falls);
                void Ellipsoid(Transform parent,string name,Vector3 position,Vector3 size,Material mat)
                {
                    Shape(parent,new ProxyPart { name=name,shape="sphere",position=position,size=size },mat);
                }
                // Overlapping bedrock shoulders descend below the three water surfaces.
                var ridge = new[]{new Vector3(-17,-7,-2), new Vector3(-24,-9,-5),
                    new Vector3(-28,-12,-10),new Vector3(-30,-15,-15),new Vector3(-29,-20,-21)};
                foreach(var p in ridge) Ellipsoid(zones[1],"TerraceBedrock",p,new Vector3(17,10,17),warmRock);
                var canopy=Mat(shader,"Meadow_Canopy","#548548");
                var trees=new[]{new Vector2(-12,12),new Vector2(-8,15),new Vector2(-2,16),
                    new Vector2(9,14),new Vector2(16,10),new Vector2(-12,-7),new Vector2(4,-10)};
                foreach(var p in trees)
                {
                    var trunk=new Vector3(p.x,0,p.y);
                    Shape(zones[0],new ProxyPart{name="RimTrunk",shape="cylinder",position=trunk+Vector3.up,size=new Vector3(.7f,2.5f,.7f)},wood);
                    Ellipsoid(zones[0],"Canopy",trunk+new Vector3(0,3,0),new Vector3(4,3.1f,3.4f),canopy);
                    Ellipsoid(zones[0],"Canopy",trunk+new Vector3(1.5f,2.5f,.3f),new Vector3(3,2.3f,2.8f),grass);
                }
                var banks=new[]{new Vector3(-18,-9,7),new Vector3(-36,-10,-6),new Vector3(-36,-10,-20),
                    new Vector3(-8,-10,-14),new Vector3(10,-9,-15),new Vector3(21,-9,6),new Vector3(32,-9,27)};
                foreach(var p in banks)
                    for(int i=-1;i<=1;i++)
                        Ellipsoid(zones[4],"CloudBank",p+new Vector3(i*3.7f,.5f*Mathf.Cos(i*2),i*i),new Vector3(9,3.6f,6),cloud);
                for(int layer=0;layer<3;layer++)
                {
                    var haze=Mat(shader,"Vista_Haze_"+layer,new[]{"#8096AA","#A1B8CB","#BFD4E3"}[layer]);
                    for(int i=0;i<4;i++)
                    {
                        var centre=new Vector3(-45-i*6-layer*9, -2,34-i*4+layer*10);
                        var mesh=new TerrainMesh{name="VistaPeak_"+layer+"_"+i,position=centre,topMaterial="Slate",rockMaterial="Haze"+layer,
                            vertices=new[]{new Vector3(-10,0,-8),new Vector3(11,0,-7),new Vector3(8,0,9),new Vector3(-9,0,8),new Vector3(i-2,14+layer*4+(i%3)*3,0)},
                            topIndices=Array.Empty<int>(),rockIndices=new[]{0,4,1,1,4,2,2,4,3,3,4,0}};
                        mats[mesh.rockMaterial]=haze;
                        Landform(zones[4],mesh,mats);
                    }
                }
                var lmRoots = new Transform[4]; var plotRoots = new Transform[3];
                for (int i=0;i<4;i++) lmRoots[i]=Child(zones[i],"Landmarks",Vector3.zero);
                for (int i=0;i<3;i++) plotRoots[i]=Child(zones[i],"HabitatPlots_PREVIEW_ONLY",Vector3.zero);
                foreach(var e in silhouette.landmarks)
                {
                    var parent=Child(lmRoots[e.zone-1],e.id,e.position);
                    foreach(var part in e.parts) Shape(parent,part,mats[part.material]);
                }
                foreach (var e in layout.plots)
                {
                    var parent = Child(plotRoots[e.zone-1], e.id, e.position);
                    parent.localRotation=Quaternion.Euler(0,e.yaw,0);
                    Box(parent,"PlotBase",new Vector3(0,.16f,0),new Vector3(e.size.x,.32f,e.size.z),warmRock);
                    Box(parent,"PlotSurface",new Vector3(0,.35f,0),new Vector3(e.size.x-.3f,.06f,e.size.z-.3f),sand);
                    float w=e.size.x,d=e.size.z;
                    foreach(int side in new[]{-1,1})
                    {
                        Box(parent,"RimX_"+side,new Vector3(side*(w/2-.1f),.45f,0),new Vector3(.2f,.3f,d),wood);
                        Box(parent,"RimZ_"+side,new Vector3(0,.45f,side*(d/2-.1f)),new Vector3(w-.4f,.3f,.2f),wood);
                    }
                }
                var sun=Child(lighting,"Sun_DirectionalLight",Vector3.zero).gameObject.AddComponent<Light>();
                sun.type=LightType.Directional; sun.color=Hex("#FFF1CC"); sun.intensity=1.4f;
                sun.transform.rotation=Quaternion.Euler(42,-48,0); sun.shadows=LightShadows.Soft; sun.shadowStrength=.62f;
                RenderSettings.sun=sun; RenderSettings.ambientMode=AmbientMode.Trilight;
                RenderSettings.ambientSkyColor=Hex("#7CC2FF"); RenderSettings.ambientEquatorColor=Hex("#D8ECFF"); RenderSettings.ambientGroundColor=Hex("#5E70A0");
                RenderSettings.ambientIntensity=1f; RenderSettings.fog=false;
                VolumeSetup(lighting);
                var lights=Child(lighting,"LocalLights",Vector3.zero);
                LocalLight(lights,"Light_Greenhouse",new Vector3(-14.5f,3.8f,7.5f),"#FFB84D",2.4f,9);
                LocalLight(lights,"Light_Cottage",new Vector3(16,2.2f,5),"#FFB84D",2.2f,9);
                LocalLight(lights,"Light_PondPavilion",new Vector3(12.5f,1.5f,-9),"#FFC76E",1.6f,7);
                LocalLight(lights,"Light_SunArch",new Vector3(4,6.2f,11),"#FFE07D",1.8f,8);
                LocalLight(lights,"Light_AbyssCrystal",new Vector3(-28,-14.5f,-23),"#1EF2FF",5,20);
                LocalLight(lights,"Light_AbyssShrooms",new Vector3(-34.5f,-15,-21),"#7A63FF",3,12);
                LocalLight(lights,"Light_AstralPortal",new Vector3(48,27.5f,38),"#5CEBFF",4.2f,16);
                var anchors=Child(cameraRoot,"CameraAnchors",Vector3.zero);
                foreach(var a in layout.anchors)
                {
                    var c=View(anchors,a.id,a.target + (a.id=="RuinedPlateau" ? ruinsOffset : Vector3.zero),a.distance,a.fov,layout);
                    c.gameObject.SetActive(false);
                }
                var overview=layout.anchors[0];
                View(cameraRoot,"Overview_SPEC_64m",overview.target,overview.distance,overview.fov,layout).gameObject.SetActive(false);
                layout.pitch=30f;
                var fit=View(cameraRoot,"Overview_Diorama",new Vector3(11.16f,3.74f,14.46f),95.55f,45.16f,layout);
                View(cameraRoot,"Overview_DIAGNOSTIC_177_5m",overview.target,177.5f,30f,layout).gameObject.SetActive(false);
                fit.gameObject.tag="MainCamera";
                var skyShader=Shader.Find("Dravio/Diorama/SG_Dravio_CloudAndDualSky");
                if(skyShader==null) throw new InvalidDataException("Missing diorama sky shader");
                var vistaSky=new Material(skyShader){ name="OverviewSky" };
                AssetDatabase.CreateAsset(vistaSky,Folder+"/OverviewSky.mat");
                fit.gameObject.AddComponent<Skybox>().material=vistaSky;
                fit.clearFlags=CameraClearFlags.Skybox;
                // Only the diagnostic view is active; exact-spec and zone views can be enabled manually.
                if(!EditorSceneManager.SaveScene(scene,ScenePath)) throw new IOException("Preview save failed");
                AssetDatabase.SaveAssets();
                EditorSceneManager.CloseScene(scene,true);
                EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                Debug.Log("Diorama greybox generated. Diagnostic camera is not an approved replacement. No build settings changed.");
            }
            catch(Exception e)
            {
                if(scene.IsValid()&&scene.isLoaded)EditorSceneManager.CloseScene(scene,true);
                if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);
                Debug.LogError("Greybox generation stopped. Inspect new preview folder manually; no automatic deletion. "+e);
            }
        }
    }
}
