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
    public static partial class WorldDioramaSilhouettePreviewBuilder
    {
        // Phase 3: reuse authored static art, not new greybox shapes. Copy only
        // transforms and mesh renderer data, never prefab scripts/colliders.
        [MenuItem("Dravio/Công cụ/Worlds/Apply Existing 3D Art to Diorama Preview")]
        public static void ApplyExistingArt()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=ScenePath || SceneManager.sceneCount!=1)
            { Debug.LogError("Open the isolated Diorama preview first."); return; }
            var meadow = Meadow();
            if(meadow!=null && meadow.Find("Phase3_Modules")!=null)
            { Debug.Log("The modular art is already installed in this preview."); return; }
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
                if(e==null){held++;continue;}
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

    }
}
