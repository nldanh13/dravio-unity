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
using Object=UnityEngine.Object;

namespace Dravio.EnvironmentArt.EditorTools
{
    public static partial class TerrainBeautyPass
    {
        const string ScenicFolderV9="Assets/Dravio/Art/Textures";
        const string ScenicImageV9=ScenicFolderV9+"/T_Dravio_ScenicBackdrop.jpg";
        const string ScenicMarkerV9="ScenicComposition_v9";
        const string TreeScaledV9="ScenicTreeScale_v9";

        [MenuItem("Dravio/Công cụ/Art/Import Scenic Backdrop")]
        static void ImportScenicV9()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            string path=EditorUtility.OpenFilePanel("Chọn T_Dravio_ScenicBackdrop.jpg","","jpg,jpeg,png");
            if(string.IsNullOrEmpty(path))return;
            if(!CopyScenicV9(path))return;
            var scene=SceneManager.GetActiveScene();
            var cam=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>(true)).FirstOrDefault(c=>c.CompareTag("MainCamera"));
            if(ApplyScenicV9(scene,cam))EditorSceneManager.MarkSceneDirty(scene);
        }

        static bool CopyScenicV9(string source)
        {
            if(!File.Exists(source))return false;
            var t=new Texture2D(2,2,TextureFormat.RGB24,false);
            try
            {
                if(!ImageConversion.LoadImage(t,File.ReadAllBytes(source)))return false;
                Directory.CreateDirectory(ScenicFolderV9);
                if(Path.GetExtension(source).Equals(".jpg",StringComparison.OrdinalIgnoreCase) ||
                   Path.GetExtension(source).Equals(".jpeg",StringComparison.OrdinalIgnoreCase))
                {
                    if(Path.GetFullPath(source)!=Path.GetFullPath(ScenicImageV9))File.Copy(source,ScenicImageV9,true);
                }
                else File.WriteAllBytes(ScenicImageV9,t.EncodeToJPG(92));
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                return true;
            }
            finally{Object.DestroyImmediate(t);}
        }

        static Texture2D LoadScenicV9()
        {
            if(!File.Exists(ScenicImageV9) && !Application.isBatchMode)
            {
                // Convenience for the exact named asset downloaded by the developer. No arbitrary file search.
                string candidate=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","T_Dravio_ScenicBackdrop.jpg");
                if(File.Exists(candidate))CopyScenicV9(candidate);
            }
            var importer=AssetImporter.GetAtPath(ScenicImageV9) as TextureImporter;
            if(importer!=null && (importer.wrapMode!=TextureWrapMode.Clamp || !importer.sRGBTexture || importer.mipmapEnabled ||
               importer.maxTextureSize<2048 || importer.textureCompression!=TextureImporterCompression.CompressedHQ))
            {
                importer.wrapMode=TextureWrapMode.Clamp;importer.sRGBTexture=true;importer.mipmapEnabled=false;
                importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.CompressedHQ;
                importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ScenicImageV9);
        }

        static bool SetupBackdropV9(Scene scene,Camera cam)
        {
            var texture=LoadScenicV9();
            if(texture==null)
            {
                if(!SessionState.GetBool("Dravio.ScenicMissingV9",false))
                {
                    SessionState.SetBool("Dravio.ScenicMissingV9",true);
                    Debug.LogWarning("[Dravio Scenic] Missing "+ScenicImageV9+". Download the named JPG to Downloads or use Dravio > Công cụ > Art > Import Scenic Backdrop. Existing sky retained.");
                }
                return false;
            }
            var shader=Shader.Find("Dravio/Diorama/Scenic Backdrop Unlit");
            if(shader==null)return false;
            // The successfully loaded texture already proves that this Assets folder exists.
            // Avoid a global import refresh every time an unchanged game scene is opened.
            string path=ScenicFolderV9+"/M_Dravio_ScenicBackdrop.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat==null){mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);}
            bool changed=false;
            if(mat.shader!=shader || mat.GetTexture("_BaseMap")!=texture)
            {mat.shader=shader;mat.SetTexture("_BaseMap",texture);mat.SetVector("_Crop",new Vector4(1,1,0,0));EditorUtility.SetDirty(mat);changed=true;}
            var child=cam.transform.Find("ScenicBackdrop_Parallax_v9");
            if(child==null)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Quad);
                Undo.RegisterCreatedObjectUndo(go,"Scenic backdrop");
                go.name="ScenicBackdrop_Parallax_v9";SceneManager.MoveGameObjectToScene(go,scene);
                go.transform.SetParent(cam.transform,false);go.layer=0;
                var collider=go.GetComponent<Collider>();if(collider!=null)Undo.DestroyObjectImmediate(collider);
                child=go.transform;changed=true;
            }
            var rr=child.GetComponent<MeshRenderer>();var driver=child.GetComponent<ScenicBackdropParallax>();
            if(rr==null)return changed;
            if(driver==null){driver=Undo.AddComponent<ScenicBackdropParallax>(child.gameObject);changed=true;}
            if(rr.sharedMaterial!=mat || driver.targetCamera!=cam || driver.surface!=rr || driver.backdrop!=texture)
            {
                Undo.RecordObject(rr,"Scenic backdrop material");Undo.RecordObject(driver,"Scenic backdrop binding");
                rr.sharedMaterial=mat;rr.shadowCastingMode=ShadowCastingMode.Off;rr.receiveShadows=false;
                rr.lightProbeUsage=LightProbeUsage.Off;rr.reflectionProbeUsage=ReflectionProbeUsage.Off;
                driver.targetCamera=cam;driver.surface=rr;driver.backdrop=texture;driver.parallax=.065f;changed=true;
            }
            if(cam.clearFlags!=CameraClearFlags.SolidColor)
            {Undo.RecordObject(cam,"Scenic background clear");cam.clearFlags=CameraClearFlags.SolidColor;changed=true;}
            // Keep cloud veils/unlock effects and the wind route; retire only the painted
            // far cloud cards which would visually duplicate the new full-screen photograph.
            var vista=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="07_Zone5_CloudSea_And_Vista");
            var sea=vista!=null?vista.transform.Find("Phase2_CloudSea"):null;
            if(sea!=null)foreach(Transform t in sea)
            {
                if(t.GetComponentInChildren<LineRenderer>(true)!=null)continue;
                foreach(var r in t.GetComponentsInChildren<MeshRenderer>(true))
                    if(r.enabled){HideArt(r);changed=true;}
            }
            if(changed)driver.RefreshBackdrop();
            if(changed)Debug.Log("[Dravio Scenic] Backdrop bound; 6.5% bounded cover parallax, unlit/no fog.");
            return changed;
        }

        static bool ScaleTreeV9(Transform tree,float factor)
        {
            if(tree==null || tree.Find(TreeScaledV9)!=null || !tree.GetComponentsInChildren<MeshRenderer>(true).Any(r=>r.enabled))return false;
            var before=BoundsOf(tree.gameObject);
            Undo.RecordObject(tree,"Scenic old-growth tree");
            tree.localScale*=factor;
            var after=BoundsOf(tree.gameObject);
            tree.position+=new Vector3(before.center.x-after.center.x,before.min.y-after.min.y,before.center.z-after.center.z);
            if(PrefabUtility.IsPartOfPrefabInstance(tree))PrefabUtility.RecordPrefabInstancePropertyModifications(tree);
            Group(tree,TreeScaledV9);return true;
        }

        static bool CherryScaleV9(Transform meadow)
        {
            var old=meadow.Cast<Transform>().Where(t=>t.name==CherryIdV8 || t.name.StartsWith(CherryIdV8+" (",StringComparison.Ordinal)).ToArray();
            var glb=meadow.Find(CherryMarkerV8+"/"+CherryIdV8+"_GLB");
            if(glb!=null)
            {
                if(glb.Find(TreeScaledV9)!=null)return false;
                // V8 fits the GLB to the previous visible tree's height, so do not multiply again.
                if(old.Any(t=>t.Find(TreeScaledV9)!=null)){Group(glb,TreeScaledV9);return true;}
                return ScaleTreeV9(glb,1.8f);
            }
            var anchor=meadow.Find("Landmarks/LM_CherryBlossom");
            return ScaleTreeV9(old.OrderBy(t=>anchor==null?0:Vector3.Distance(t.position,anchor.position)).FirstOrDefault(),1.8f);
        }

        static int PlantScenicV9(Scene scene,Transform meadow,Transform group,Cap main)
        {
            var buildings=new[]{"LM_GreenhouseTower","LM_SanctuaryCottage"}.Select(n=>meadow.Find(n)).Where(t=>t!=null).ToArray();
            var trees=meadow.Cast<Transform>().Where(t=>t.name.StartsWith("SM_Tree_Meadow_A",StringComparison.Ordinal) &&
                t.GetComponentsInChildren<MeshRenderer>(true).Any(r=>r.enabled)).ToArray();
            if(buildings.Length==0 || trees.Length==0)return 0;
            var pose=DioramaCameraMath.PoseOf(DioramaAnchor.Overview);
            var back=new Vector3(pose.Forward.X,0,pose.Forward.Z).normalized;
            var right=Vector3.Cross(Vector3.up,back);
            var protectedBounds=buildings.Select(t=>BoundsOf(t.gameObject)).ToList();
            var plots=meadow.Find("HabitatPlots_PREVIEW_ONLY");
            if(plots!=null)foreach(Transform plot in plots)
                if(plot.GetComponentsInChildren<MeshRenderer>(true).Length>0)protectedBounds.Add(BoundsOf(plot.gameObject));
            foreach(var id in new[]{"LM_DragonNest","LM_SunArchway","SM_Prop_MarketStall","SM_Prop_PondPierPavilion"})
            {
                var t=meadow.Find(id);if(t!=null && t.GetComponentsInChildren<MeshRenderer>(true).Length>0)protectedBounds.Add(BoundsOf(t.gameObject));
            }
            bool Clear(Vector3 p,float margin)=>protectedBounds.All(b=>p.x<b.min.x-margin || p.x>b.max.x+margin || p.z<b.min.z-margin || p.z>b.max.z+margin);
            int scaled=0,added=0;
            foreach(var t in trees)
            {
                var near=buildings.OrderBy(h=>Vector3.Distance(h.position,t.position)).First();
                var offset=t.position-near.position;
                if(Vector3.ProjectOnPlane(offset,Vector3.up).magnitude<18f && Vector3.Dot(offset,back)>-1f)
                    if(ScaleTreeV9(t,1.6f+(scaled%3)*.15f))scaled++;
            }
            var used=trees.Select(t=>BoundsOf(t.gameObject).center).ToList();
            var source=trees[0];
            var supportCaps=meadow.Cast<Transform>().Where(t=>t.name.StartsWith("PLOT_M",StringComparison.Ordinal) &&
                t.name.EndsWith("_Support",StringComparison.Ordinal) && t.GetComponent<MeshFilter>()!=null).Select(t=>new Cap(t)).ToArray();
            foreach(var house in buildings)
            {
                var hb=BoundsOf(house.gameObject);int placed=0;
                for(int i=0;i<30 && placed<2;i++)
                {
                    float side=(i%7-3)*2.1f,far=5.5f+(i/7)*1.8f;
                    var p=hb.center+back*far+right*side;
                    if(!main.Height(new Vector2(p.x,p.z),out float y) || !Clear(p,1.25f))continue;
                    foreach(var cap in supportCaps)if(cap.Height(new Vector2(p.x,p.z),out float h))y=Mathf.Max(y,h);
                    p.y=y;
                    if(used.Any(q=>Vector2.Distance(new Vector2(p.x,p.z),new Vector2(q.x,q.z))<3.8f))continue;
                    var clone=Object.Instantiate(source.gameObject,group);
                    Undo.RegisterCreatedObjectUndo(clone,"Scenic woodland");clone.name="ScenicGreen_"+added;
                    clone.transform.rotation=Quaternion.Euler(0,37f+added*137.5f,0);
                    var size=BoundsOf(clone);
                    if(size.size.y<.01f){Undo.DestroyObjectImmediate(clone);continue;}
                    clone.transform.localScale*=(7.6f+.45f*(added%3))/size.size.y;
                    size=BoundsOf(clone);clone.transform.position+=p-new Vector3(size.center.x,size.min.y,size.center.z);
                    foreach(var col in clone.GetComponentsInChildren<Collider>(true))col.enabled=false;
                    foreach(var lod in clone.GetComponentsInChildren<LODGroup>(true))lod.RecalculateBounds();
                    used.Add(p);placed++;added++;
                }
            }
            Debug.Log($"[Dravio Scenic] {scaled} enlarged green trees, {added} additional woodland trees.");
            return scaled+added;
        }

        static int FrameDarkCliffsV9(Scene scene,Transform zone,Transform group,string terrain,bool ruined,GameObject model,Material material)
        {
            var t=zone.Find(terrain);if(t==null)return 0;
            var cap=new Cap(t);var outline=CapOutlineV5(cap);
            var center=outline.Aggregate(Vector3.zero,(a,b)=>a+b)/outline.Count;
            var pose=DioramaCameraMath.PoseOf(DioramaAnchor.Overview);
            var forward=new Vector3(pose.Forward.X,0,pose.Forward.Z).normalized;
            var side=Vector3.Cross(Vector3.up,forward);
            var outward=(-forward+side*(ruined?.65f:-.65f)).normalized;
            var candidates=outline.OrderByDescending(p=>Vector3.Dot(Vector3.ProjectOnPlane(p-center,Vector3.up).normalized,outward)).ToArray();
            var occupied=new List<Vector3>();int placed=0;
            foreach(var p0 in candidates)
            {
                if(placed>=4)break;
                var d=Vector3.ProjectOnPlane(p0-center,Vector3.up).normalized;
                if(Vector3.Dot(d,outward)<.22f || occupied.Any(p=>Vector3.Distance(p,p0)<3.1f))continue;
                float width=3.6f+.35f*(placed%3),height=ruined?4.8f:4.2f;
                // Visual silhouette grows outward below the gameplay surface, never over a plot.
                var p=p0+d*.50f-Vector3.up*.42f;
                PlaceRockV4(scene,model,group,p,new Vector3(width,height,2.4f),Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,material,true);
                occupied.Add(p0);placed++;
            }
            return placed;
        }

        static bool SetScenicVolumeV9(Scene scene)
        {
            var volume=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Volume>(true))
                .FirstOrDefault(v=>v.name=="URP_GlobalVolume" && v.isGlobal && v.gameObject.activeInHierarchy);
            if(volume==null)return false;
            Directory.CreateDirectory(ScenicFolderV9);AssetDatabase.Refresh();
            string path=ScenicFolderV9+"/DravioScenicVolume_v9.asset";
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if(profile==null)
            {
                profile=ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile,path);
                if(volume.sharedProfile!=null)foreach(var source in volume.sharedProfile.components)
                {
                    if(source==null)continue;var copy=Object.Instantiate(source);copy.name=source.name;
                    AssetDatabase.AddObjectToAsset(copy,profile);profile.components.Add(copy);
                }
            }
            if(!profile.TryGet<ColorAdjustments>(out var color))
            {color=profile.Add<ColorAdjustments>(true);AssetDatabase.AddObjectToAsset(color,profile);}
            if(!profile.TryGet<Bloom>(out var bloom))
            {bloom=profile.Add<Bloom>(true);AssetDatabase.AddObjectToAsset(bloom,profile);}
            color.active=true;color.contrast.Override(10f);color.saturation.Override(4f);color.postExposure.Override(-.05f);
            bloom.active=true;bloom.intensity.Override(.50f);
            EditorUtility.SetDirty(color);EditorUtility.SetDirty(bloom);EditorUtility.SetDirty(profile);
            Undo.RecordObject(volume,"Scenic global volume");volume.sharedProfile=profile;
            return true;
        }

        public static bool ApplyScenicV9(Scene scene,Camera camera)
        {
            if(!scene.IsValid() || !scene.isLoaded || camera==null || camera.orthographic ||
                EditorApplication.isPlayingOrWillChangePlaymode)return false;
            Transform Root(string name)=>scene.GetRootGameObjects().FirstOrDefault(g=>g.name==name)?.transform;
            var meadow=Root("03_Zone1_OriginMeadow");var ocean=Root("04_Zone2_AquaticAbyss");var ruins=Root("06_Zone4_RuinedPlateau");
            if(meadow==null || ocean==null || ruins==null)return false;
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Scenic concept composition v9");
            bool changed=false;
            try
            {
                changed=SetupBackdropV9(scene,camera);
                changed=CherryScaleV9(meadow)||changed;
                if(meadow.Find(ScenicMarkerV9)==null)
                {
                    var mg=Group(meadow,ScenicMarkerV9);
                    if(meadow.Find("Main_Plateau")!=null)PlantScenicV9(scene,meadow,mg,new Cap(meadow.Find("Main_Plateau")));
                    SetScenicVolumeV9(scene);
                    changed=true;
                }
                if(ocean.Find(ScenicMarkerV9)==null || ruins.Find(ScenicMarkerV9)==null)
                {
                    var model=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+Models[1]+".obj");
                    var source=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_V4_CliffSculpted.mat");
                    if(model!=null && source!=null)
                    {
                        var warm=CopyV4("ScenicAbyss_v9",source);var slate=CopyV4("ScenicRuins_v9",source);
                        ColorV4(warm,"_BaseColor",Hex("#697D7E"));ColorV4(warm,"_TopColor",Hex("#465D53"));
                        ColorV4(slate,"_BaseColor",Hex("#6D787D"));ColorV4(slate,"_TopColor",Hex("#3F5249"));
                        SetV4(warm,"_Cull",0);SetV4(slate,"_Cull",0);
                        EditorUtility.SetDirty(warm);EditorUtility.SetDirty(slate);
                        int count=0;
                        if(ocean.Find(ScenicMarkerV9)==null)count+=FrameDarkCliffsV9(scene,ocean,Group(ocean,ScenicMarkerV9),"Crystal_Abyss",false,model,warm);
                        if(ruins.Find(ScenicMarkerV9)==null)count+=FrameDarkCliffsV9(scene,ruins,Group(ruins,ScenicMarkerV9),"Ruined_Plateau",true,model,slate);
                        Debug.Log($"[Dravio Scenic] {count} dark foreground rock modules.");
                        changed=true;
                    }
                }
                changed=RefineScenicV10(scene,meadow,ocean,ruins)||changed;
                changed=ApplyVisualPolishV11(scene,meadow,ocean,ruins)||changed;
                changed=ApplyMatteV12(scene)||changed;
                if(changed){AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);}
                Undo.CollapseUndoOperations(undo);return changed;
            }
            catch(Exception ex){Undo.RevertAllDownToGroup(undo);Debug.LogException(ex);return false;}
        }
        const string ScenicRefineV10="ScenicRefine_v10";

        // Sink the added foreground relief into the island rather than leaving freestanding pillars.
        // The original island meshes, colliders, and approved rock textures are unchanged.
        static int RootForegroundV10(Transform zone,string capName,bool ruin)
        {
            var group=zone.Find(ScenicMarkerV9);
            var terrain=zone.Find(capName);
            if(group==null || terrain==null || group.Find(ScenicRefineV10)!=null)return 0;
            var cap=new Cap(terrain);
            var outline=CapOutlineV5(cap);
            var center=outline.Aggregate(Vector3.zero,(sum,v)=>sum+v)/outline.Count;
            int count=0;
            foreach(Transform rock in group.Cast<Transform>().ToArray())
            {
                if(!rock.name.StartsWith(Models[1],StringComparison.Ordinal))continue;
                var bounds=BoundsOf(rock.gameObject);
                var direction=Vector3.ProjectOnPlane(bounds.center-center,Vector3.up).normalized;
                if(direction.sqrMagnitude<.001f)continue;
                var rim=outline.OrderBy(p=>Vector3.ProjectOnPlane(p-bounds.center,Vector3.up).sqrMagnitude).First();
                // Move back under the broad shoulder. Shorten the vertical rock relief so its
                // bottom does not hang as an isolated column below the faceted body.
                Undo.RecordObject(rock,"Root foreground cliff");
                rock.localScale=Vector3.Scale(rock.localScale,new Vector3(1.12f,ruin?.70f:.83f,1.15f));
                var after=BoundsOf(rock.gameObject);
                var target=rim-direction*(ruin?1.25f:.85f);
                target.y=rim.y-.24f;
                rock.position+=target-new Vector3(after.center.x,after.max.y,after.center.z);
                if(PrefabUtility.IsPartOfPrefabInstance(rock))PrefabUtility.RecordPrefabInstancePropertyModifications(rock);
                count++;
            }
            Group(group,ScenicRefineV10);
            return count;
        }

        // Replace the horizontal rectangular lip and vertical sheet with one continuous,
        // narrowing waterfall mesh. Reuse the V8 mouth and grounding, preserving the pond.
        static bool LotusRefineV10(Transform meadow)
        {
            var group=meadow.Find(CloseupMarkerV8);
            if(group==null || group.Find(ScenicRefineV10)!=null)return false;
            var lip=group.Find("LotusWaterfallLip_v8");
            var fall=meadow.Find(SeamMarker+"/V5_Fall_Lotus_Waterfall_PROXY");
            if(lip==null || fall==null)return false;
            var lf=lip.GetComponent<MeshFilter>();var fr=fall.GetComponent<MeshRenderer>();
            if(lf==null || lf.sharedMesh==null || fr==null || fr.sharedMaterial==null)return false;
            var verts=lf.sharedMesh.vertices;
            if(verts.Length!=4)return false;
            var inner=(lip.TransformPoint(verts[0])+lip.TransformPoint(verts[1]))*.5f;
            var outer=(lip.TransformPoint(verts[2])+lip.TransformPoint(verts[3]))*.5f;
            var along=Vector3.ProjectOnPlane(outer-inner,Vector3.up).normalized;
            if(along.sqrMagnitude<.001f)return false;
            var lateral=Vector3.Cross(Vector3.up,along).normalized;
            var bounds=fr.bounds;
            float width=Vector3.Distance(lip.TransformPoint(verts[0]),lip.TransformPoint(verts[1]))*.76f;
            if(width<.1f)return false;
            float drop=Mathf.Max(1f,outer.y-bounds.min.y);
            // The upper few rows flow over the rounded stone lip, then curve down.
            var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            const int rows=28,cols=8;
            for(int row=0;row<=rows;row++)
            {
                float f=row/(float)rows;
                Vector3 p;
                if(f<.22f)
                {
                    float u=f/.22f;
                    p=Vector3.Lerp(inner,outer,u);
                    p.y=inner.y-.15f*u*u;
                }
                else
                {
                    float u=(f-.22f)/.78f;
                    p=outer+along*(.15f*Mathf.Sin(u*Mathf.PI*.5f));
                    p.y=inner.y-.15f-(drop-.15f)*u;
                }
                float w=width*Mathf.Lerp(1,.82f,Mathf.SmoothStep(0,1,f))*(1+.045f*Mathf.Sin(f*16));
                for(int col=0;col<=cols;col++)
                {
                    float u=col/(float)cols;
                    var pt=p+lateral*((u-.5f)*w)+along*(.035f*Mathf.Sin(u*14+f*9)*Mathf.SmoothStep(0,1,f));
                    v.Add(group.InverseTransformPoint(pt));uv.Add(new Vector2(u,1-f));
                    if(row>0 && col>0)
                    {int d=row*(cols+1)+col,b=d-1,a=b-(cols+1),e=d-(cols+1);tri.AddRange(new[]{a,b,e,e,b,d});}
                }
            }
            var material=CopyV4("LotusFlow_v10",fr.sharedMaterial);
            ColorV4(material,"_BaseColor",new Color(.43f,.73f,.78f,.68f));
            SetV4(material,"_Speed",.72f);SetV4(material,"_Ribbon",0);
            EditorUtility.SetDirty(material);
            var water=SaveVisualMesh(group,"LotusContinuousFlow_v10",v,uv,tri,material);
            water.shadowCastingMode=ShadowCastingMode.Off;water.receiveShadows=false;
            HideArt(lip.GetComponent<MeshRenderer>());HideArt(fr);
            foreach(var rr in meadow.GetComponentsInChildren<MeshRenderer>(true))
                if(rr.name=="Lotus_Waterfall_PROXY" || rr.name=="V3_Curtain_Lotus_Waterfall_PROXY")HideArt(rr);
            Group(group,ScenicRefineV10);
            return true;
        }

        static bool RefineScenicV10(Scene scene,Transform meadow,Transform ocean,Transform ruins)
        {
            int roots=RootForegroundV10(ocean,"Crystal_Abyss",false)+RootForegroundV10(ruins,"Ruined_Plateau",true);
            bool fall=LotusRefineV10(meadow);
            if(roots>0 || fall)Debug.Log($"[Dravio Scenic v10] {roots} foreground rocks rooted; continuous lotus waterfall={fall}.");
            return roots>0 || fall;
        }

    }
}
