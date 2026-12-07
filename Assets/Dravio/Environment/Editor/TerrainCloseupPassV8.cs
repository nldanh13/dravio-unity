using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Dravio.EnvironmentArt.EditorTools
{
    public static partial class TerrainBeautyPass
    {
        const string CloseupMarkerV8="TerrainCloseup_v8";
        const string CherryMarkerV8="CherrySourceGLB_v8";
        const string CherryIdV8="SM_Tree_CherryBlossom";

        static bool IsGlbV8(string path)
        {
            if(!File.Exists(path))return false;
            using(var f=File.OpenRead(path))
                return f.Length>=12 && f.ReadByte()==0x67 && f.ReadByte()==0x6c && f.ReadByte()==0x54 && f.ReadByte()==0x46;
        }

        // Independent of terrain-pack availability. Source GLB lives outside Assets in Git LFS.
        // glTFast's editor importer creates native assets; no runtime network or import is needed.
        static bool ApplyCherrySourceV8(Scene scene)
        {
            if(!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)return false;
            var meadow=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="03_Zone1_OriginMeadow")?.transform;
            if(meadow==null || meadow.Find("UploadedLandmarks_v1")==null || meadow.Find(CherryMarkerV8)!=null)return false;
            if(!DioramaAssetManifest.TryGet(CherryIdV8,out var spec))return false;
            string source="ArtSource/Reference_ImageTo3D/"+spec.Folder+"/"+spec.Name+".glb";
            // Separate from ImportRoot: its normalizer keys FBX files by basename, and its
            // display-material repair would otherwise overwrite GLB's authored texture bindings.
            const string importedFolder="Assets/Dravio/Art/CherrySource";
            string dest=importedFolder+"/"+spec.Name+".glb";
            if(!IsGlbV8(source) && !IsGlbV8(dest))
            {
                Debug.LogWarning("[Dravio Cherry] Original GLB is missing or still a Git LFS pointer. Run git lfs pull --include=\""+source+"\" then Open Game. Existing tree retained.");
                return false;
            }
            if(IsGlbV8(source))
            {
                Directory.CreateDirectory(importedFolder);
                if(!IsGlbV8(dest) || !File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(dest)))
                {
                    File.Copy(source,dest,true);
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                }
            }
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(dest);
            if(model==null)
            {
                AssetDatabase.ImportAsset(dest,ImportAssetOptions.ForceSynchronousImport);
                model=AssetDatabase.LoadAssetAtPath<GameObject>(dest);
            }
            if(model==null){Debug.LogWarning("[Dravio Cherry] glTFast did not import the source GLB. Existing tree retained.");return false;}
            var old=meadow.Cast<Transform>().Where(t=>t.name==spec.Name || t.name.StartsWith(spec.Name+" (",StringComparison.Ordinal))
                .Where(t=>t.GetComponentsInChildren<Renderer>(true).Any(r=>r.enabled)).ToArray();
            var anchor=meadow.Find("Landmarks/LM_CherryBlossom");
            if(anchor==null)return false;
            var previous=old.OrderBy(t=>Vector3.Distance(t.position,anchor.position)).FirstOrDefault();
            if(previous==null)
            {
                // An older scene may still be showing the original Phase 3 canopy.
                var finish=meadow.Find("Phase3_Modules/MeadowFinish");
                if(finish!=null)previous=finish.Cast<Transform>()
                    .Where(t=>Path.GetFileName(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject))=="Diorama_Canopy.fbx" &&
                        t.GetComponentsInChildren<Renderer>(true).Any(r=>r.enabled))
                    .OrderBy(t=>Vector3.Distance(t.position,anchor.position)).FirstOrDefault();
                if(previous!=null && Vector3.Distance(previous.position,anchor.position)>5f)previous=null;
            }
            if(previous==null && anchor.GetComponentsInChildren<Renderer>(true).Any(r=>r.enabled))previous=anchor;
            if(previous==null){Debug.LogWarning("[Dravio Cherry] No existing central tree binding found; retained scene.");return false;}
            var oldRenderers=previous.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled).ToArray();
            if(oldRenderers.Length==0)return false;
            var bounds=oldRenderers[0].bounds;foreach(var rr in oldRenderers)bounds.Encapsulate(rr.bounds);
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Bind original cherry GLB");
            try
            {
                var group=Group(meadow,CherryMarkerV8);
                var go=(GameObject)PrefabUtility.InstantiatePrefab(model,scene);
                if(go==null)throw new InvalidDataException("GLB did not instantiate");
                Undo.RegisterCreatedObjectUndo(go,"Original cherry tree");
                go.transform.SetParent(group,true);go.name=spec.Name+"_GLB";
                go.transform.rotation=previous.rotation;
                var renderers=go.GetComponentsInChildren<MeshRenderer>(true);
                var meshes=go.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null).ToArray();
                if(renderers.Length==0 || meshes.Length==0)throw new InvalidDataException("GLB contains no static render mesh");
                var b=BoundsOf(go);
                if(b.size.y<.001f)throw new InvalidDataException("GLB has no measurable height");
                go.transform.localScale*=bounds.size.y/b.size.y;
                b=BoundsOf(go);go.transform.position+=new Vector3(bounds.center.x-b.center.x,bounds.min.y-b.min.y,bounds.center.z-b.center.z);
                foreach(var c in go.GetComponentsInChildren<Collider>(true))c.enabled=false;
                // Keep authored GLB normals, UVs and materials (do not re-decimate or assign FBX atlases).
                int tris=meshes.Sum(f=>f.sharedMesh.GetIndexCount(0)>0?
                    Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(i=>(int)f.sharedMesh.GetIndexCount(i)/3):0);
                foreach(var rr in oldRenderers)HideArt(rr);
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);Undo.CollapseUndoOperations(undo);
                Debug.Log($"[Dravio Cherry] Bound original {spec.Name}.glb, {tris} triangles. Original height/foot retained; authored normals and materials retained.");
                if(tris>spec.TrisMax*1.2f)Debug.LogWarning($"[Dravio Cherry] Source is above manifest budget ({tris} vs {spec.TrisMax}); check FPS before shipping. Source geometry has not been decimated.");
                return true;
            }
            catch(Exception ex){Undo.RevertAllDownToGroup(undo);Debug.LogWarning("[Dravio Cherry] Kept previous tree: "+ex.Message);return false;}
        }

        static bool PositiveCliffScaleV8(Transform root)
        {
            bool changed=false;
            foreach(var t in root.GetComponentsInChildren<Transform>(true))
            {
                var a=t.localScale;
                if(a.x>=0 && a.y>=0 && a.z>=0)continue;
                Undo.RecordObject(t,"Positive cliff scale");
                t.localScale=new Vector3(Mathf.Abs(a.x),Mathf.Abs(a.y),Mathf.Abs(a.z));
                if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                changed=true;
            }
            return changed;
        }

        static Material TwoSidedCliffV8(Material source)
        {
            if(source==null)return null;
            if(source.HasProperty("_Cull") && Mathf.Approximately(source.GetFloat("_Cull"),0))return source;
            // One separate copy per original material; do not affect grass, landmark or water materials.
            string id=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
            if(string.IsNullOrEmpty(id))id=source.name.Replace('/','_').Replace('\\','_');
            string path=Folder+"/M_V8_CliffTwoSided_"+id+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat==null)
            {
                mat=new Material(source);
                if(mat.HasProperty("_Cull"))mat.SetFloat("_Cull",(float)UnityEngine.Rendering.CullMode.Off);
                AssetDatabase.CreateAsset(mat,path);
            }
            else if(mat.HasProperty("_Cull") && !Mathf.Approximately(mat.GetFloat("_Cull"),0))
            {
                mat.SetFloat("_Cull",(float)UnityEngine.Rendering.CullMode.Off);
                EditorUtility.SetDirty(mat);
            }
            // Reuse an approved existing two-sided variant without copying its source on every call.
            return mat;
        }

        static int ApplyCliffTwoSidedV8(IEnumerable<Transform> zones)
        {
            int count=0;
            foreach(var zone in zones)
            {
                var roots=zone.GetComponentsInChildren<Transform>(true).Where(t=>
                    t.name.StartsWith(Models[1],StringComparison.Ordinal) &&
                    (t.parent==null || !t.parent.name.StartsWith(Models[1],StringComparison.Ordinal))).ToArray();
                foreach(var t in roots)
                {
                    var b=BoundsOf(t.gameObject);
                    if(PositiveCliffScaleV8(t))
                    {
                        var after=BoundsOf(t.gameObject);
                        Undo.RecordObject(t,"Preserve cliff top");
                        t.position+=new Vector3(b.center.x-after.center.x,b.max.y-after.max.y,b.center.z-after.center.z);
                        if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                    }
                    foreach(var rr in t.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var before=rr.sharedMaterials;
                        var mats=before.Select(TwoSidedCliffV8).ToArray();
                        if(!mats.SequenceEqual(before))AssignV4(rr,mats);
                        if(rr.enabled)count++;
                    }
                }
            }
            return count;
        }

        // Follow real cap edges, not the approximate radial sampling used in V1.
        static int FitCliffRingV8(Scene scene,Cap cap,GameObject cliff,Transform parent,Material material,bool small)
        {
            var rim=CapOutlineV5(cap);var center=rim.Aggregate(Vector3.zero,(a,b)=>a+b)/rim.Count;
            int placed=0;
            for(int i=0;i<rim.Count;i+=2)
            {
                var a=rim[i];var b=rim[(i+2)%rim.Count];var mid=rim[(i+1)%rim.Count];
                var p=(a+mid*2+b)/4f;var tangent=Vector3.ProjectOnPlane(b-a,Vector3.up).normalized;
                var outward=Vector3.Cross(Vector3.up,tangent);
                if(Vector3.Dot(outward,p-center)<0)outward=-outward;
                // Rock top tucked just under the sand; enough tangential overlap to avoid daylight.
                float width=(Vector3.Distance(a,mid)+Vector3.Distance(mid,b))*1.16f;
                float thickness=small?1.5f:2.7f;
                float height=small?1.65f:Mathf.Clamp(p.y-cap.Bounds.min.y,2.4f,5f);
                var target=p+outward*(thickness*.16f)-Vector3.up*.045f;
                PlaceRockV4(scene,cliff,parent,target,new Vector3(width,height,thickness),
                    Mathf.Atan2(outward.x,outward.z)*Mathf.Rad2Deg,material,true);
                placed++;
            }
            return placed;
        }

        static int ReplaceAquaticPlotsV8(Scene scene,Transform ocean)
        {
            var holder=ocean.Find("HabitatPlots_PREVIEW_ONLY");
            const string id="PF_HabitatPlot_Meadow";
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(DioramaAssetManifest.NormalizedFolder+"/"+id+".prefab");
            if(holder==null || model==null)return 0;
            int count=0;
            foreach(Transform plot in holder)
            {
                if(plot.Find("PF_HabitatPlot_3D_v8")!=null)continue;
                var old=plot.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled &&
                    (r.name=="PlotBase" || r.name=="PlotSurface" || r.name.StartsWith("RimX_",StringComparison.Ordinal) || r.name.StartsWith("RimZ_",StringComparison.Ordinal))).ToArray();
                if(old.Length==0)continue;
                // Use local plot dimensions, not a world AABB enlarged by yaw.
                var local=new Bounds();bool found=false;
                foreach(var rr in old)
                {
                    var f=rr.GetComponent<MeshFilter>();if(f==null || f.sharedMesh==null)continue;
                    var b=f.sharedMesh.bounds;
                    for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
                    {
                        var p=plot.InverseTransformPoint(f.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z))));
                        if(!found){local=new Bounds(p,Vector3.zero);found=true;}else local.Encapsulate(p);
                    }
                }
                if(!found || local.size.x<.1f || local.size.z<.1f)continue;
                var go=(GameObject)PrefabUtility.InstantiatePrefab(model,scene);
                Undo.RegisterCreatedObjectUndo(go,"3D aquatic habitat visual");
                go.transform.SetParent(plot,false);go.name="PF_HabitatPlot_3D_v8";
                go.transform.localRotation=Quaternion.identity;
                // Measure native prefab in plot-local coordinates to preserve the plot's yaw.
                Bounds asset=new Bounds();bool got=false;
                foreach(var f in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if(f.sharedMesh==null)continue;var b=f.sharedMesh.bounds;
                    for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
                    {
                        var p=plot.InverseTransformPoint(f.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z))));
                        if(!got){asset=new Bounds(p,Vector3.zero);got=true;}else asset.Encapsulate(p);
                    }
                }
                if(!got){Undo.DestroyObjectImmediate(go);continue;}
                float k=Mathf.Min(local.size.x/Mathf.Max(.001f,asset.size.x),local.size.z/Mathf.Max(.001f,asset.size.z));
                float ky=Mathf.Clamp(local.size.y*1.2f/Mathf.Max(.001f,asset.size.y),.35f,2f);
                go.transform.localScale=Vector3.Scale(go.transform.localScale,new Vector3(k,ky,k));
                go.transform.localPosition+=new Vector3(local.center.x-asset.center.x*k,local.min.y-asset.min.y*ky,local.center.z-asset.center.z*k);
                foreach(var c in go.GetComponentsInChildren<Collider>(true))c.enabled=false;
                // Use the same display atlas as the already approved meadow plot.
                var material=AssetDatabase.LoadAssetAtPath<Material>(DioramaAssetManifest.ImportRoot+"/01_Zone1_Meadow/"+id+".mat");
                if(material!=null)foreach(var rr in go.GetComponentsInChildren<MeshRenderer>(true))
                    AssignV4(rr,Enumerable.Repeat(material,rr.sharedMaterials.Length).ToArray());
                foreach(var rr in old)HideArt(rr);
                count++;
            }
            return count;
        }

        static bool MoveLotusFallV8(Transform meadow,Cap cap,Transform group)
        {
            var fall=meadow.Find(SeamMarker+"/V5_Fall_Lotus_Waterfall_PROXY");
            if(fall==null)return false;
            var renderer=fall.GetComponent<MeshRenderer>();if(renderer==null || renderer.sharedMaterial==null)return false;
            var b=renderer.bounds;var mouth=new Vector3(b.center.x,b.max.y,b.center.z);
            var rim=CapOutlineV5(cap);var center=rim.Aggregate(Vector3.zero,(a,c)=>a+c)/rim.Count;
            Vector3 closest=mouth;float best=float.PositiveInfinity;
            for(int i=0;i<rim.Count;i++)
            {
                var a=rim[i];var c=rim[(i+1)%rim.Count];var d=Vector3.ProjectOnPlane(c-a,Vector3.up);
                float t=Mathf.Clamp01(Vector3.Dot(Vector3.ProjectOnPlane(mouth-a,Vector3.up),d)/Mathf.Max(.0001f,d.sqrMagnitude));
                var p=Vector3.Lerp(a,c,t);float score=Vector3.ProjectOnPlane(p-mouth,Vector3.up).sqrMagnitude;
                if(score<best){best=score;closest=p;}
            }
            var dir=Vector3.ProjectOnPlane(closest-center,Vector3.up).normalized;
            float outside=.45f;
            var cliffs=meadow.Find(Marker);
            if(cliffs!=null)foreach(Transform t in cliffs)
            {
                if(!t.name.StartsWith(Models[1],StringComparison.Ordinal))continue;
                var rock=BoundsOf(t.gameObject);
                var tangent=Vector3.Cross(Vector3.up,dir);
                var delta=rock.center-closest;
                float halfTan=Mathf.Abs(tangent.x)*rock.extents.x+Mathf.Abs(tangent.z)*rock.extents.z;
                if(Mathf.Abs(Vector3.Dot(delta,tangent))>halfTan+.5f || Mathf.Abs(rock.max.y-closest.y)>2.5f)continue;
                float front=Vector3.Dot(delta,dir)+Mathf.Abs(dir.x)*rock.extents.x+Mathf.Abs(dir.z)*rock.extents.z;
                outside=Mathf.Max(outside,Mathf.Min(front+.12f,3.2f));
            }
            var target=closest+dir*outside;target.y=mouth.y;
            Undo.RecordObject(fall,"Move lotus waterfall to outside cliff");
            fall.position+=target-mouth;
            // Short sloping water lip connects the existing shoreline to the moved falling sheet.
            var lateral=Vector3.Cross(Vector3.up,dir);
            float width=Mathf.Clamp(Mathf.Max(b.size.x,b.size.z)*.46f,.4f,2f);
            var inner=closest-dir*.35f;inner.y=mouth.y+.035f;
            var v=new List<Vector3>{group.InverseTransformPoint(inner-lateral*width),group.InverseTransformPoint(inner+lateral*width),
                group.InverseTransformPoint(target-lateral*width),group.InverseTransformPoint(target+lateral*width)};
            var lip=SaveVisualMesh(group,"LotusWaterfallLip_v8",v,new List<Vector2>{new Vector2(0,1),new Vector2(1,1),new Vector2(0,0),new Vector2(1,0)},
                new List<int>{0,2,1,1,2,3},renderer.sharedMaterial);
            lip.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;lip.receiveShadows=false;
            return true;
        }

        static int CottageFoliageV8(Scene scene,Transform meadow,Cap main,Transform group,GameObject model,Material material)
        {
            var house=meadow.Find("LM_SanctuaryCottage");
            if(house==null)return 0;
            var hb=BoundsOf(house.gameObject);
            // The adjacent authored support in front of the cottage is chosen from geometry,
            // not from a hard-coded world offset. Use the visible seam nearest the house.
            var supports=meadow.Cast<Transform>().Where(t=>t.name.StartsWith("PLOT_M",StringComparison.Ordinal) &&
                t.name.EndsWith("_Support",StringComparison.Ordinal) && t.GetComponent<MeshFilter>()!=null)
                .Select(t=>new Cap(t)).OrderBy(c=>Vector2.Distance(new Vector2(c.Bounds.center.x,c.Bounds.center.z),new Vector2(hb.center.x,hb.center.z))).ToArray();
            if(supports.Length==0)return 0;
            var support=supports[0];var rim=CapOutlineV5(support);
            var center=rim.Aggregate(Vector3.zero,(a,b)=>a+b)/rim.Count;
            var protectedBounds=new List<Bounds>{hb};
            var plots=meadow.Find("HabitatPlots_PREVIEW_ONLY");
            if(plots!=null)foreach(Transform p in plots)
            {
                var rr=p.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled).ToArray();
                if(rr.Length==0)continue;var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);protectedBounds.Add(b);
            }
            bool Clear(Vector3 p)
            {
                foreach(var b in protectedBounds)
                    if(p.x>b.min.x-.55f && p.x<b.max.x+.55f && p.z>b.min.z-.55f && p.z<b.max.z+.55f)return false;
                return true;
            }
            var existing=meadow.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith(Models[2],StringComparison.Ordinal)).Select(t=>t.position).ToList();
            var candidates=new List<Vector3>();
            for(int i=0;i<rim.Count;i++)
            for(int k=0;k<3;k++)
            {
                var p=Vector3.Lerp(rim[i],rim[(i+1)%rim.Count],(k+.5f)/3f);
                var dir=Vector3.ProjectOnPlane(p-center,Vector3.up).normalized;
                p+=dir*.20f;
                if(!main.Height(new Vector2(p.x,p.z),out float y))continue;
                if(Mathf.Abs(p.y-y)>1.5f)continue;
                p.y=Mathf.Min(p.y,y);
                if(Clear(p))candidates.Add(p);
            }
            int count=0;
            foreach(var p in candidates.OrderBy(p=>Vector2.Distance(new Vector2(p.x,p.z),new Vector2(hb.center.x,hb.center.z))))
            {
                if(count>=4)break;
                if(existing.Any(q=>Vector3.Distance(p,q)<1.35f))continue;
                float w=1.05f+.12f*(count%3);
                PlaceRockV4(scene,model,group,p-Vector3.up*.03f,new Vector3(w,w*.58f,w),count*137.5f,material,false);
                existing.Add(p);count++;
            }
            return count;
        }

        static bool ApplyCloseupV8(Scene scene)
        {
            if(!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)return false;
            Transform Root(string n)=>scene.GetRootGameObjects().FirstOrDefault(g=>g.name==n)?.transform;
            var meadow=Root("03_Zone1_OriginMeadow");var ocean=Root("04_Zone2_AquaticAbyss");
            var sky=Root("05_Zone3_SkyAstral");var ruins=Root("06_Zone4_RuinedPlateau");
            if(meadow==null || ocean==null || sky==null || ruins==null ||
                meadow.Find(FacetedMarker)==null || meadow.Find(CloseupMarkerV8)!=null)return false;
            var cliff=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+Models[1]+".obj");
            var foliage=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+Models[2]+".obj");
            var cliffMat=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_V4_CliffSculpted.mat");
            var foliageMat=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_"+Models[2]+".mat");
            var plotModel=AssetDatabase.LoadAssetAtPath<GameObject>(DioramaAssetManifest.NormalizedFolder+"/PF_HabitatPlot_Meadow.prefab");
            if(cliff==null || foliage==null || cliffMat==null || foliageMat==null || plotModel==null)return false;
            var main=new Cap(meadow.Find("Main_Plateau"));
            var upper=new[]{"Coastal_Terrace","Reef_Terrace"}.Select(n=>new Cap(ocean.Find(n))).ToArray();
            var sand=new[]{"PLOT_A01_Support","PLOT_A02_Support"}.Select(n=>new Cap(ocean.Find(n))).ToArray();
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Close-up art corrections V8");
            try
            {
                var mg=Group(meadow,CloseupMarkerV8);var og=Group(ocean,CloseupMarkerV8);
                // Retire just the old upper two cliff rings; the deep abyss ring stays intact.
                var old=ocean.Find(Marker);
                if(old!=null)foreach(Transform t in old)
                {
                    if(!t.name.StartsWith(Models[1],StringComparison.Ordinal))continue;
                    var b=BoundsOf(t.gameObject);
                    if(upper.Any(c=>Mathf.Abs(b.max.y-c.Vertices[c.Triangles[0]].y)<1f))
                        foreach(var rr in t.GetComponentsInChildren<Renderer>(true))HideArt(rr);
                }
                var two=TwoSidedCliffV8(cliffMat);
                int ring=0;
                foreach(var c in upper)ring+=FitCliffRingV8(scene,c,cliff,og,two,false);
                // Support the exposed sand disks as well as the larger terrace boundaries.
                foreach(var c in sand)
                {
                    ring+=FitCliffRingV8(scene,c,cliff,og,two,true);
                    var warm=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_V5_ContinuousRock.mat");
                    if(warm!=null)TextureRockSidesV5(c,warm);
                }
                int twoSided=ApplyCliffTwoSidedV8(new[]{meadow,ocean,sky,ruins});
                int plots=ReplaceAquaticPlotsV8(scene,ocean);
                bool fall=MoveLotusFallV8(meadow,main,mg);
                int clumps=CottageFoliageV8(scene,meadow,main,mg,foliage,foliageMat);
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);Undo.CollapseUndoOperations(undo);
                Debug.Log($"[Dravio Art v8] {twoSided} visible two-sided cliff renderers; {ring} fitted cliff modules; {plots} aquatic 3D plots; lotus mouth moved={fall}; {clumps}/4 cottage foliage clumps.");
                if(plots==0 || !fall || clumps<3)Debug.LogWarning("[Dravio Art v8] Some close-up anchors could not be fitted automatically. Review the reported counts before acceptance.");
                return true;
            }
            catch{Undo.RevertAllDownToGroup(undo);throw;}
        }
    }
}
