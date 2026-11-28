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
    public static class WorldDioramaSilhouettePreviewBuilder
    {
        const string DataPath = "Assets/Dravio/Environment/WorldDiorama/Phase1Layout.json";
        const string Folder = "Assets/Dravio/Environment/Previews/WorldDiorama_Phase1c";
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

        // Apply only to the already generated, isolated preview. Original URP Lit
        // materials and flat meshes are preserved; new assets live in a subfolder.
        [MenuItem("Dravio/Worlds/Apply Phase 2 Materials to Diorama Preview")]
        public static void ApplyPhase2()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || SceneManager.sceneCount != 1)
            { Debug.LogError("Open the isolated WorldDiorama_SilhouettePreview scene first."); return; }
            var surface = Shader.Find("Dravio/Diorama/Stylized Surface");
            var foliage = Shader.Find("Dravio/Diorama/Stylized Foliage");
            var water = Shader.Find("Dravio/Diorama/Stylized Water");
            var crystal = Shader.Find("Dravio/Diorama/Stylized Crystal");
            var cloud = Shader.Find("Dravio/Diorama/Stylized Cloud");
            var sky = Shader.Find("Dravio/Diorama/Dual Sky");
            foreach (var shader in new[]{surface,foliage,water,crystal,cloud,sky})
            if (shader == null || ShaderUtil.ShaderHasError(shader))
            { Debug.LogError("Phase 2 shader missing or has import errors; no assignments made."); return; }
            var terrainAsset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Dravio/Environment/WorldDiorama/Phase1bTerrain.json");
            if (terrainAsset == null) throw new InvalidDataException("Missing terrain data");
            var terrain = JsonUtility.FromJson<TerrainData>(terrainAsset.text);
            if (terrain == null || terrain.meshes == null || terrain.meshes.Length != 21)
                throw new InvalidDataException("Unexpected terrain data");
            const string candidate = Folder + "/Phase2";
            if (!AssetDatabase.IsValidFolder(candidate)) AssetDatabase.CreateFolder(Folder, "Phase2");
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
                        if (old.name == "Greybox_CloudOpaque") continue; // giant opaque plane stays disabled
                        if (!path.StartsWith(Folder + "/",StringComparison.Ordinal) ||
                            path.StartsWith(candidate + "/",StringComparison.Ordinal) ||
                            Path.GetDirectoryName(path).Replace('\\','/') != Folder ||
                            (!old.name.StartsWith("Greybox_") && !old.name.StartsWith("Proxy_"))) continue;
                        if (!replacements.TryGetValue(old,out var next))
                        {
                            var target = old.name == "Greybox_Cherry" ? foliage :
                                         old.name == "Greybox_WaterOpaque" ? water :
                                         old.name == "Greybox_Crystal" ? crystal : surface;
                            string suffix = target == crystal ? "_P2Crystal" : "_P2";
                            string dst = candidate + "/" + old.name + suffix + ".mat";
                            next = AssetDatabase.LoadAssetAtPath<Material>(dst);
                            if (next == null)
                            {
                                next = new Material(target) { name = old.name + suffix };
                                next.SetColor("_BaseColor",old.GetColor("_BaseColor"));
                                next.SetColor("_AmbientFloor",Hex("#A7B5C9"));
                                next.SetColor("_ShadowTint",Hex("#A9B8D7"));
                                next.SetFloat("_AmbientStrength",.72f);
                                next.SetFloat("_RampSoftness",.48f);
                                next.SetFloat("_VertexAO",0);
                                next.SetFloat("_GroundDetail",old.name.Contains("Grass") ? .18f : .10f);
                                next.SetFloat("_RimStrength",.035f);
                                next.SetFloat("_WindStrength",0); // existing primitives have no authored wind weights
                                if (target == crystal) { next.SetFloat("_CrystalGlow",.65f); next.SetFloat("_CrystalEdge",.28f); }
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
                                { j=vertices.Count; vertices.Add(src.vertices[k]); map.Add(k,j); }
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
            var overview = rig.transform.Find("Overview_DIAGNOSTIC_147m");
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
                var skybox = cam.GetComponent<Skybox>();
                if(skybox==null) skybox=Undo.AddComponent<Skybox>(cam.gameObject);
                Undo.RecordObject(skybox,"Diorama skybox"); skybox.material=skyMat;
                Undo.RecordObject(cam,"Diorama sky clear"); cam.clearFlags=CameraClearFlags.Skybox;
            }
            // Three static distant cloud cards, deliberately behind the overview
            // terrain. No cloud plane across the playable or abyss regions.
            if(vista.transform.Find("Phase2_CloudVista")==null)
            {
                var bank=new GameObject("Phase2_CloudVista");
                Undo.RegisterCreatedObjectUndo(bank,"Diorama cloud bank");
                Undo.SetTransformParent(bank.transform,vista.transform,"Diorama cloud bank parent");
                var q=overview.rotation;
                var centre=overview.position+overview.forward*222f;
                var offsets=new[]{new Vector3(-55,-24,0),new Vector3(0,-39,0),new Vector3(55,-27,0)};
                var widths=new[]{48f,62f,48f};
                for(int i=0;i<offsets.Length;i++)
                {
                    var card=GameObject.CreatePrimitive(PrimitiveType.Quad);
                    card.name="CloudBank_"+i;
                    Object.DestroyImmediate(card.GetComponent<Collider>());
                    Undo.RegisterCreatedObjectUndo(card,"Diorama cloud card");
                    Undo.SetTransformParent(card.transform,bank.transform,"Diorama cloud card parent");
                    card.transform.SetPositionAndRotation(centre+q*offsets[i],q);
                    card.transform.localScale=new Vector3(widths[i],24f,1f);
                    var renderer=card.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial=cloudMat;
                    renderer.shadowCastingMode=ShadowCastingMode.Off;
                    renderer.receiveShadows=false;
                }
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


        // Phase 3: reuse authored static art, not new greybox shapes. Copy only
        // transforms and mesh renderer data, never prefab scripts/colliders.
        [MenuItem("Dravio/Worlds/Apply Existing 3D Art to Diorama Preview")]
        public static void ApplyExistingArt()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=ScenePath || SceneManager.sceneCount!=1)
            { Debug.LogError("Open the isolated Diorama preview first."); return; }
            var asset=AssetDatabase.LoadAssetAtPath<TextAsset>(DataPath);
            if(asset==null) throw new InvalidDataException("Layout missing");
            var layout=JsonUtility.FromJson<Layout>(asset.text); Check(layout);
            const string env="Assets/Dravio/Environment/";
            var specs=new[]{
                (id:"LM_SunArchway",path:env+"Prefabs/SM_ENV_Gate_Ancient.prefab",kind:"arch"),
                (id:"LM_CherryBlossom",path:env+"Zones/Sky/Prefabs/SM_ENV_Sky_Tree_Blossom.prefab",kind:"all"),
                (id:"LM_AstralPortal",path:env+"Zones/Sky/Prefabs/SM_ENV_Sky_Gate.prefab",kind:"arch"),
                (id:"LM_CrystalShrine",path:env+"Zones/Ocean/Prefabs/SM_ENV_Ocean_Crystal_Cool.prefab",kind:"crystal"),
                (id:"LM_CoralSanctuary",path:env+"Zones/Ocean/Prefabs/SM_ENV_Ocean_Coral_Branch.prefab",kind:"coral")
            };
            var roots=scene.GetRootGameObjects();
            Undo.IncrementCurrentGroup(); int undo=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Reuse existing diorama art");
            int applied=0,held=0;
            foreach(var spec in specs)
            {
                var e=Array.Find(layout.landmarks,l=>l.id==spec.id);
                var zone=Array.Find(roots,o=>o.name.StartsWith((e.zone+2).ToString("00")+"_Zone"+e.zone+"_"));
                var anchor=zone==null?null:zone.transform.Find("Landmarks/"+e.id);
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(spec.path);
                if(anchor==null||prefab==null){held++;Debug.LogWarning("Art reuse held: "+spec.id);continue;}
                var selected=new System.Collections.Generic.List<Transform>();
                foreach(Transform child in anchor)
                {
                    if(!child.gameObject.activeSelf||child.name.StartsWith("Phase3_"))continue;
                    bool take=spec.kind=="all"||spec.kind=="arch"&&(child.name.StartsWith("Pier_")||child.name.StartsWith("Arch_"))||
                        spec.kind=="crystal"&&child.name.StartsWith("Crystal")||spec.kind=="coral"&&child.name.StartsWith("CoralCluster_");
                    if(take)selected.Add(child);
                }
                if(selected.Count==0)continue; // repeat application is harmless
                if(spec.kind=="coral")
                {
                    foreach(var part in selected)
                        if(TryReplaceArt(anchor,new[]{part},prefab,"Phase3_"+part.name,layout))applied++;else held++;
                }
                else if(TryReplaceArt(anchor,selected.ToArray(),prefab,"Phase3_"+spec.kind,layout))applied++;else held++;
            }
            Undo.CollapseUndoOperations(undo);
            if(applied>0)EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"Existing 3D art: {applied} replacements, {held} held. Inspect Game View; Undo restores proxies. No scene auto-save.");
        }

        static bool TryReplaceArt(Transform parent,Transform[] proxies,GameObject prefab,string name,Layout layout)
        {
            if(parent.Find(name)!=null)return false;
            if(!ArtBounds(proxies,out var target))return false;
            GameObject holder=null;
            try
            {
                holder=new GameObject(name);
                SceneManager.MoveGameObjectToScene(holder,parent.gameObject.scene);
                holder.transform.SetParent(parent,false);
                CopyStaticArt(prefab.transform,holder.transform);
                if(!ArtBounds(new[]{holder.transform},out var original))throw new InvalidDataException("No usable static renderer");
                // Uniform scaling preserves authored proportions. Fit inside the
                // existing proxy group, align the horizontal centre and base.
                float scale=.96f*Mathf.Min(target.size.x/original.size.x,target.size.y/original.size.y,target.size.z/original.size.z);
                if(!float.IsFinite(scale)||scale<=0)throw new InvalidDataException("Invalid scale");
                holder.transform.localScale=Vector3.one*scale;
                if(!ArtBounds(new[]{holder.transform},out var scaled))throw new InvalidDataException("Invalid scaled bounds");
                holder.transform.position+=new Vector3(target.center.x-scaled.center.x,target.min.y-scaled.min.y,target.center.z-scaled.center.z);
                if(!ArtBounds(new[]{holder.transform},out var fitted)||!target.Contains(fitted.min)||!target.Contains(fitted.max))
                    throw new InvalidDataException("Outside original proxy bounds");
                foreach(var plot in layout.plots)
                {
                    if(fitted.max.y<=plot.position.y-.01f||fitted.min.y>=plot.position.y+plot.size.y+2f)continue;
                    var inv=Quaternion.Inverse(Quaternion.Euler(0,plot.yaw,0));
                    float minX=float.PositiveInfinity,minZ=float.PositiveInfinity,maxX=float.NegativeInfinity,maxZ=float.NegativeInfinity;
                    foreach(float x in new[]{fitted.min.x,fitted.max.x})
                    foreach(float z in new[]{fitted.min.z,fitted.max.z})
                    {
                        var p=inv*(new Vector3(x,plot.position.y,z)-plot.position);
                        minX=Mathf.Min(minX,p.x);maxX=Mathf.Max(maxX,p.x);
                        minZ=Mathf.Min(minZ,p.z);maxZ=Mathf.Max(maxZ,p.z);
                    }
                    if(minX<plot.size.x/2+.15f&&maxX> -plot.size.x/2-.15f&&minZ<plot.size.z/2+.15f&&maxZ> -plot.size.z/2-.15f)
                        throw new InvalidDataException("Possible plot conflict: "+plot.id);
                }
                Undo.RegisterCreatedObjectUndo(holder,"Reuse authored static mesh");
                foreach(var p in proxies)
                { Undo.RecordObject(p.gameObject,"Hide replaced proxy");p.gameObject.SetActive(false); }
                return true;
            }
            catch(Exception ex)
            {
                if(holder!=null)Object.DestroyImmediate(holder);
                Debug.LogWarning("Art reuse held: "+parent.name+"/"+name+" — "+ex.Message);
                return false;
            }
        }
        static bool ArtBounds(Transform[] roots,out Bounds result)
        {
            result=default;bool any=false;
            foreach(var root in roots)foreach(var r in root.GetComponentsInChildren<MeshRenderer>(false))
            {
                if(!r.enabled)continue;
                if(any)result.Encapsulate(r.bounds);else{result=r.bounds;any=true;}
            }
            return any&&result.size.x>1e-5f&&result.size.y>1e-5f&&result.size.z>1e-5f;
        }
        static void CopyStaticArt(Transform source,Transform parent)
        {
            if(!source.gameObject.activeSelf)return;
            var t=Child(parent,source.name,source.localPosition);
            t.localRotation=source.localRotation;t.localScale=source.localScale;
            var mf=source.GetComponent<MeshFilter>();var mr=source.GetComponent<MeshRenderer>();
            if(mf!=null&&mr!=null&&mr.enabled)
            {
                var mesh=mf.sharedMesh;var mats=mr.sharedMaterials;
                if(mesh==null||mats.Length!=mesh.subMeshCount)throw new InvalidDataException("Mesh/material slot mismatch");
                foreach(var m in mats)if(m==null||m.shader==null||!m.shader.isSupported||ShaderUtil.ShaderHasError(m.shader))
                    throw new InvalidDataException("Missing or unsupported source material");
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterials=mats;
                r.shadowCastingMode=mr.shadowCastingMode;r.receiveShadows=mr.receiveShadows;
            }
            foreach(Transform child in source)CopyStaticArt(child,t);
        }

        [MenuItem("Dravio/Worlds/Create Diorama Phase 1c Silhouette Preview")]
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
                // Thin opaque waterfall placeholders; flow/foam deferred to shader phase.
                Box(zones[0],"Lotus_Waterfall_PROXY",new Vector3(9.5f,-4,-12.9f),new Vector3(3.2f,7.2f,.32f),water);
                Box(zones[1],"Cascade_01_PROXY",new Vector3(-29,-5.85f,-10),new Vector3(3.6f,5.3f,.32f),water);
                Box(zones[1],"Cascade_02_PROXY",new Vector3(-31,-12.5f,-19),new Vector3(3.6f,8,.32f),water);
                Box(zones[1],"Cascade_03_PROXY",new Vector3(-28,-17.8f,-28),new Vector3(2.8f,2.6f,.32f),water);
                Box(zones[2],"Twin_Bridge_PROXY",new Vector3(32,16.3f,28),new Vector3(4.5f,.6f,2.6f),ivory);
                Box(zones[2],"Twin_Waterfall_PROXY",new Vector3(32,9.6f,26.6f),new Vector3(1.8f,13.4f,.32f),water);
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
