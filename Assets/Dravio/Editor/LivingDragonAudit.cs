using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Character;
using UnityEditor;
using UnityEngine;

namespace Dravio.EditorTools
{
    // Non-destructive audit of actual locally imported Unity objects, not source PNG names.
    internal static class LivingDragonAudit
    {
        [MenuItem("Dravio/Công cụ/Character/Audit living dragon visuals")]
        static void Audit()
        {
            var catalog=AssetDatabase.LoadAssetAtPath<DragonVisualCatalog>("Assets/Dravio/Character/Data/DragonVisualCatalog.asset");
            if(catalog==null){Debug.LogError("[Dravio v21] No generated DragonVisualCatalog. Import the living asset batch manifest first.");return;}
            int issues=0,entries=0;
            foreach(var entry in catalog.entries)
            {
                if(entry==null||entry.prefab==null){issues++;Debug.LogWarning("Empty dragon catalog entry");continue;}
                entries++;
                var id=entry.speciesId+"/"+entry.stage;
                var seen=new HashSet<Renderer>();
                var groups=entry.prefab.GetComponentsInChildren<LODGroup>(true);
                if(groups.Length==0){issues++;Debug.LogWarning(id+" has no LODGroup",entry.prefab);}
                foreach(var group in groups)foreach(var lod in group.GetLODs())foreach(var r in lod.renderers)
                {
                    if(r==null){issues++;Debug.LogWarning(id+" missing LOD renderer",entry.prefab);continue;}
                    if(!seen.Add(r))continue;
                    foreach(var mat in r.sharedMaterials)
                    {
                        if(mat==null){issues++;Debug.LogWarning(id+" "+r.name+" missing material",entry.prefab);continue;}
                        if(!mat.HasProperty("_BaseMap")||mat.GetTexture("_BaseMap")==null||
                            string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mat.GetTexture("_BaseMap"))))
                        {issues++;Debug.LogWarning(id+" "+r.name+" unbound base texture: "+mat.name,entry.prefab);}
                    }
                    if(r is SkinnedMeshRenderer sk&&(sk.sharedMesh==null||sk.bones.Any(b=>b==null)))
                    {issues++;Debug.LogWarning(id+" "+r.name+" incomplete skin/bones",entry.prefab);}
                }
                if(entry.rigged)
                {
                    var animator=entry.prefab.GetComponentInChildren<Animator>(true);
                    if(animator==null||animator.runtimeAnimatorController==null)
                    {issues++;Debug.LogWarning(id+" rigged but missing animator/controller",entry.prefab);}
                    if(entry.clips==null||!entry.clips.Contains("Idle"))
                    {issues++;Debug.LogWarning(id+" missing declared Idle clip",entry.prefab);}
                }
                else Debug.Log(id+" static catalog entry (no authored animation)",entry.prefab);
            }
            Debug.Log("[Dravio v21] Audited "+entries+" catalog entries, "+issues+" warnings. This is a binding audit, not rendered animation QA.");
        }
    }
}
