using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Dravio.EnvironmentArt.EditorTools
{
    // Phase 3.2: the remaining DRAVIO_VISUAL_AND_WORLD_SPEC.md section 11 items that the close-up pass (3.1) did not
    // cover: A4 post-processing on every rig camera, B5 warm greenhouse glass, B6 market stall, B7 glowing sun
    // emblem on the arch keystone, B8 natural pond rim, V-notched lotus pads and a shore deck at the bridge end.
    // Runs once on the open preview scene after 3.1; one Undo group; never edits WorldDiorama data files.
    public static partial class WorldDioramaSilhouettePreviewBuilder
    {
        const string SpecPatchMarker="Phase3_SpecPatch_S11";

        /// <summary>Off: the gate model has its own sun relief (see B7).</summary>
        static readonly bool BuildSunEmblem=false;

        [MenuItem("Dravio/Công cụ/Worlds/Apply Spec Section 11 Patch (Phase 3.2)")]
        public static void ApplySpecSection11Patch()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode || scene.path!=ScenePath || SceneManager.sceneCount!=1)
            { Debug.LogWarning("Dravio 3.2: open the reframed diorama preview in Edit Mode first."); return; }
            var roots=scene.GetRootGameObjects();
            Transform RootOf(string name)=>Array.Find(roots,g=>g.name==name)?.transform;
            var meadow=RootOf("03_Zone1_OriginMeadow");
            var rig=RootOf("02_Camera_Rig");
            var closeup=meadow!=null?meadow.Find(CloseupMarker):null;
            if(meadow==null || rig==null || closeup==null)
            { Debug.LogWarning("Dravio 3.2: run Dravio > Công cụ > Worlds > Apply Close-up Fixes (Phase 3.1) first."); return; }
            if(meadow.Find(SpecPatchMarker)!=null)
            { Debug.Log("Dravio 3.2: spec patch already applied (Undo or delete "+SpecPatchMarker+" to re-run)."); return; }
            if(!AssetDatabase.IsValidFolder(FinishFolder)) AssetDatabase.CreateFolder(Folder,"Phase3Finish");
            var landmarks=meadow.Find("Landmarks");
            var plateau=meadow.Find("Main_Plateau");
            var modules=meadow.Find("Phase3_Modules");
            if(landmarks==null || plateau==null) throw new InvalidDataException("Meadow landmarks or Main_Plateau missing");

            var report=new List<string>();
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Diorama spec section 11 patch 3.2");
            MeshCollider probe=null;
            try
            {
                var marker=Child(meadow,SpecPatchMarker,Vector3.zero);
                Undo.RegisterCreatedObjectUndo(marker.gameObject,"Spec patch");
                probe=plateau.gameObject.AddComponent<MeshCollider>();
                probe.sharedMesh=plateau.GetComponent<MeshFilter>().sharedMesh;
                Physics.SyncTransforms();
                float Ground(float x,float z,float fallback=0f)
                {
                    var ray=new Ray(new Vector3(x,40f,z),Vector3.down);
                    return probe.Raycast(ray,out var hit,120f)?hit.point.y:fallback;
                }
                void Hide(GameObject go,string why){Undo.RecordObject(go,why);go.SetActive(false);}
                IEnumerable<Renderer> ActiveRenderersNear(Vector3 at,float radius)
                {
                    foreach(var r in meadow.GetComponentsInChildren<Renderer>(false))
                    {
                        if(!(r is MeshRenderer) || r.transform.IsChildOf(marker)) continue;
                        var c=r.bounds.center;
                        if(new Vector2(c.x-at.x,c.z-at.z).sqrMagnitude<=radius*radius) yield return r;
                    }
                }
                // Toward the diorama camera (yaw -38°) on the ground plane, and the screen-left direction.
                var toCamera=-(Quaternion.Euler(0,DioramaCameraMath.Yaw,0)*Vector3.forward);
                var screenLeft=-(Quaternion.Euler(0,DioramaCameraMath.Yaw,0)*Vector3.right);

                // ---- A4. Post-processing on every rig camera so Bloom lifts the crystals, portal, sun and lanterns.
                int post=0;
                foreach(var cam in rig.GetComponentsInChildren<Camera>(true))
                {
                    var data=cam.GetComponent<UniversalAdditionalCameraData>();
                    if(data==null) data=Undo.AddComponent<UniversalAdditionalCameraData>(cam.gameObject);
                    Undo.RecordObject(data,"Post processing");
                    data.renderPostProcessing=true;
                    Undo.RecordObject(cam,"HDR");
                    cam.allowHDR=true;
                    post++;
                }
                bool hasVolume=Object.FindObjectsByType<Volume>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Any(v=>v.isGlobal && v.sharedProfile!=null);
                report.Add($"post-processing on {post} cameras"+(hasVolume?"":" (no global Volume in the scene: Bloom needs one)"));

                // ---- B7. Glowing sun emblem (#FFD966, HDR 2.0) on the arch keystone, replacing the pale blue block.
                // Retired: the uploaded SM_ENV_Gate_Ancient gate carries its own carved gold sun, and the emissive disc read as a
                // floating white block above it under bloom. Kept behind the flag for the old procedural arch only.
                var archT=landmarks.Find("LM_SunArchway");
                if(archT!=null && BuildSunEmblem)
                {
                    var near=ActiveRenderersNear(archT.position,4f).ToList();
                    if(near.Count>0)
                    {
                        var ab=near[0].bounds;foreach(var r in near) ab.Encapsulate(r.bounds);
                        int hidden=0;
                        foreach(var r in near)
                        {
                            var b=r.bounds;
                            if(b.max.y<ab.max.y-1.4f || b.size.magnitude>2.2f) continue;
                            var m=r.sharedMaterial;
                            if(m==null || !m.HasProperty("_BaseColor")) continue;
                            var c=m.GetColor("_BaseColor");
                            if(c.b>c.r+.04f && c.b>.45f){Hide(r.gameObject,"Sun emblem replaces block");hidden++;}
                        }
                        var sunMat=Paint("SunEmblem","#FFD966","#C88A3A");
                        sunMat.SetTexture("_EmissionMap",Texture2D.whiteTexture);
                        sunMat.SetColor("_EmissionColor",Hex("#FFD966")*2f);
                        if(sunMat.HasProperty("_EmissionPulse")) sunMat.SetFloat("_EmissionPulse",.15f);
                        EditorUtility.SetDirty(sunMat);
                        var emblem=Child(marker,"SunArch_SunEmblem",Vector3.zero);
                        // Keystone: top centre of the arch, pushed to the camera-facing side, facing the camera.
                        var top=new Vector3(ab.center.x,ab.max.y-.55f,ab.center.z)+toCamera*(Mathf.Min(ab.extents.x,ab.extents.z)*.5f+.12f);
                        emblem.SetPositionAndRotation(top,Quaternion.LookRotation(-toCamera));
                        var disc=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        Object.DestroyImmediate(disc.GetComponent<Collider>());
                        SceneManager.MoveGameObjectToScene(disc,scene);
                        disc.name="SunDisc";disc.transform.SetParent(emblem,false);
                        disc.transform.localRotation=Quaternion.Euler(90,0,0);
                        disc.transform.localScale=new Vector3(.9f,.06f,.9f);
                        disc.GetComponent<MeshRenderer>().sharedMaterial=sunMat;
                        for(int i=0;i<8;i++)
                        {
                            var ray=Box(emblem,"SunRay_"+i,Vector3.zero,new Vector3(.12f,.34f,.08f),sunMat);
                            ray.localRotation=Quaternion.Euler(0,0,i*45f);
                            ray.localPosition=ray.localRotation*new Vector3(0,.66f,0);
                        }
                        foreach(var r in emblem.GetComponentsInChildren<MeshRenderer>()){r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;}
                        report.Add($"sun emblem at {top} ({hidden} pale keystone block(s) hidden)");
                    }
                    else report.Add("sun arch renderers not found (emblem skipped)");
                }

                // ---- B8. Natural lotus pond: mixed big/small rim rocks in clusters, V-notched lotus pads, shore deck.
                var pond=landmarks.Find("LM_LotusPond");
                if(pond!=null)
                {
                    var pc=pond.position;
                    int rocks=0,pebbles=0;
                    Material rockMat=null;
                    foreach(Transform t in pond)
                    {
                        if(!t.name.StartsWith("Rim_",StringComparison.Ordinal) || !t.gameObject.activeSelf) continue;
                        int i=int.TryParse(t.name.Substring(4),out var n)?n:rocks;
                        Undo.RecordObject(t,"Natural pond rim");
                        // Clusters of three: one big boulder, then two smaller stones; radial jitter breaks the ring.
                        float big=i%3==0?1.45f:i%3==1?.85f:.62f;
                        float wobble=1f+.12f*Mathf.Sin(i*2.7f);
                        t.localScale=Vector3.Scale(t.localScale,new Vector3(big*wobble,big*(.8f+.25f*Mathf.Cos(i*1.3f)),big/wobble));
                        var radial=new Vector3(t.localPosition.x,0,t.localPosition.z).normalized;
                        t.localPosition+=radial*(.28f*Mathf.Sin(i*1.9f))+Vector3.down*(big<1f?.08f:0f);
                        t.localRotation=Quaternion.Euler(0,i*37f,(i%2==0?1:-1)*6f);
                        rocks++;
                        var r=t.GetComponent<MeshRenderer>();
                        if(r!=null) rockMat=r.sharedMaterial;
                        if(i%3==0 && rockMat!=null)
                        {
                            var pebble=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                            Object.DestroyImmediate(pebble.GetComponent<Collider>());
                            SceneManager.MoveGameObjectToScene(pebble,scene);
                            pebble.name="PondPebble_"+i;
                            pebble.transform.SetParent(marker,false);
                            var side=Vector3.Cross(Vector3.up,radial);
                            pebble.transform.position=t.position+side*.95f+radial*.35f+Vector3.down*.12f;
                            pebble.transform.localScale=new Vector3(.55f,.32f,.48f);
                            pebble.GetComponent<MeshRenderer>().sharedMaterial=rockMat;
                            pebbles++;
                        }
                    }
                    var padMat=Paint("LotusPad","#5E9E4A","#3E6E52");
                    var padMesh=NotchedDisc(28,28f*Mathf.Deg2Rad);
                    const string padPath=FinishFolder+"/LotusPad_VNotch.asset";
                    if(AssetDatabase.LoadAssetAtPath<Mesh>(padPath)!=null) AssetDatabase.DeleteAsset(padPath);
                    AssetDatabase.CreateAsset(padMesh,padPath);
                    var basin=pond.Find("WaterBasin");
                    float waterTop=basin!=null?VisibleBounds(basin.gameObject).max.y:pc.y+.8f;
                    int pads=0;
                    foreach(Transform t in pond)
                    {
                        if(!t.name.StartsWith("Lotus_",StringComparison.Ordinal) || !t.gameObject.activeSelf) continue;
                        var b=VisibleBounds(t.gameObject);
                        for(int k=0;k<2;k++)
                        {
                            var pad=new GameObject("LotusPad",typeof(MeshFilter),typeof(MeshRenderer));
                            SceneManager.MoveGameObjectToScene(pad,scene);
                            pad.transform.SetParent(marker,false);
                            float radius=k==0?.78f:.5f;
                            var offset=Quaternion.Euler(0,pads*71f+k*150f,0)*new Vector3(k==0?.15f:.85f,0,0);
                            pad.transform.SetPositionAndRotation(new Vector3(b.center.x,Mathf.Max(b.min.y-.02f,waterTop+.015f),b.center.z)+offset,Quaternion.Euler(0,pads*71f+k*113f,0));
                            pad.transform.localScale=new Vector3(radius,1,radius);
                            pad.GetComponent<MeshFilter>().sharedMesh=padMesh;
                            var pr=pad.GetComponent<MeshRenderer>();
                            pr.sharedMaterial=padMat;pr.shadowCastingMode=ShadowCastingMode.Off;pr.receiveShadows=true;
                        }
                        pads++;
                    }
                    // Shore deck at the landing end of the 3.1 bridge (pond-local x 6.9, z -1.1).
                    var bridge=closeup.Find("LotusBridge");
                    if(bridge!=null)
                    {
                        var plank=bridge.Find("Plank_0")?.GetComponent<MeshRenderer>()?.sharedMaterial;
                        var postMat=bridge.Find("Post")?.GetComponent<MeshRenderer>()?.sharedMaterial;
                        var deck=Child(marker,"LotusShoreDeck",Vector3.zero);
                        var land=pc+new Vector3(7.85f,0,-1.1f);
                        float gy=Ground(land.x,land.z,pc.y+.8f);
                        deck.position=new Vector3(land.x,gy,land.z);
                        for(int i=0;i<5;i++)
                            Box(deck,"DeckPlank_"+i,new Vector3(-.8f+i*.4f,.14f,0),new Vector3(.37f,.09f,1.9f),plank);
                        foreach(var c in new[]{new Vector2(-.85f,-.85f),new Vector2(.85f,-.85f),new Vector2(-.85f,.85f),new Vector2(.85f,.85f)})
                            Box(deck,"DeckPost",new Vector3(c.x,.02f,c.y),new Vector3(.16f,.34f,.16f),postMat);
                        foreach(var r in deck.GetComponentsInChildren<MeshRenderer>()){r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;}
                    }
                    report.Add($"pond: {rocks} rim rocks re-sized in clusters (+{pebbles} pebbles), {pads} lotus with V-notched pads"+(bridge!=null?", shore deck at the bridge end":""));
                }

                // ---- B5. Greenhouse glass: warm lit amber (#FFC45C) instead of solid blue-green.
                var greenhouse=landmarks.Find("LM_GreenhouseTower");
                if(greenhouse!=null)
                {
                    var amber=Paint("GreenhouseGlassWarm","#FFC45C","#B9864A");
                    amber.SetTexture("_EmissionMap",Texture2D.whiteTexture);
                    amber.SetColor("_EmissionColor",Hex("#FFC45C")*.9f);
                    if(amber.HasProperty("_EmissionPulse")) amber.SetFloat("_EmissionPulse",.1f);
                    EditorUtility.SetDirty(amber);
                    int panes=0;
                    foreach(var r in ActiveRenderersNear(greenhouse.position,4.5f))
                    {
                        var mats=r.sharedMaterials;bool changed=false;
                        for(int i=0;i<mats.Length;i++)
                            if(mats[i]!=null && mats[i].name.IndexOf("glass",StringComparison.OrdinalIgnoreCase)>=0){mats[i]=amber;changed=true;}
                        if(!changed) continue;
                        Undo.RecordObject(r,"Warm greenhouse glass");
                        r.sharedMaterials=mats;panes++;
                    }
                    report.Add(panes>0?$"greenhouse glass warmed on {panes} renderers":"greenhouse: no material named *Glass* found (glass left as is)");
                }

                // ---- B6. Market stall (cream canvas, small wooden table) just left of the cottage porch.
                var cottage=landmarks.Find("LM_SanctuaryCottage");
                if(cottage!=null)
                {
                    var near=ActiveRenderersNear(cottage.position,4.5f).ToList();
                    float reach=3f;
                    if(near.Count>0){var cb=near[0].bounds;foreach(var r in near) cb.Encapsulate(r.bounds);reach=Mathf.Abs(Vector3.Dot(cb.extents,new Vector3(Mathf.Abs(screenLeft.x),0,Mathf.Abs(screenLeft.z))));}
                    var at=cottage.position+screenLeft*(reach+1.7f)+toCamera*.6f;
                    at.y=Ground(at.x,at.z,cottage.position.y);
                    var stall=Child(marker,"SM_Prop_MarketStall",Vector3.zero);
                    stall.SetPositionAndRotation(at,Quaternion.LookRotation(toCamera));
                    var wood=Paint("StallWood","#8A5A34");
                    var canvas=Paint("StallCanvas","#F4E6C8","#B9A27E");
                    var stripe=Paint("StallStripe","#D9A74A","#9A7036");
                    foreach(var c in new[]{new Vector2(-1.05f,-.6f),new Vector2(1.05f,-.6f),new Vector2(-1.05f,.6f),new Vector2(1.05f,.6f)})
                        Box(stall,"StallPost",new Vector3(c.x,c.y<0?.95f:1.15f,c.y),new Vector3(.12f,c.y<0?1.9f:2.3f,.12f),wood);
                    Box(stall,"StallTable",new Vector3(0,.72f,-.1f),new Vector3(2f,.1f,.9f),wood);
                    Box(stall,"StallTableFront",new Vector3(0,.42f,-.52f),new Vector3(2f,.55f,.06f),wood);
                    var roof=Box(stall,"StallCanvas",new Vector3(0,2.12f,0),new Vector3(2.4f,.06f,1.6f),canvas);
                    roof.localRotation=Quaternion.Euler(-14f,0,0);
                    for(int i=0;i<4;i++)
                    {
                        var s=Box(stall,"StallStripe_"+i,new Vector3(-.9f+i*.6f,2.13f,0),new Vector3(.26f,.07f,1.62f),stripe);
                        s.localRotation=roof.localRotation;
                    }
                    Box(stall,"StallValance",new Vector3(0,1.86f,-.8f),new Vector3(2.4f,.22f,.04f),stripe);
                    foreach(var r in stall.GetComponentsInChildren<MeshRenderer>()){r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;}
                    report.Add($"market stall at {at} (left of the cottage porch; move it if it crowds a plot)");
                }

                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                Undo.CollapseUndoOperations(group);
                Debug.Log("Dravio 3.2 spec section 11 patch applied:\n - "+string.Join("\n - ",report)+
                          "\nStill open in section 11: B5 tower with orange canvas roof, B10 stone arch bridge, abyss mushrooms and glowing water dragons, lower far mountains."+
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

        /// <summary>Flat unit disc (radius 1, facing up) with a V notch of the given angle cut toward the centre.</summary>
        static Mesh NotchedDisc(int segments,float notchRadians)
        {
            var verts=new List<Vector3>{Vector3.zero};
            var tris=new List<int>();
            float start=notchRadians*.5f,end=Mathf.PI*2f-notchRadians*.5f;
            for(int i=0;i<=segments;i++)
            {
                float a=Mathf.Lerp(start,end,i/(float)segments);
                float wave=1f+.04f*Mathf.Sin(a*5f);
                verts.Add(new Vector3(Mathf.Cos(a)*wave,0,Mathf.Sin(a)*wave));
                if(i>0){tris.Add(0);tris.Add(i+1);tris.Add(i);}
            }
            var mesh=new Mesh{name="LotusPad_VNotch"};
            mesh.SetVertices(verts);mesh.SetTriangles(tris,0);
            var normals=new Vector3[verts.Count];for(int i=0;i<normals.Length;i++) normals[i]=Vector3.up;
            mesh.normals=normals;mesh.RecalculateBounds();
            return mesh;
        }
    }
}
