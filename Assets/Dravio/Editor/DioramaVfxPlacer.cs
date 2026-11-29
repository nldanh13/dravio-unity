using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dravio.EditorTools
{
    /// <summary>
    /// Dravio &gt; Công cụ &gt; Diorama &gt; Place 7 VFX At Landmarks: drops every Art/VFX prefab next to its landmark (LM_*) in the open
    /// diorama scene, under 08_VFX_Atmosphere_PLACEHOLDERS when present. Skips prefabs already in the scene. Undoable.
    /// Dravio &gt; Công cụ &gt; Diorama &gt; Add Island Camera To Main Camera: adds <see cref="IslandCamera"/> to the MainCamera.
    /// Editor only; nothing here edits WorldDiorama data.
    /// </summary>
    internal static class DioramaVfxPlacer
    {
        const string Folder="Assets/Dravio/Art/VFX/";

        [MenuItem("Dravio/Công cụ/Diorama/Place 7 VFX At Landmarks")]
        internal static void PlaceAll()
        {
            if(EditorApplication.isPlaying){EditorUtility.DisplayDialog("Dravio VFX","Stop Play mode first: objects added in Play mode are lost.","OK");return;}
            var all=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            var parent=all.FirstOrDefault(t=>t.name=="08_VFX_Atmosphere_PLACEHOLDERS");
            int placed=0,skipped=0;
            foreach(var preset in DioramaVfxPresets.All)
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+preset.Prefab+".prefab");
                if(prefab==null){Debug.LogError($"Dravio VFX: missing prefab {Folder}{preset.Prefab}.prefab");continue;}
                // Already placed: same name, or an instance of this prefab asset (renamed prefabs keep their GUID).
                if(all.Any(t=>t!=null && (t.name==preset.Prefab || PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject)==prefab))){skipped++;continue;}
                var landmark=all.FirstOrDefault(t=>t.name==preset.Landmark)
                    ?? all.FirstOrDefault(t=>t!=null && preset.AltTargets.Any(n=>t.name.StartsWith(n,System.StringComparison.Ordinal)));
                Vector3 basePoint;
                if(landmark!=null)basePoint=landmark.position;
                else
                {
                    var a=DioramaCameraMath.TargetOf(preset.Anchor);
                    basePoint=new Vector3(a.X,a.Y,a.Z);
                    Debug.LogWarning($"Dravio VFX: landmark {preset.Landmark} not found; {preset.Prefab} placed at the {preset.Anchor} anchor.");
                }
                var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent!=null?parent:null);
                go.transform.position=basePoint+new Vector3(preset.LandmarkOffset.X,preset.LandmarkOffset.Y,preset.LandmarkOffset.Z);
                Undo.RegisterCreatedObjectUndo(go,"Place diorama VFX");
                placed++;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"Dravio VFX: placed {placed}, already in scene {skipped}. Press Play to see them (built at runtime). Save the scene to keep them.");
        }

        [MenuItem("Dravio/Công cụ/Diorama/Add Island Camera To Main Camera")]
        internal static void AddIslandCamera()
        {
            if(EditorApplication.isPlaying){EditorUtility.DisplayDialog("Dravio camera","Stop Play mode first.","OK");return;}
            var cam=Camera.main;
            if(cam==null){EditorUtility.DisplayDialog("Dravio camera","No enabled camera tagged MainCamera in the open scene.","OK");return;}
            if(cam.GetComponent<IslandCamera>()==null)Undo.AddComponent<IslandCamera>(cam.gameObject);
            Selection.activeGameObject=cam.gameObject;
            EditorSceneManager.MarkSceneDirty(cam.gameObject.scene);
            Debug.Log($"Dravio camera: IslandCamera on {cam.name}. Play, then press 1-5 or click the anchor buttons (top-left).");
        }
    }
}
