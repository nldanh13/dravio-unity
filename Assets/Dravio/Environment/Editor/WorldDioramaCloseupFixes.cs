using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Dravio.EnvironmentArt.EditorTools
{
    // Phase 3.1 close-up review fixes for the isolated diorama preview. Runs once on the open preview scene
    // after "Apply Phase 3 Modular Assets"; one Undo group; never edits WorldDiorama data files.
    public static partial class WorldDioramaSilhouettePreviewBuilder
    {
        const string CloseupMarker="Phase3_CloseupFixes";
        const string CaptureFolder="Captures/Diorama";

        [MenuItem("Dravio/Công cụ/Worlds/Apply Close-up Fixes (Phase 3.1)")]
        public static void ApplyCloseupFixes()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode || scene.path!=ScenePath || SceneManager.sceneCount!=1)
            { Debug.LogWarning("Dravio 3.1: open the reframed diorama preview in Edit Mode first."); return; }
            var roots=scene.GetRootGameObjects();
            Transform RootOf(string name)=>Array.Find(roots,g=>g.name==name)?.transform;
            var meadow=RootOf("03_Zone1_OriginMeadow");
            var aquatic=RootOf("04_Zone2_AquaticAbyss");
            var sky=RootOf("05_Zone3_SkyAstral");
            var ruins=RootOf("06_Zone4_RuinedPlateau");
            var rig=RootOf("02_Camera_Rig");
            var lighting=RootOf("01_Lighting_And_Sky");
            var modules=meadow!=null?meadow.Find("Phase3_Modules"):null;
            var finish=modules!=null?modules.Find("MeadowFinish"):null;
            if(meadow==null || aquatic==null || sky==null || rig==null || lighting==null || finish==null)
            { Debug.LogWarning("Dravio 3.1: run Dravio > Công cụ > Worlds > Apply Phase 3 Modular Assets first."); return; }
            if(meadow.Find(CloseupMarker)!=null)
            { Debug.Log("Dravio 3.1: close-up fixes already applied (Undo or delete "+CloseupMarker+" to re-run)."); return; }
            if(!AssetDatabase.IsValidFolder(FinishFolder)) AssetDatabase.CreateFolder(Folder,"Phase3Finish");

            var landmarks=meadow.Find("Landmarks");
            var plateau=meadow.Find("Main_Plateau");
            if(landmarks==null || plateau==null) throw new InvalidDataException("Meadow landmarks or Main_Plateau missing");
            var report=new List<string>();
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Diorama close-up fixes 3.1");
            MeshCollider probe=null;
            try
            {
                var marker=Child(meadow,CloseupMarker,Vector3.zero);
                Undo.RegisterCreatedObjectUndo(marker.gameObject,"Close-up fixes");
                // Temporary collider so new props sit exactly on the grass cap (removed in finally).
                probe=plateau.gameObject.AddComponent<MeshCollider>();
                probe.sharedMesh=plateau.GetComponent<MeshFilter>().sharedMesh;
                Physics.SyncTransforms();
                float Ground(float x,float z,float fallback=0f)
                {
                    var ray=new Ray(new Vector3(x,40f,z),Vector3.down);
                    return probe.Raycast(ray,out var hit,120f)?hit.point.y:fallback;
                }
                bool IsInstanceOf(Transform t,string file)
                {
                    string path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
                    return path!=null && path.EndsWith("/"+file,StringComparison.Ordinal) && PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject)==t.gameObject;
                }
                void Hide(GameObject go,string why){Undo.RecordObject(go,why);go.SetActive(false);}
                GameObject AddPrefab(string path,Vector3 foot,float height,float yaw)
                {
                    var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if(asset==null) throw new FileNotFoundException(path);
                    var obj=(GameObject)PrefabUtility.InstantiatePrefab(asset,scene);
                    Undo.RegisterCreatedObjectUndo(obj,"Close-up prop");
                    obj.transform.SetParent(marker,false);
                    obj.transform.Rotate(Vector3.up,yaw,Space.World);
                    obj.transform.localScale*=height/Mathf.Max(.001f,VisibleBounds(obj).size.y);
                    var b=VisibleBounds(obj);
                    obj.transform.position+=foot-new Vector3(b.center.x,b.min.y,b.center.z);
                    return obj;
                }

                // ---- 1. Shadows: every solid prop casts and receives; the camera rig lifts the shadow distance.
                int shadowed=0;
                foreach(var root in new[]{meadow,aquatic,sky,ruins,RootOf("09_Dragons_And_Navigation_PLACEHOLDERS")})
                {
                    if(root==null) continue;
                    foreach(var r in root.GetComponentsInChildren<Renderer>(true))
                    {
                        if(!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                        string n=r.name;
                        bool fluid=n.Contains("PROXY") || n.Contains("Water") || n.StartsWith("Lotus_") || r.sharedMaterials.Any(m=>m!=null && m.shader!=null &&
                            (m.shader.name.Contains("Water") || m.shader.name.Contains("Cloud") || m.shader.name.Contains("Waterfall")));
                        Undo.RecordObject(r,"Shadows");
                        r.shadowCastingMode=fluid?ShadowCastingMode.Off:ShadowCastingMode.On;
                        r.receiveShadows=true;
                        shadowed++;
                    }
                }
                foreach(var cam in rig.GetComponentsInChildren<Camera>(true))
                    if(cam.GetComponent<DioramaShadowRange>()==null) Undo.AddComponent<DioramaShadowRange>(cam.gameObject);
                var sunT=lighting.Find("Sun_DirectionalLight");
                if(sunT!=null)
                {
                    var sun=sunT.GetComponent<Light>();
                    Undo.RecordObject(sun,"Soft sun shadows");
                    sun.shadows=LightShadows.Soft; sun.shadowStrength=.72f; sun.shadowBias=.05f; sun.shadowNormalBias=.4f;
                }
                report.Add($"shadows on {shadowed} renderers, shadow range on {rig.GetComponentsInChildren<Camera>(true).Length} cameras");

                // ---- 2a. Fence segments (and their flower patch) that landed in the lotus pond.
                var pond=landmarks.Find("LM_LotusPond");
                Vector3 pc=pond.position;
                bool InPond(Vector3 p,float pad)=>Sq((p.x-pc.x)/(5.2f+pad))+Sq((p.z-pc.z)/(4.35f+pad))<=1f;
                int removed=0;
                foreach(Transform t in finish)
                {
                    if(!t.gameObject.activeSelf) continue;
                    bool fence=IsInstanceOf(t,"Diorama_MeadowFence.fbx");
                    bool flower=IsInstanceOf(t,"SM_ENV_Flower_Patch_Gold.prefab") || IsInstanceOf(t,"SM_ENV_Flower_Patch_Pink.prefab");
                    if((fence || flower) && InPond(VisibleBounds(t.gameObject).center,1.1f)){Hide(t.gameObject,"Fence out of pond");removed++;}
                }
                report.Add($"pond: {removed} fence/flower pieces removed");

                // ---- 2b. Red Emberling stands beside the nest, never on the eggs.
                var nestT=landmarks.Find("LM_DragonNest");
                Vector3 nest=nestT.position;
                Transform red=null;
                foreach(Transform t in modules) if(IsInstanceOf(t,"EmberlingLivingVisual.prefab")){red=t;break;}
                Transform blue=null;
                foreach(Transform t in finish) if(IsInstanceOf(t,"DRG_droplet_Unstaged_LODs.fbx")){blue=t;break;}
                if(red!=null)
                {
                    Undo.RecordObject(red,"Emberling beside nest");
                    var rb=VisibleBounds(red.gameObject);
                    float reach=Mathf.Max(rb.extents.x,rb.extents.z);
                    // North-west of the ring (stones r=1.68 + 0.45), away from the blue hatchling on the east side.
                    var dir=new Vector3(-.55f,0,.83f).normalized;
                    var spot=nest+dir*(2.13f+.45f+reach);
                    spot.y=Ground(spot.x,spot.z,nest.y);
                    red.position+=spot-new Vector3(rb.center.x,rb.min.y,rb.center.z);
                    var look=Vector3.ProjectOnPlane(nest-red.position,Vector3.up);
                    if(look.sqrMagnitude>.01f) red.rotation=Quaternion.LookRotation(look);
                    if(blue!=null)
                    {
                        Undo.RecordObject(blue,"Hatchling faces Emberling");
                        var toRed=Vector3.ProjectOnPlane(red.position-blue.position,Vector3.up);
                        if(toRed.sqrMagnitude>.01f) blue.rotation=Quaternion.LookRotation(toRed);
                    }
                    report.Add($"Emberling moved to {spot} (clear of the egg ring)");
                }
                else report.Add("Emberling instance not found (skipped)");

                // ---- 2c. Rocks poking through habitat plots are lowered under the plot base.
                int lowered=0;
                var plots=new List<Transform>();
                foreach(var zone in new[]{meadow,aquatic,sky})
                {
                    var holder=zone.Find("HabitatPlots_PREVIEW_ONLY");
                    if(holder!=null) foreach(Transform p in holder) plots.Add(p);
                }
                var rocks=new List<Transform>();
                foreach(Transform t in modules) if(t.gameObject.activeSelf && IsInstanceOf(t,"SM_ENV_Rock_Warm_Stack.prefab")) rocks.Add(t);
                foreach(Transform t in aquatic) if(t.gameObject.activeSelf && t.name=="TerraceBedrock") rocks.Add(t);
                foreach(var rock in rocks)
                {
                    var b=VisibleBounds(rock.gameObject);
                    foreach(var plot in plots)
                    {
                        float half=plot.Find("PlotBase")!=null?plot.Find("PlotBase").localScale.x*.5f+.6f:3.6f;
                        float baseY=plot.position.y;
                        if(b.max.y<=baseY-.05f || !RectOverlaps(plot,half,b)) continue;
                        Undo.RecordObject(rock,"Rock under plot");
                        rock.position+=Vector3.down*(b.max.y-(baseY-.35f));
                        lowered++;
                        b=VisibleBounds(rock.gameObject);
                    }
                }
                report.Add($"rocks lowered under plots: {lowered}");

                // ---- 3. No dark seam: plot support slabs use their cap material on the sides too.
                int seams=0;
                foreach(var zone in new[]{meadow,aquatic,sky})
                foreach(Transform t in zone)
                {
                    if(!t.name.EndsWith("_Support",StringComparison.Ordinal)) continue;
                    var r=t.GetComponent<MeshRenderer>();
                    if(r==null) continue;
                    var mats=r.sharedMaterials;
                    if(mats.Length<2 || mats[0]==null) continue;
                    Undo.RecordObject(r,"Seamless support");
                    for(int i=1;i<mats.Length;i++) mats[i]=mats[0];
                    r.sharedMaterials=mats;
                    seams++;
                }
                foreach(var plot in plots)
                {
                    var pb=plot.Find("PlotBase");
                    var surface=plot.Find("PlotSurface");
                    if(pb==null || surface==null) continue;
                    // The 0.32 m base box shows as a dark lip under the sand; give it the sand material.
                    var r=pb.GetComponent<MeshRenderer>();
                    Undo.RecordObject(r,"Seamless plot base");
                    r.sharedMaterial=surface.GetComponent<MeshRenderer>().sharedMaterial;
                }
                report.Add($"seams removed on {seams} supports and {plots.Count} plot bases");

                // ---- 4a. Cherry blossom becomes the meadow's ancient tree (1.7x), crowding trees step aside.
                var cherryT=landmarks.Find("LM_CherryBlossom");
                Transform cherry=null;float best=2.5f;
                var canopies=new List<Transform>();
                foreach(var holder in new[]{finish,modules})
                foreach(Transform t in holder)
                {
                    if(!t.gameObject.activeSelf || !IsInstanceOf(t,"Diorama_Canopy.fbx")) continue;
                    float d=Vector2.Distance(new Vector2(t.position.x,t.position.z),new Vector2(cherryT.position.x,cherryT.position.z));
                    if(holder==finish && d<best){best=d;cherry=t;}
                    canopies.Add(t);
                }
                if(cherry!=null)
                {
                    Undo.RecordObject(cherry,"Ancient cherry");
                    var cb=VisibleBounds(cherry.gameObject);
                    var foot=new Vector3(cb.center.x,cb.min.y,cb.center.z);
                    cherry.localScale*=1.7f;
                    var nb=VisibleBounds(cherry.gameObject);
                    cherry.position+=foot-new Vector3(nb.center.x,nb.min.y,nb.center.z);
                    float crown=Mathf.Max(nb.extents.x,nb.extents.z);
                    int moved=0;
                    foreach(var other in canopies)
                    {
                        if(other==cherry) continue;
                        float d=Vector2.Distance(new Vector2(other.position.x,other.position.z),new Vector2(foot.x,foot.z));
                        if(d<crown+1f){Hide(other.gameObject,"Room for the ancient cherry");moved++;}
                    }
                    report.Add($"cherry scaled 1.7x (crown radius {crown:0.0} m), {moved} crowding trees hidden");
                }
                else report.Add("cherry canopy not found (skipped)");

                // ---- 4b. The square pier becomes a short arched timber bridge with posts and rails.
                var pier=pond.Find("Pier");
                if(pier!=null && pier.gameObject.activeSelf)
                {
                    var timber=pier.GetComponent<MeshRenderer>().sharedMaterial;
                    var post=Paint("BridgePost","#6E4528");
                    Hide(pier.gameObject,"Pier becomes bridge");
                    var rim13=pond.Find("Rim_13");
                    if(rim13!=null) Hide(rim13.gameObject,"Bridge landing");
                    var bridge=Child(marker,"LotusBridge",Vector3.zero);
                    bridge.position=pc; // pond-local frame
                    const float x0=2.2f,x1=6.9f,z=-1.1f,width=1.2f,deckY=1.02f,archRise=.32f;
                    float DeckAt(float x)=>deckY+archRise*Mathf.Sin(Mathf.PI*Mathf.InverseLerp(x0,x1,x));
                    const int planks=7;
                    float step=(x1-x0)/planks;
                    for(int i=0;i<planks;i++)
                    {
                        float xa=x0+i*step,xb=xa+step,xm=(xa+xb)*.5f;
                        var plank=Box(bridge,"Plank_"+i,new Vector3(xm,DeckAt(xm),z),new Vector3(step*.94f,.11f,width),timber);
                        plank.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(DeckAt(xb)-DeckAt(xa),step)*Mathf.Rad2Deg);
                    }
                    var tops=new List<Vector3>[2]{new List<Vector3>(),new List<Vector3>()};
                    foreach(float t in new[]{0f,.34f,.66f,1f})
                    {
                        float x=Mathf.Lerp(x0+.15f,x1-.15f,t);
                        for(int s=0;s<2;s++)
                        {
                            float zz=z+(s==0?-1:1)*(width*.5f-.06f);
                            float top=DeckAt(x)+.72f,bottom=.55f;
                            Box(bridge,"Post",new Vector3(x,(top+bottom)*.5f,zz),new Vector3(.13f,top-bottom,.13f),post);
                            tops[s].Add(new Vector3(x,top-.05f,zz));
                        }
                    }
                    for(int s=0;s<2;s++)
                    for(int i=1;i<tops[s].Count;i++)
                    {
                        var a=tops[s][i-1];var b=tops[s][i];
                        foreach(float h in new[]{0f,-.33f})
                        {
                            var rail=Box(bridge,"Rail",(a+b)*.5f+Vector3.up*h,new Vector3(Vector3.Distance(a,b)+.12f,.08f,.08f),post);
                            rail.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg);
                        }
                    }
                    foreach(var r in bridge.GetComponentsInChildren<MeshRenderer>()){r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;}
                    report.Add("pier replaced by arched bridge (7 planks, 8 posts, 2 rails per side)");
                }

                // ---- 5a. Grass colour variation on the meadow and plot-support caps.
                var grass=plateau.GetComponent<MeshRenderer>().sharedMaterials[0];
                if(grass!=null && grass.HasProperty("_ColorNoiseStrength"))
                {
                    Undo.RecordObject(grass,"Grass variation");
                    grass.SetFloat("_ColorNoiseStrength",.55f);
                    grass.SetFloat("_ColorNoiseScale",.07f);
                    grass.SetColor("_ColorNoiseWarm",Hex("#B9CF52"));
                    grass.SetColor("_ColorNoiseCool",Hex("#5FA05A"));
                    EditorUtility.SetDirty(grass);
                    report.Add("grass colour variation on "+grass.name);
                }
                else report.Add("grass material has no _ColorNoiseStrength (shader not reimported?) — skipped");

                // ---- 5b. Stepping stones from the Sun Arch to the meadow centre, and small wildflower clumps.
                var stone=Paint("SteppingStone","#CDBFA6");
                var arch=landmarks.Find("LM_SunArchway").position;
                var from=new Vector3(arch.x,0,arch.z-1.9f);
                var to=new Vector3(.5f,0,2.5f);
                var path=Child(marker,"SunArch_SteppingStones",Vector3.zero);
                const int stones=8;
                for(int i=0;i<stones;i++)
                {
                    float t=i/(stones-1f);
                    var p=Vector3.Lerp(from,to,t);
                    var side=Vector3.Cross(Vector3.up,(to-from).normalized);
                    p+=side*(.38f*Mathf.Sin(i*1.9f))+side*(1.1f*Mathf.Sin(t*Mathf.PI));
                    p.y=Ground(p.x,p.z,0f)+.02f;
                    var s=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Object.DestroyImmediate(s.GetComponent<Collider>());
                    SceneManager.MoveGameObjectToScene(s,scene);
                    s.name="SteppingStone_"+i;
                    s.transform.SetParent(path,false);
                    s.transform.SetPositionAndRotation(p,Quaternion.Euler(0,i*47f,0));
                    float size=.78f+.16f*Mathf.Sin(i*2.3f);
                    s.transform.localScale=new Vector3(size,.05f,size*.82f);
                    var sr=s.GetComponent<MeshRenderer>();
                    sr.sharedMaterial=stone;sr.shadowCastingMode=ShadowCastingMode.Off;sr.receiveShadows=true;
                }
                var flowerSpots=new[]{new Vector2(-1.5f,7f),new Vector2(7.5f,5.5f),new Vector2(-9f,2.5f),new Vector2(1.5f,-3.5f),
                    new Vector2(-8.5f,-1f),new Vector2(5.5f,1f),new Vector2(-3f,4f),new Vector2(9.5f,9.5f)};
                int flowers=0;
                for(int i=0;i<flowerSpots.Length;i++)
                {
                    var q=flowerSpots[i];
                    if(InPond(new Vector3(q.x,0,q.y),1f)) continue;
                    var foot=new Vector3(q.x,Ground(q.x,q.y,0f),q.y);
                    AddPrefab(Env+"Prefabs/SM_ENV_Flower_Patch_"+(i%2==0?"Pink":"Gold")+".prefab",foot,.34f+.06f*(i%3),i*53f);
                    flowers++;
                }
                report.Add($"{stones} stepping stones, {flowers} wildflower clumps");

                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                Undo.CollapseUndoOperations(group);
                Debug.Log("Dravio 3.1 close-up fixes applied:\n - "+string.Join("\n - ",report)+
                          "\nSave the scene (Ctrl+S), then Dravio > Công cụ > Worlds > Capture Overview + Meadow.");
            }
            catch
            {
                if(probe!=null){Object.DestroyImmediate(probe);probe=null;}
                Undo.RevertAllDownToGroup(group);
                throw;
            }
            finally
            {
                if(probe!=null) Object.DestroyImmediate(probe);
            }
        }

        static float Sq(float v)=>v*v;

        /// <summary>True when the world-space bounds touch the plot square (centre, yaw, half side) in XZ.</summary>
        static bool RectOverlaps(Transform plot,float half,Bounds b)
        {
            // Separating-axis test between the plot's rotated square and the bounds' XZ rectangle.
            var c=new Vector2(plot.position.x,plot.position.z);
            float yaw=plot.eulerAngles.y*Mathf.Deg2Rad;
            var ax=new Vector2(Mathf.Cos(yaw),-Mathf.Sin(yaw));var az=new Vector2(Mathf.Sin(yaw),Mathf.Cos(yaw));
            var rc=new Vector2(b.center.x,b.center.z);var re=new Vector2(b.extents.x,b.extents.z);
            foreach(var axis in new[]{ax,az,Vector2.right,Vector2.up})
            {
                float plotR=half*(Mathf.Abs(Vector2.Dot(ax,axis))+Mathf.Abs(Vector2.Dot(az,axis)));
                float rectR=re.x*Mathf.Abs(axis.x)+re.y*Mathf.Abs(axis.y);
                if(Mathf.Abs(Vector2.Dot(rc-c,axis))>plotR+rectR) return false;
            }
            return true;
        }

        [MenuItem("Dravio/Công cụ/Worlds/Capture Overview + Meadow")]
        public static void CaptureOverviewAndMeadow()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=ScenePath){Debug.LogWarning("Dravio capture: open the reframed diorama preview first.");return;}
            var rig=Array.Find(scene.GetRootGameObjects(),g=>g.name=="02_Camera_Rig");
            var cam=rig!=null?rig.transform.Find("Overview_Diorama")?.GetComponent<Camera>():null;
            if(cam==null){Debug.LogWarning("Dravio capture: Overview_Diorama camera missing.");return;}
            Directory.CreateDirectory(CaptureFolder);
            var saved=(cam.transform.position,cam.transform.rotation,cam.fieldOfView,cam.nearClipPlane,cam.farClipPlane);
            var written=new List<string>();
            try
            {
                foreach(var anchor in new[]{DioramaAnchor.Overview,DioramaAnchor.Meadow})
                {
                    var pose=DioramaCameraMath.PoseOf(anchor);var p=pose.Position;
                    cam.transform.SetPositionAndRotation(new Vector3(p.X,p.Y,p.Z),Quaternion.Euler(pose.Pitch,pose.Yaw,0));
                    cam.fieldOfView=pose.Fov;cam.nearClipPlane=DioramaCameraMath.NearClip;cam.farClipPlane=DioramaCameraMath.FarClip;
                    string file=Path.Combine(CaptureFolder,"Dravio_"+anchor+"_FOV"+pose.Fov.ToString("0")+".png");
                    if(RenderToPng(cam,file,1920,1080)) written.Add(Path.GetFullPath(file));
                }
            }
            finally
            {
                cam.transform.SetPositionAndRotation(saved.position,saved.rotation);
                cam.fieldOfView=saved.fieldOfView;cam.nearClipPlane=saved.nearClipPlane;cam.farClipPlane=saved.farClipPlane;
            }
            if(written.Count>0){Debug.Log("Dravio capture saved:\n"+string.Join("\n",written));EditorUtility.RevealInFinder(written[0]);}
        }

        static bool RenderToPng(Camera cam,string file,int width,int height)
        {
            var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;
            try
            {
                var request=new RenderPipeline.StandardRequest{destination=rt};
                if(!RenderPipeline.SupportsRenderRequest(cam,request))
                {Debug.LogWarning("Dravio capture: render requests unsupported; use Play mode + Capture Reframed Game View.");return false;}
                RenderPipeline.SubmitRenderRequest(cam,request);
                RenderTexture.active=rt;
                var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
                tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();
                File.WriteAllBytes(file,tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                return true;
            }
            finally
            {
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(rt);
            }
        }
    }
}
