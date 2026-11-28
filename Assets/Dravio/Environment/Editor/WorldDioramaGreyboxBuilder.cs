using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Dravio.EnvironmentArt.EditorTools
{
    // Isolated authoring preview. No gameplay components, collider, host,
    // scene registration, unlock logic, or modification of an existing scene.
    public static class WorldDioramaGreyboxBuilder
    {
        const string DataPath = "Assets/Dravio/Environment/WorldDiorama/Phase1Layout.json";
        const string Folder = "Assets/Dravio/Environment/Previews/WorldDiorama_Phase1";
        const string ScenePath = Folder + "/WorldDiorama_Greybox.unity";
        [Serializable] sealed class Entry { public string id; public int zone; public Vector3 position, size; public float yaw; }
        [Serializable] sealed class Anchor { public string id; public Vector3 target; public float distance, fov; }
        [Serializable] sealed class Layout { public int version; public Entry[] landmarks, plots; public Anchor[] anchors; public float pitch, yaw, nearClip, farClip; }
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
        [MenuItem("Dravio/Worlds/Create Diorama Phase 1 Preview")]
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
                // Support volumes are approximate authoring choices, not navigable terrain.
                Box(zones[0], "Plateau_Cliff", new Vector3(0,-4,2), new Vector3(43,8,32), warmRock);
                Box(zones[0], "Plateau_Top", new Vector3(0,-.12f,2), new Vector3(43,.24f,32), grass);
                Box(zones[1], "Tier1_CoastalMangrove", new Vector3(-25,-5,-4), new Vector3(18,3.6f,17), water);
                Box(zones[1], "Tier2_CoralReefTerraces", new Vector3(-32,-10.5f,-13), new Vector3(19,4,17), water);
                Box(zones[1], "Tier3_BioluminescentCavern", new Vector3(-28,-18,-23), new Vector3(20,3,15), deep);
                Box(zones[2], "Island_WindmillOutpost", new Vector3(19,7,20), new Vector3(11,9,11), sky);
                Box(zones[2], "Island_TwinBridge", new Vector3(32,12,28), new Vector3(22,9,15), sky);
                Box(zones[2], "Island_AstralPortal", new Vector3(48,20,38), new Vector3(13,9,13), ivory);
                Box(zones[3], "Cliffs_DarkSlate", new Vector3(29,-11,-21), new Vector3(22,6,20), slate);
                Box(zones[4], "CloudSea_LayerLow_OPAQUE_PROXY", new Vector3(0,-14,8), new Vector3(145,.3f,100), cloud);
                // Keep cloud proxy from obscuring lower terrain until transparent cloud shader exists.
                zones[4].Find("CloudSea_LayerLow_OPAQUE_PROXY").gameObject.SetActive(false);
                for(int i=0;i<4;i++)
                    Box(zones[4], "DistantMountains_Proxy_"+i, new Vector3(-55+i*23,0,85+i*12), new Vector3(24,22+i*4,28), slate);
                var lmRoots = new Transform[4]; var plotRoots = new Transform[3];
                for (int i=0;i<4;i++) lmRoots[i]=Child(zones[i],"Landmarks",Vector3.zero);
                for (int i=0;i<3;i++) plotRoots[i]=Child(zones[i],"HabitatPlots_PREVIEW_ONLY",Vector3.zero);
                foreach (var e in layout.landmarks)
                {
                    var parent = Child(lmRoots[e.zone-1], e.id, e.position);
                    var mat = e.id=="LM_CherryBlossom"?cherry:e.id=="LM_LotusPond"?water:
                        e.id=="LM_CoralSanctuary"?coral:e.id=="LM_CrystalShrine"?cyan:
                        e.zone==3?ivory:e.zone==4?slate:wood;
                    Box(parent,"BoundsProxy",new Vector3(0,e.size.y*.5f,0),e.size,mat);
                }
                foreach (var e in layout.plots)
                {
                    var parent = Child(plotRoots[e.zone-1], e.id, e.position);
                    parent.localRotation=Quaternion.Euler(0,e.yaw,0);
                    Box(parent,"PlotProxy",new Vector3(0,e.size.y*.5f,0),e.size,sand);
                }
                var sun=Child(lighting,"Sun_DirectionalLight",Vector3.zero).gameObject.AddComponent<Light>();
                sun.type=LightType.Directional; sun.color=Hex("#FFF1CC"); sun.intensity=1.4f;
                sun.transform.rotation=Quaternion.Euler(42,-48,0); sun.shadows=LightShadows.Soft; sun.shadowStrength=.62f;
                RenderSettings.sun=sun; RenderSettings.ambientMode=AmbientMode.Trilight;
                RenderSettings.ambientSkyColor=Hex("#7CC2FF"); RenderSettings.ambientEquatorColor=Hex("#D8ECFF"); RenderSettings.ambientGroundColor=Hex("#5E70A0");
                RenderSettings.ambientIntensity=1f; RenderSettings.fog=false;
                Child(lighting,"URP_GlobalVolume_PENDING",Vector3.zero);
                var anchors=Child(cameraRoot,"CameraAnchors",Vector3.zero);
                foreach(var a in layout.anchors)
                {
                    var c=View(anchors,a.id,a.target,a.distance,a.fov,layout);
                    c.gameObject.SetActive(false);
                }
                var overview=layout.anchors[0];
                View(cameraRoot,"Overview_SPEC_64m",overview.target,overview.distance,overview.fov,layout).gameObject.SetActive(false);
                var fit=View(cameraRoot,"Overview_DIAGNOSTIC_177_5m",overview.target,177.5f,30f,layout);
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
