using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio.EditorTools
{
    // Import only the named, reviewed pack files. No path traversal, silent overwrites,
    // save changes or edits to the existing gameplay scene.
    internal static class Hybrid25DImport
    {
        internal const string Root="Assets/Dravio/Art/Sprites25D/";
        internal const string PortraitGroup="04_Dragon_Portraits_UI_PNG/";
        internal const string PortraitTarget=PortraitGroup+"Resources/Hybrid25D/Portraits/";
        internal const string BackdropSource="00_WorldMaps/T_Dravio_ScenicBackdrop_16x9.jpg";
        static readonly string[] Files={
            "00_WorldMaps/T_Dravio_Grass_Seamless.jpg",
            "00_WorldMaps/T_Dravio_ScenicBackdrop_16x9.jpg",
            "00_WorldMaps/T_Dravio_WorldMap_Clean_16x9.jpg",
            "01_Buildings_Core_PNG/BLD_DragonNest.png",
            "01_Buildings_Core_PNG/BLD_Greenhouse.png",
            "01_Buildings_Core_PNG/BLD_KitchenMarket.png",
            "01_Buildings_Core_PNG/BLD_PondPavilion.png",
            "01_Buildings_Core_PNG/BLD_SanctuaryHall_Lv1.png",
            "01_Buildings_Core_PNG/BLD_SanctuaryHall_Lv2.png",
            "01_Buildings_Core_PNG/BLD_SanctuaryHall_Lv3.png",
            "01_Buildings_Core_PNG/SM_Construction_Scaffold.png",
            "02_Habitats_And_Landmarks_PNG/HAB_Meadow_Lv1.png",
            "02_Habitats_And_Landmarks_PNG/HAB_Meadow_Lv3.png",
            "02_Habitats_And_Landmarks_PNG/RES_Windmill.png",
            "02_Habitats_And_Landmarks_PNG/SM_StoneBridge_Arch.png",
            "02_Habitats_And_Landmarks_PNG/WND_AstralPortal.png",
            "02_Habitats_And_Landmarks_PNG/WND_CrystalShrine.png",
            "02_Habitats_And_Landmarks_PNG/WND_MangroveDock.png",
            "02_Habitats_And_Landmarks_PNG/WND_RuinedGates.png",
            "02_Habitats_And_Landmarks_PNG/WND_SunArchway.png",
            "03_Nature_And_SetDressing_PNG/SM_Coral_Cluster.png",
            "03_Nature_And_SetDressing_PNG/SM_Foliage_EdgeClump.png",
            "03_Nature_And_SetDressing_PNG/SM_GlowMushroom_Cluster.png",
            "03_Nature_And_SetDressing_PNG/SM_Lotus_Cluster.png",
            "03_Nature_And_SetDressing_PNG/SM_Tree_CherryBlossom.png",
            "03_Nature_And_SetDressing_PNG/SM_Tree_Meadow_A.png",
            "04_Dragon_Portraits_UI_PNG/UI_Portrait_Dragon_AzureBaby.png",
            "04_Dragon_Portraits_UI_PNG/UI_Portrait_Dragon_WaterAbyss.png",
            "04_Dragon_Portraits_UI_PNG/UI_Portrait_Emberling_Red.png",
        };
        internal static string Target(string relative)=>Root+(relative.StartsWith(PortraitGroup,StringComparison.Ordinal)
            ?PortraitTarget+Path.GetFileName(relative):relative==BackdropSource?"00_WorldMaps/Resources/Hybrid25D/Backdrop/"+Path.GetFileName(relative):relative);

        [MenuItem("Dravio/Công cụ/Hybrid 2.5D/Import SpritePack ZIP",priority=10)]
        static void Import()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            string zip=EditorUtility.OpenFilePanel("Dravio Hybrid 2.5D SpritePack","","zip");
            if(string.IsNullOrEmpty(zip))return;
            try
            {
                var staged=new Dictionary<string,byte[]>();
                using(var stream=File.OpenRead(zip))
                using(var archive=new ZipArchive(stream,ZipArchiveMode.Read))
                {
                    // Read and validate all 29 assets before writing any destination.
                    foreach(string relative in Files)
                    {
                        var matches=archive.Entries.Where(e=>e.FullName==relative).ToArray();
                        if(matches.Length!=1 || matches[0].Length<=0 || matches[0].Length>16*1024*1024)
                            throw new InvalidDataException("Missing, duplicate or oversized entry: "+relative);
                        using(var source=matches[0].Open())
                        using(var data=new MemoryStream())
                        {
                            source.CopyTo(data);var bytes=data.ToArray();
                            bool png=relative.EndsWith(".png",StringComparison.OrdinalIgnoreCase);
                            if(bytes.Length<8 || (png?(bytes[0]!=137||bytes[1]!=80||bytes[2]!=78||bytes[3]!=71):(bytes[0]!=255||bytes[1]!=216)))
                                throw new InvalidDataException("Invalid image signature: "+relative);
                            string target=Target(relative);
                            if(File.Exists(target) && !File.ReadAllBytes(target).SequenceEqual(bytes))
                                throw new IOException("Existing different file, no overwrite: "+target);
                            staged.Add(target,bytes);
                        }
                    }
                }
                int written=0;
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach(var item in staged)
                    {
                        if(File.Exists(item.Key))continue;
                        Directory.CreateDirectory(Path.GetDirectoryName(item.Key));
                        File.WriteAllBytes(item.Key,item.Value);written++;
                    }
                }
                finally{AssetDatabase.StopAssetEditing();AssetDatabase.Refresh();}
                Debug.Log("[Dravio Hybrid 2.5D] "+written+" images added, "+(Files.Length-written)+" already identical. Review scene separately.");
                EditorUtility.DisplayDialog("Hybrid 2.5D","Đã kiểm tra 29 ảnh. Chân dung sẽ dùng ngay ở UI; chọn Open Review Scene để xem thử bố cục.","OK");
            }
            catch(Exception ex){Debug.LogError("[Dravio Hybrid 2.5D] "+ex.Message);EditorUtility.DisplayDialog("Import chưa hoàn tất",ex.Message,"OK");}
        }

        const string ReviewScene="Assets/Dravio/Scenes/Hybrid25DReview.unity";
        [MenuItem("Dravio/Công cụ/Hybrid 2.5D/Open Review Scene",priority=11)]
        static void Review()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ReviewScene)!=null)
            {
                if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    EditorSceneManager.OpenScene(ReviewScene,OpenSceneMode.Single);
                return;
            }
            // Map coordinates are normalized and are illustrative, not a habitat navigation graph.
            string mapPath=Target("00_WorldMaps/T_Dravio_WorldMap_Clean_16x9.jpg");
            var map=AssetDatabase.LoadAssetAtPath<Sprite>(mapPath);
            if(map==null){EditorUtility.DisplayDialog("Hybrid 2.5D","Import SpritePack ZIP trước.","OK");return;}
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Review Camera").AddComponent<Camera>();
            camera.tag="MainCamera";camera.orthographic=true;camera.orthographicSize=13.5f;
            camera.transform.position=new Vector3(0,0,-30);camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.13f,.18f,.27f);
            var backdrop=new GameObject("Baked world map (reference)");
            var sr=backdrop.AddComponent<SpriteRenderer>();sr.sprite=map;sr.sortingOrder=-30000;
            backdrop.transform.localScale=new Vector3(48f/map.bounds.size.x,27f/map.bounds.size.y,1);
            // Imported map already has greenhouse, arch, market, trees and other baked landmarks.
            // Place only illustrative sprites on open meadow, and leave all other sprites in Project view.
            var sample=new GameObject("Layout samples - no gameplay");
            Add(sample.transform,"01_Buildings_Core_PNG/BLD_SanctuaryHall_Lv1.png",.40f,.56f,2.9f);
            Add(sample.transform,"01_Buildings_Core_PNG/BLD_DragonNest.png",.44f,.47f,1.85f);
            Add(sample.transform,"02_Habitats_And_Landmarks_PNG/HAB_Meadow_Lv1.png",.51f,.53f,3.0f);
            Add(sample.transform,"03_Nature_And_SetDressing_PNG/SM_Foliage_EdgeClump.png",.48f,.42f,1.4f);
            var light=new GameObject("Review key light").AddComponent<Light>();light.type=LightType.Directional;
            light.transform.rotation=Quaternion.Euler(45,-35,0);light.intensity=1.2f;
            RenderSettings.ambientLight=new Color(.65f,.65f,.65f);
            var models=new GameObject("3D hero art - static review");
            AddHero(scene,models.transform,"SK_Emberling_Red",.465f,.485f,1.7f);
            AddHero(scene,models.transform,"SK_Dragon_AzureBaby",.50f,.455f,1.45f);
            AddHero(scene,models.transform,"SK_Dragon_WaterAbyss",.225f,.205f,2.2f);
            Directory.CreateDirectory(Path.GetDirectoryName(ReviewScene));
            if(!EditorSceneManager.SaveScene(scene,ReviewScene)){Debug.LogError("Hybrid review scene was not saved.");return;}
            Selection.activeGameObject=sample;
            Debug.Log("[Dravio Hybrid 2.5D] Review only: static 3D hero previews only; no session host, save, resident manager, placement grid or build registration.");
        }

        // Static art only: used for scale and camera angle comparison, never as an owned dragon.
        static void AddHero(Scene scene,Transform parent,string name,float u,float v,float width)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Dravio/Art/DioramaAssets/Prefabs_Normalized/"+name+".prefab");
            if(prefab==null){Debug.LogWarning("Missing normalized hero: "+name);return;}
            var holder=new GameObject(name+" (preview only)");holder.transform.SetParent(parent,false);
            var hero=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
            hero.transform.SetParent(holder.transform,false);
            hero.transform.localPosition=Vector3.zero;hero.transform.localRotation=Quaternion.Euler(-35f,35f,0);
            foreach(var mb in hero.GetComponentsInChildren<MonoBehaviour>(true))mb.enabled=false;
            foreach(var an in hero.GetComponentsInChildren<Animator>(true))an.enabled=false;
            foreach(var col in hero.GetComponentsInChildren<Collider>(true))col.enabled=false;
            foreach(var lod in hero.GetComponentsInChildren<LODGroup>(true))lod.ForceLOD(0);
            var renderers=hero.GetComponentsInChildren<Renderer>(false);
            if(renderers.Length==0){UnityEngine.Object.DestroyImmediate(holder);return;}
            var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            if(bounds.size.x<=.001f){UnityEngine.Object.DestroyImmediate(holder);return;}
            float scale=width/bounds.size.x;holder.transform.localScale=Vector3.one*scale;
            var foot=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;
            holder.transform.position=new Vector3((u-.5f)*48f,(v-.5f)*27f,-1.5f)-foot;
        }

        static void Add(Transform parent,string relative,float u,float v,float width)
        {
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Target(relative));
            if(sprite==null){Debug.LogWarning("Missing sprite "+relative);return;}
            var obj=new GameObject(Path.GetFileNameWithoutExtension(relative));obj.transform.SetParent(parent,false);
            obj.transform.localPosition=new Vector3((u-.5f)*48f,(v-.5f)*27f,0);
            float scale=width/sprite.bounds.size.x;obj.transform.localScale=new Vector3(scale,scale,1);
            var renderer=obj.AddComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.sortingOrder=-Mathf.RoundToInt(obj.transform.position.y*100);
            obj.AddComponent<Hybrid25DSorting>();
        }
    }

    internal sealed class Hybrid25DTextureImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith(Hybrid25DImport.Root,StringComparison.Ordinal))return;
            var importer=(TextureImporter)assetImporter;
            bool grass=assetPath.EndsWith("T_Dravio_Grass_Seamless.jpg",StringComparison.Ordinal);
            bool center=assetPath.Contains("/00_WorldMaps/") || assetPath.Contains("/04_Dragon_Portraits_UI_PNG/");
            importer.textureType=grass?TextureImporterType.Default:TextureImporterType.Sprite;
            importer.sRGBTexture=true;importer.mipmapEnabled=false;importer.isReadable=false;
            importer.alphaIsTransparency=assetPath.EndsWith(".png",StringComparison.OrdinalIgnoreCase);
            importer.wrapMode=grass?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.maxTextureSize=2048;importer.filterMode=FilterMode.Bilinear;
            if(!grass)
            {
                importer.spriteImportMode=SpriteImportMode.Single;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
                settings.spriteAlignment=(int)(center?SpriteAlignment.Center:SpriteAlignment.BottomCenter);
                settings.spritePivot=center?new Vector2(.5f,.5f):new Vector2(.5f,0);
                settings.spritePixelsPerUnit=100;settings.spriteMeshType=SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
            }
        }
    }
}
