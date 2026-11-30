using System.Collections.Generic;
using Dravio.Character;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio.EditorTools
{
    // Only repair missing texture bindings in generated character materials when
    // a matching original pipeline base-colour texture exists. Never swap rigs,
    // mutate a textured custom material, or apply a different model's UV map.
    internal static class GameplayModelAssetRepair
    {
        [MenuItem("Dravio/Công cụ/Character/Repair gameplay material bindings")]
        static void Menu()=>Repair(SceneManager.GetActiveScene());

        internal static void Repair(Scene scene)
        {
            if(!scene.IsValid()||!scene.isLoaded)return;
            var checkedMaterials=new HashSet<Material>();int repaired=0,missing=0;
            foreach(var root in scene.GetRootGameObjects())
                foreach(var manager in root.GetComponentsInChildren<DragonVisualManager>(true))
                {
                    if(manager.catalog==null)continue;
                    foreach(var entry in manager.catalog.entries)
                    {
                        if(entry==null||entry.prefab==null||string.IsNullOrEmpty(entry.speciesId))continue;
                        string stem="DRG_"+entry.speciesId+"_Unstaged";
                        string texPath="Assets/Dravio/Character/Imported/Dragons/"+entry.speciesId+"/Unstaged/"+stem+"_BaseColor.png";
                        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                        if(tex==null)continue;
                        foreach(var r in entry.prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        {
                            if(r.sharedMesh==null||!r.sharedMesh.name.StartsWith(stem,System.StringComparison.Ordinal))continue;
                            foreach(var mat in r.sharedMaterials)
                            {
                                if(mat==null){missing++;continue;}
                                if(!checkedMaterials.Add(mat))continue;
                                string path=AssetDatabase.GetAssetPath(mat);
                                if(path!="Assets/Dravio/Character/Materials/"+stem+".mat")continue;
                                if(!mat.HasProperty("_BaseMap")){missing++;continue;}
                                var current=mat.GetTexture("_BaseMap");
                                if(current!=null && !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(current)))continue;
                                Undo.RecordObject(mat,"Repair Dravio base texture");
                                mat.SetTexture("_BaseMap",tex);
                                EditorUtility.SetDirty(mat);repaired++;
                            }
                        }
                    }
                }
            if(repaired>0)AssetDatabase.SaveAssets();
            Debug.Log("[Dravio v18] Repaired "+repaired+" generated material bindings. Unresolved matching renderers: "+missing+". Inspect actual live rig/texture in Play Mode.");
        }
    }
}
