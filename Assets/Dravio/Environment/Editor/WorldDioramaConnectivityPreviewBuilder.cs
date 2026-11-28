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
    public static class WorldDioramaConnectivityPreviewBuilder
    {
        const string DataPath = "Assets/Dravio/Environment/WorldDiorama/Phase1Layout.json";
        const string Folder = "Assets/Dravio/Environment/Previews/WorldDiorama_Phase1d";
        const string ScenePath = Folder + "/WorldDiorama_ConnectivityPreview.unity";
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
        [Serializable] sealed class ConnectionData { public int version; public BridgeData bridge; public WaterStrip[] strips; }
        [Serializable] sealed class BridgeData { public string id; public int zone; public Vector3 position,size; }
        [Serializable] sealed class WaterStrip { public string name; public int zone; public Vector3[] vertices; public Vector2[] uv; public int[] indices; }
        static void Strip(Transform parent, WaterStrip src, Material mat)
        {
            // Split all triangle corners so opposite-facing preview normals do not cancel.
            var vs=new System.Collections.Generic.List<Vector3>(); var uv=new System.Collections.Generic.List<Vector2>();
            var ids=new System.Collections.Generic.List<int>();
            foreach(int k in src.indices){ids.Add(vs.Count);vs.Add(src.vertices[k]);uv.Add(src.uv[k]);}
            var mesh=new Mesh { name=src.name };mesh.SetVertices(vs);mesh.SetUVs(0,uv);mesh.SetTriangles(ids,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/"+src.name+".asset");
            var t=Child(parent,src.name,Vector3.zero);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        static void Landform(Transform parent, TerrainMesh src, System.Collections.Generic.Dictionary<string, Material> mats)
        {
            // Duplicate each triangle's corners: flat rock facets and a separate grass cap.
            var vertices = new System.Collections.Generic.List<Vector3>();
            var top = new System.Collections.Generic.List<int>();
            var rock = new System.Collections.Generic.List<int>();
            void Add(int[] indices, System.Collections.Generic.List<int> dst)
            {
                foreach (int i in indices) { if (i < 0 || i >= src.vertices.Length) throw new InvalidDataException("Terrain index"); dst.Add(vertices.Count); vertices.Add(src.vertices[i]); }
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
        [MenuItem("Dravio/Worlds/Create Diorama Phase 1d Connectivity Preview")]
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
            var connectionAsset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Dravio/Environment/WorldDiorama/Phase1dConnections.json");
            if(connectionAsset==null) { Debug.LogError("Connection data missing"); return; }
            var connections=JsonUtility.FromJson<ConnectionData>(connectionAsset.text);
            if(connections==null||connections.version!=1||connections.strips==null)throw new InvalidDataException("Connections mismatch");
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
                foreach(var m in terrain.meshes) Landform(zones[m.zone-1],m,mats);
                mats.Add("Wood",wood); mats.Add("Cherry",cherry); mats.Add("Ivory",ivory); mats.Add("Coral",coral); mats.Add("Crystal",cyan);
                mats.Add("Gold",Mat(shader,"Proxy_Gold","#FFD966"));
                mats.Add("Canvas",Mat(shader,"Proxy_Canvas","#EAD4A6"));
                mats.Add("Roof",Mat(shader,"Proxy_Roof","#497A7E"));
                mats.Add("GlassProxy",Mat(shader,"Proxy_GlassOpaque","#A5D5D0"));
                // Only sampled connection candidates; all unverified waterfall blocks omitted.
                if(connections.bridge!=null && !string.IsNullOrEmpty(connections.bridge.id))
                    Box(zones[connections.bridge.zone-1],connections.bridge.id,connections.bridge.position,connections.bridge.size,ivory);
                foreach(var strip in connections.strips) Strip(zones[strip.zone-1],strip,water);
                Box(zones[4], "CloudSea_LayerLow_OPAQUE_PROXY", new Vector3(0,-14,8), new Vector3(145,.3f,100), cloud);
                // Keep cloud proxy from obscuring lower terrain until transparent cloud shader exists.
                zones[4].Find("CloudSea_LayerLow_OPAQUE_PROXY").gameObject.SetActive(false);
                for(int i=0;i<4;i++)
                    Box(zones[4], "DistantMountains_Proxy_"+i, new Vector3(-55+i*23,0,85+i*12), new Vector3(24,22+i*4,28), slate);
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
                    var c=View(anchors,a.id,a.target,a.distance,a.fov,layout);
                    c.gameObject.SetActive(false);
                }
                var overview=layout.anchors[0];
                View(cameraRoot,"Overview_SPEC_64m",overview.target,overview.distance,overview.fov,layout).gameObject.SetActive(false);
                var fit=View(cameraRoot,"Overview_DIAGNOSTIC_147m",new Vector3(16.387490f,-1.987649f,11.441556f),147f,34f,layout);
                View(cameraRoot,"Overview_DIAGNOSTIC_177_5m",overview.target,177.5f,30f,layout).gameObject.SetActive(false);
                fit.gameObject.tag="MainCamera";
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
