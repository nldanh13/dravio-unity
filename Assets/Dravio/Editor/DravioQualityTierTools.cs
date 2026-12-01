using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Dravio.EditorTools
{
    /// <summary>
    /// Docs/DRAVIO_SAVE_PERFORMANCE_AND_RELEASE_SPEC.md section 2 (Low / Medium / High) and the LOD + shadow rules.
    /// Dravio &gt; Công cụ &gt; Quality &gt; Create URP Quality Tiers copies Assets/Settings/PC_RPAsset into three assets and sets
    /// render scale, MSAA, shadow resolution, soft shadows, shadow distance and cascades from <see cref="DravioQualityTiers"/>.
    /// The original PC / Mobile assets are left untouched.
    /// </summary>
    internal static class DravioQualityTierTools
    {
        const string Source="Assets/Settings/PC_RPAsset.asset";
        const string Folder="Assets/Settings";

        static string PathOf(DravioQualityTier t)=>$"{Folder}/{DravioQualityTiers.AssetName(t)}.asset";

        [MenuItem("Dravio/Công cụ/Quality/Create URP Quality Tiers")]
        static void CreateTiers()
        {
            if(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Source)==null){Debug.LogError("Dravio quality: "+Source+" not found.");return;}
            var lines=new System.Collections.Generic.List<string>();
            foreach(DravioQualityTier t in System.Enum.GetValues(typeof(DravioQualityTier)))
            {
                string path=PathOf(t);
                if(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path)==null && !AssetDatabase.CopyAsset(Source,path))
                {Debug.LogError("Dravio quality: could not copy "+Source+" to "+path);continue;}
                var asset=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                Apply(asset,DravioQualityTiers.Of(t));
                lines.Add($"{t}: scale {asset.renderScale:0.##}, MSAA {asset.msaaSampleCount}x, shadows {asset.mainLightShadowmapResolution} / {asset.shadowDistance:0} m / {asset.shadowCascadeCount} cascades");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Dravio quality: tiers written to "+Folder+"\n - "+string.Join("\n - ",lines)+
                      "\nNext: Dravio > Công cụ > Quality > Add Quality Controller To Scene.");
        }

        internal static string OnlinePath(DravioQualityTier tier)=>Folder+"/URP_Dravio_Online_"+tier+".asset";
        internal static bool EnsureOnlineTiers()
        {
            if(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Source)==null)return false;
            foreach(DravioQualityTier tier in System.Enum.GetValues(typeof(DravioQualityTier)))
            {
                string path=OnlinePath(tier);
                if(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path)!=null)continue;
                if(!AssetDatabase.CopyAsset(Source,path))return false;
                var asset=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if(asset==null)return false;
                Apply(asset,DravioQualityTiers.Of(tier));
                var so=new SerializedObject(asset);
                if(tier!=DravioQualityTier.High)
                {
                    Set(so,"m_RenderScale",tier==DravioQualityTier.Low?.80f:.90f);
                    Set(so,"m_ShadowDistance",tier==DravioQualityTier.Low?35f:55f);
                    SetInt(so,"m_ShadowCascadeCount",tier==DravioQualityTier.Low?1:2);
                    SetInt(so,"m_AdditionalLightShadowsSupported",0);
                    SetInt(so,"m_AdditionalLightsPerObjectLimit",tier==DravioQualityTier.Low?0:2);
                    SetInt(so,"m_SoftShadowsSupported",tier==DravioQualityTier.Low?0:1);
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
            }
            AssetDatabase.SaveAssets();
            return true;
        }
        static void Apply(UniversalRenderPipelineAsset asset,DravioQualityProfile p)
        {
            var so=new SerializedObject(asset);
            Set(so,"m_RenderScale",p.RenderScale);
            SetInt(so,"m_MSAA",p.Msaa);
            SetInt(so,"m_MainLightShadowmapResolution",p.ShadowResolution);
            Set(so,"m_ShadowDistance",p.ShadowDistance);
            SetInt(so,"m_ShadowCascadeCount",p.ShadowCascades);
            Set(so,"m_Cascade2Split",DravioQualityTiers.TwoCascadeSplit);
            var c4=so.FindProperty("m_Cascade4Split");
            if(c4!=null)c4.vector3Value=new Vector3(DravioQualityTiers.FourCascadeSplits[0],DravioQualityTiers.FourCascadeSplits[1],DravioQualityTiers.FourCascadeSplits[2]);
            SetInt(so,"m_SoftShadowsSupported",1);
            SetInt(so,"m_SoftShadowQuality",p.SoftShadowQuality+1); // URP enum: 1 Low, 2 Medium, 3 High
            SetInt(so,"m_UseSRPBatcher",1);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        static void Set(SerializedObject so,string name,float v){var p=so.FindProperty(name);if(p!=null)p.floatValue=v;else Debug.LogWarning("Dravio quality: field "+name+" missing");}
        static void SetInt(SerializedObject so,string name,int v)
        {
            var p=so.FindProperty(name);
            if(p==null){Debug.LogWarning("Dravio quality: field "+name+" missing");return;}
            if(p.propertyType==SerializedPropertyType.Boolean)p.boolValue=v!=0;
            else if(p.propertyType==SerializedPropertyType.Enum)p.enumValueFlag=v;
            else p.intValue=v;
        }

        [MenuItem("Dravio/Công cụ/Quality/Add Quality Controller To Scene")]
        static void AddController()
        {
            var c=Object.FindFirstObjectByType<DravioQualityController>();
            if(c==null)
            {
                var go=new GameObject("DravioQuality");
                Undo.RegisterCreatedObjectUndo(go,"Add Dravio Quality Controller");
                c=go.AddComponent<DravioQualityController>();
            }
            Undo.RecordObject(c,"Assign Dravio quality tiers");
            c.low=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PathOf(DravioQualityTier.Low));
            c.medium=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PathOf(DravioQualityTier.Medium));
            c.high=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PathOf(DravioQualityTier.High));
            if(c.low==null || c.medium==null || c.high==null)Debug.LogWarning("Dravio quality: run Create URP Quality Tiers first; some tier assets are missing.");
            EditorSceneManager.MarkSceneDirty(c.gameObject.scene);
            Selection.activeObject=c;
            Debug.Log("Dravio quality: controller ready (default Medium, saved per device in PlayerPrefs).");
        }

        // Names (case-insensitive) of small props that should not cast shadows: flowers, lotus pads, small coral, foam,
        // grass tufts, pebbles, mushrooms, sparkles.
        static readonly string[] NoShadowNames={"flower","lotus","lily","coral","foam","grass","tuft","pebble","mushroom","petal","sparkle","ripple","clover"};
        // Objects that get a LODGroup when they have none: trees, rocks/cliffs and large buildings.
        static readonly string[] LodNames={"tree","rock","cliff","cottage","greenhouse","tower","arch","shrine","portal","gate","dock","windmill","bridge"};

        internal static bool IsSmallProp(string name){name=name.ToLowerInvariant();return NoShadowNames.Any(name.Contains);}
        internal static bool WantsLod(string name){name=name.ToLowerInvariant();return LodNames.Any(name.Contains);}

        [MenuItem("Dravio/Công cụ/Quality/Apply LOD + Shadow Rules To Open Scene")]
        static void ApplyRules()
        {
            int lights=0,noShadow=0,lodGroups=0;
            foreach(var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(l.type==LightType.Directional || l.shadows==LightShadows.None)continue;
                Undo.RecordObject(l,"Dravio shadow rules");l.shadows=LightShadows.None;lights++;
            }
            foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(r.shadowCastingMode==ShadowCastingMode.Off || !IsSmallProp(r.name) && !IsSmallProp(r.transform.parent!=null?r.transform.parent.name:""))continue;
                Undo.RecordObject(r,"Dravio shadow rules");r.shadowCastingMode=ShadowCastingMode.Off;noShadow++;
            }
            foreach(var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(!WantsLod(t.name) || t.GetComponent<LODGroup>()!=null || t.GetComponentInParent<LODGroup>()!=null)continue;
                var rs=t.GetComponentsInChildren<MeshRenderer>(true);
                if(rs.Length==0 || t.parent!=null && WantsLod(t.parent.name))continue; // the outermost match owns the group
                var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
                if(b.size.y<2f)continue; // small decorations are not worth a LODGroup
                var g=Undo.AddComponent<LODGroup>(t.gameObject);
                g.SetLODs(new[]{new LOD(DravioQualityTiers.CullThreshold,rs)});
                g.fadeMode=LODFadeMode.None;
                g.RecalculateBounds();
                lodGroups++;
            }
            EditorSceneManager.MarkAllScenesDirty();
            Debug.Log($"Dravio quality rules: {lights} point/spot light(s) set to no shadows, {noShadow} small prop renderer(s) no longer cast, "+
                      $"{lodGroups} LODGroup(s) added (LOD0 + cull; LOD1 at {DravioQualityTiers.Lod1Distance:0} m needs a _LOD1 model). Save the scene to keep it.");
        }
    }
}
