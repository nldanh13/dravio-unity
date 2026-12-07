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
    // v12: Matte hand-painted look. No plastic gloss on anything except water, glass and crystal.
    //  * URP/Lit family: smoothness 0, metallic 0, specular highlights + environment reflections off.
    //  * Dravio stylized shaders: no soft highlight / sheen, faint albedo-tinted rim, warm violet shadow.
    //  * Read-only imported materials (glTFast GLB, FBX sub-assets) get an editable matte copy on the
    //    Dravio stylized surface shader, re-bound in the scene (the source asset is never modified).
    //  * Scenic global volume: softer grade. Lotus pond: sphere rim stones replaced by foliage clumps.
    public static partial class TerrainBeautyPass
    {
        const string MatteMarkerV12="MattePainted_v12";
        const string MatteFolderV12="Assets/Dravio/Art/MattePainted";
        static readonly string[] GlossKeepV12={"water","glass","crystal","caustic","waterfall"};
        static readonly Color MatteShadowTintV12=new Color(.72f,.70f,.90f,1f);

        [MenuItem("Dravio/Công cụ/Art/Apply Matte Hand-Painted Pass (v12)")]
        static void ApplyMatteMenuV12()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var scene=SceneManager.GetActiveScene();
            if(ApplyMatteV12(scene)){AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);Debug.Log("[Dravio v12] Matte pass applied. Save the scene.");}
            else Debug.Log("[Dravio v12] Matte pass: nothing to change.");
        }

        /// <summary>True for water, greenhouse glass and crystal materials, which keep specular/reflection.</summary>
        internal static bool KeepsGlossV12(Material m)
        {
            if(m==null || m.shader==null)return true;
            string id=(m.name+" "+m.shader.name).ToLowerInvariant();
            return GlossKeepV12.Any(id.Contains);
        }

        static bool IsLitFamilyV12(Shader s)=>s!=null &&
            (s.name=="Universal Render Pipeline/Lit" || s.name=="Universal Render Pipeline/Simple Lit" || s.name=="Universal Render Pipeline/Complex Lit");
        static bool IsDravioLitV12(Shader s)=>s!=null &&
            (s.name=="Dravio/Diorama/SG_Dravio_StylizedSurface" || s.name=="Dravio/Diorama/Stylized Foliage" ||
             s.name=="Dravio/Environment/Painterly Lit" || s.name=="Dravio/Character/Stylized Lit");
        static bool IsGltfV12(Shader s)=>s!=null && s.name.IndexOf("gltf",StringComparison.OrdinalIgnoreCase)>=0;

        static bool FloatV12(Material m,string p,float v)
        {
            if(!m.HasProperty(p) || Mathf.Approximately(m.GetFloat(p),v))return false;
            m.SetFloat(p,v);return true;
        }
        static bool KeywordV12(Material m,string k,bool on)
        {
            if(m.IsKeywordEnabled(k)==on)return false;
            if(on)m.EnableKeyword(k);else m.DisableKeyword(k);return true;
        }

        /// <summary>Applies the matte rules to an editable material. Returns whether anything changed.</summary>
        static bool MakeMatteV12(Material m)
        {
            if(m==null || KeepsGlossV12(m))return false;
            bool c=false;
            if(IsLitFamilyV12(m.shader))
            {
                c|=FloatV12(m,"_Smoothness",0f);c|=FloatV12(m,"_Glossiness",0f);c|=FloatV12(m,"_Metallic",0f);
                c|=FloatV12(m,"_SpecularHighlights",0f);c|=FloatV12(m,"_EnvironmentReflections",0f);
                c|=KeywordV12(m,"_SPECULARHIGHLIGHTS_OFF",true);c|=KeywordV12(m,"_ENVIRONMENTREFLECTIONS_OFF",true);
                // A metallic/gloss map overrides the factors (metallic is read straight from it): drop it.
                if(m.HasProperty("_MetallicGlossMap") && m.GetTexture("_MetallicGlossMap")!=null){m.SetTexture("_MetallicGlossMap",null);c=true;}
                c|=KeywordV12(m,"_METALLICSPECGLOSSMAP",false);
                if(m.HasProperty("_SpecColor") && m.GetColor("_SpecColor")!=Color.black){m.SetColor("_SpecColor",Color.black);c=true;}
                c|=KeywordV12(m,"_SPECULAR_COLOR",false);c|=KeywordV12(m,"_SPECGLOSSMAP",false);
            }
            else if(IsDravioLitV12(m.shader))
            {
                c|=FloatV12(m,"_SpecStrength",0f);c|=FloatV12(m,"_SoftSheen",0f);
                if(m.HasProperty("_RimStrength") && m.GetFloat("_RimStrength")>.04f){m.SetFloat("_RimStrength",.04f);c=true;}
                if(m.HasProperty("_ShadowTint") && m.GetColor("_ShadowTint")!=MatteShadowTintV12){m.SetColor("_ShadowTint",MatteShadowTintV12);c=true;}
            }
            else return false;
            if(c)EditorUtility.SetDirty(m);
            return c;
        }

        static bool EditableV12(Material m)
        {
            string path=AssetDatabase.GetAssetPath(m);
            return !string.IsNullOrEmpty(path) && path.EndsWith(".mat",StringComparison.OrdinalIgnoreCase) && !AssetDatabase.IsSubAsset(m);
        }

        static Texture FirstTextureV12(Material m,params string[] names)
        {
            foreach(var n in names)if(m.HasProperty(n) && m.GetTexture(n)!=null)return m.GetTexture(n);
            return null;
        }
        static Color FirstColorV12(Material m,params string[] names)
        {
            foreach(var n in names)if(m.HasProperty(n))return m.GetColor(n);
            return Color.white;
        }

        /// <summary>Editable matte stand-in for a read-only (imported) material, on the Dravio stylized surface.</summary>
        static Material MatteCopyV12(Material source,Dictionary<Material,Material> cache)
        {
            if(cache.TryGetValue(source,out var done))return done;
            Material result=null;
            Directory.CreateDirectory(MatteFolderV12);
            string safe=new string(source.name.Select(ch=>char.IsLetterOrDigit(ch)||ch=='_'?ch:'_').ToArray());
            string guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
            string path=$"{MatteFolderV12}/M_Matte_{safe}_{(guid.Length>=8?guid.Substring(0,8):"scene")}.mat";
            if(IsLitFamilyV12(source.shader))
            {
                result=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(result==null){result=new Material(source);AssetDatabase.CreateAsset(result,path);}
                else{result.shader=source.shader;result.CopyPropertiesFromMaterial(source);}
                MakeMatteV12(result);
            }
            else if(IsGltfV12(source.shader) || IsDravioLitV12(source.shader))
            {
                var shader=Shader.Find("Dravio/Diorama/SG_Dravio_StylizedSurface");
                if(shader==null)return cache[source]=null;
                result=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(result==null)
                {
                    result=IsDravioLitV12(source.shader)?new Material(source):new Material(shader);
                    AssetDatabase.CreateAsset(result,path);
                }
                if(IsDravioLitV12(source.shader)){result.shader=source.shader;result.CopyPropertiesFromMaterial(source);}
                else
                {
                    var tex=FirstTextureV12(source,"baseColorTexture","_BaseMap","_MainTex","_BaseColorMap");
                    result.SetTexture("_BaseMap",tex);
                    var color=FirstColorV12(source,"baseColorFactor","_BaseColor","_Color");color.a=1;
                    result.SetColor("_BaseColor",color);
                    // glTF alpha MASK keeps its cut-out leaves/petals.
                    bool clip=source.IsKeywordEnabled("_ALPHATEST_ON") || source.HasProperty("alphaCutoff") && source.GetFloat("alphaCutoff")>0f && source.renderQueue>=2450 && source.renderQueue<3000;
                    result.SetFloat("_AlphaClip",clip?1:0);KeywordV12(result,"_ALPHATEST_ON",clip);
                    if(clip && source.HasProperty("alphaCutoff"))result.SetFloat("_Cutoff",source.GetFloat("alphaCutoff"));
                    result.SetFloat("_Cull",source.doubleSidedGI || source.HasProperty("_CullMode") && source.GetFloat("_CullMode")==0?0:2);
                    result.SetFloat("_GroundDetail",.08f);
                }
                MakeMatteV12(result);
            }
            if(result!=null)EditorUtility.SetDirty(result);
            return cache[source]=result;
        }

        /// <summary>Matte rules on every renderer of the scene plus the project's Dravio art materials (dragons spawn from prefabs).</summary>
        static int MatteMaterialsV12(Scene scene,out int rebound,out List<string> kept)
        {
            int changed=0;rebound=0;kept=new List<string>();
            var seen=new HashSet<Material>();
            foreach(var g in AssetDatabase.FindAssets("t:Material",new[]{"Assets/Dravio/Art","Assets/Dravio/Environment"}))
            {
                var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
                if(m==null || !EditableV12(m) || !seen.Add(m))continue;
                if(KeepsGlossV12(m)){if(IsLitFamilyV12(m.shader)||IsGltfV12(m.shader))kept.Add(m.name);continue;}
                if(MakeMatteV12(m))changed++;
            }
            var cache=new Dictionary<Material,Material>();
            foreach(var r in scene.GetRootGameObjects().SelectMany(go=>go.GetComponentsInChildren<Renderer>(true)))
            {
                if(r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer)continue;
                var mats=r.sharedMaterials;bool swap=false;
                for(int i=0;i<mats.Length;i++)
                {
                    var m=mats[i];
                    if(m==null || KeepsGlossV12(m))continue;
                    if(EditableV12(m)){if(seen.Add(m) && MakeMatteV12(m))changed++;continue;}
                    if(!IsLitFamilyV12(m.shader) && !IsGltfV12(m.shader) && !IsDravioLitV12(m.shader))continue;
                    var copy=MatteCopyV12(m,cache);
                    if(copy!=null && copy!=m){mats[i]=copy;swap=true;}
                }
                if(swap){AssignV4(r,mats);rebound++;}
            }
            return changed;
        }

        static bool MatteVolumeV12(Scene scene)
        {
            var volume=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Volume>(true))
                .FirstOrDefault(v=>v.name=="URP_GlobalVolume" && v.isGlobal && v.gameObject.activeInHierarchy);
            var profile=volume!=null?volume.sharedProfile:null;
            if(profile==null || string.IsNullOrEmpty(AssetDatabase.GetAssetPath(profile)))return false;
            bool c=false;
            if(!profile.TryGet<ColorAdjustments>(out var color)){color=profile.Add<ColorAdjustments>(true);AssetDatabase.AddObjectToAsset(color,profile);c=true;}
            if(!profile.TryGet<ShadowsMidtonesHighlights>(out var smh)){smh=profile.Add<ShadowsMidtonesHighlights>(true);AssetDatabase.AddObjectToAsset(smh,profile);c=true;}
            void F(FloatParameter p,float v){if(!p.overrideState || !Mathf.Approximately(p.value,v)){p.Override(v);c=true;}}
            void V(Vector4Parameter p,Vector4 v){if(!p.overrideState || p.value!=v){p.Override(v);c=true;}}
            if(!color.active || !smh.active){color.active=true;smh.active=true;c=true;}
            F(color.postExposure,-.05f);F(color.saturation,4f);
            V(smh.shadows,new Vector4(.95f,.96f,1.03f,0f));V(smh.highlights,new Vector4(1.03f,1.01f,.96f,0f));
            if(c){EditorUtility.SetDirty(color);EditorUtility.SetDirty(smh);EditorUtility.SetDirty(profile);}
            return c;
        }

        // The old pond rim: Unity sphere primitives (Rim_N + PondPebble_N) in a smooth green ring.
        static bool LotusEdgeV12(Scene scene,Transform meadow,Transform group)
        {
            var pond=meadow.Find("Landmarks/LM_LotusPond");
            var basin=pond!=null?pond.Find("WaterBasin"):null;
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+Models[2]+".obj");
            var clumpMat=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_"+Models[2]+".mat");
            if(basin==null || model==null || clumpMat==null)return false;
            var water=BoundsOf(basin.gameObject);
            bool Sphere(Transform t)
            {
                var f=t.GetComponent<MeshFilter>();
                return f!=null && f.sharedMesh!=null && f.sharedMesh.name=="Sphere" &&
                    (t.name.StartsWith("Rim_",StringComparison.Ordinal) || t.name.StartsWith("PondPebble_",StringComparison.Ordinal));
            }
            var stones=meadow.GetComponentsInChildren<Transform>(true).Where(Sphere).ToArray();
            if(stones.Length==0)return false;
            var spots=new List<(Vector3 p,float w)>();
            foreach(var t in stones)
            {
                var r=t.GetComponent<Renderer>();
                if(t.gameObject.activeInHierarchy && r!=null && r.enabled)
                    spots.Add((r.bounds.center,Mathf.Max(r.bounds.size.x,r.bounds.size.z)));
            }
            foreach(var t in stones)Undo.DestroyObjectImmediate(t.gameObject);
            var cap=meadow.Find("Main_Plateau")!=null?new Cap(meadow.Find("Main_Plateau")):null;
            var used=new List<Vector3>();int placed=0;
            foreach(var (p0,w0) in spots.OrderBy(s=>Mathf.Atan2(s.p.z-water.center.z,s.p.x-water.center.x)))
            {
                var outward=Vector3.ProjectOnPlane(p0-water.center,Vector3.up).normalized;
                var p=p0+outward*.18f; // sit on the bank, not in the water
                // v18: one clump per 1.8 m of bank (was .9 m); the ring of 18 clumps read as clutter.
                if(used.Any(q=>Vector3.ProjectOnPlane(q-p,Vector3.up).magnitude<1.8f))continue;
                p.y=cap!=null && cap.Height(new Vector2(p.x,p.z),out float h)?h:water.max.y;
                float w=Mathf.Clamp(w0*1.15f,.8f,1.7f);
                PlaceRockV4(scene,model,group,p-Vector3.up*.03f,new Vector3(w,w*.55f,w),placed*137.5f,clumpMat,false);
                used.Add(p);placed++;
            }
            Debug.Log($"[Dravio v12] Lotus pond: removed {stones.Length} sphere rim stones, placed {placed} {Models[2]}.");
            return true;
        }

        static void ReportCherryV12(Transform meadow)
        {
            var cherry=meadow.GetComponentsInChildren<Renderer>(true)
                .Where(r=>r.enabled && r.transform.GetComponentsInParent<Transform>(true).Any(t=>t.name.StartsWith(CherryIdV8,StringComparison.Ordinal)))
                .SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Distinct().ToArray();
            var glossy=cherry.Where(m=>IsGltfV12(m.shader) || IsLitFamilyV12(m.shader) && (m.GetFloat("_Smoothness")>0f || !m.IsKeywordEnabled("_SPECULARHIGHLIGHTS_OFF"))).ToArray();
            if(glossy.Length==0)Debug.Log($"[Dravio v12] Cherry canopy: {cherry.Length} material(s), all matte (no specular, no reflections).");
            else Debug.LogWarning("[Dravio v12] Cherry canopy still glossy: "+string.Join(", ",glossy.Select(m=>m.name)));
        }

        static bool ApplyMatteV12(Scene scene)
        {
            if(!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)return false;
            bool changed=false;
            int mats=MatteMaterialsV12(scene,out int rebound,out var kept);
            changed|=mats>0 || rebound>0;
            changed|=MatteVolumeV12(scene);
            var meadow=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="03_Zone1_OriginMeadow")?.transform;
            if(meadow!=null)
            {
                var holder=meadow.Find(MatteMarkerV12);
                if(holder==null || holder.Find("LotusEdge")==null)
                {
                    Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();
                    try
                    {
                        if(holder==null)holder=Group(meadow,MatteMarkerV12);
                        var g=Group(holder,"LotusEdge");
                        if(LotusEdgeV12(scene,meadow,g)){Undo.CollapseUndoOperations(undo);changed=true;}
                        else Undo.RevertAllDownToGroup(undo);
                    }
                    catch(Exception e){Undo.RevertAllDownToGroup(undo);Debug.LogWarning("[Dravio v12] LotusEdge: "+e.Message);}
                }
                ReportCherryV12(meadow);
            }
            if(mats>0 || rebound>0)
                Debug.Log($"[Dravio v12] Matte: {mats} material(s) updated, {rebound} renderer(s) bound to matte copies. Kept gloss: {(kept.Count==0?"none":string.Join(", ",kept.Distinct()))}.");
            return changed;
        }
    }
}
