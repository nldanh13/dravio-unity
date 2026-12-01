using System.Collections.Generic;
using Dravio.Character;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dravio
{
    /// <summary>
    /// Passport portraits from the hero dragon models (Art/DioramaAssets/05_Dragons_Hero, through the live
    /// <see cref="DragonVisualCatalog"/>): the species prefab is instantiated off-screen on its own layer for one render
    /// into a small RenderTexture, then destroyed. One texture per species and stage, cached. Returns null when the
    /// species has no hero model (the passport then falls back to the storybook art or the element badge).
    /// </summary>
    public static class DragonPortraitStudio
    {
        const int Layer=31,Size=320;
        static readonly Dictionary<string,RenderTexture> cache=new Dictionary<string,RenderTexture>(System.StringComparer.Ordinal);

        /// <summary>Model stage for the level evolution table (Elder uses the adult model).</summary>
        public static DragonVisualStage StageOf(Dravio.Domain.Biology.DragonLevelStage g)=>g switch
        {
            Dravio.Domain.Biology.DragonLevelStage.Baby=>DragonVisualStage.Baby,
            Dravio.Domain.Biology.DragonLevelStage.Juvenile=>DragonVisualStage.Juvenile,
            _=>DragonVisualStage.Adult,
        };

        public static Texture Portrait(string speciesId,DragonVisualStage stage)
        {
            // Authored Hybrid 2.5D portraits take priority over off-screen model renders.
            // Do not map the WaterAbyss concept to an unrelated canonical species.
            var authored=Hybrid25DPortraits.ForSpecies(speciesId);
            if(authored!=null)return authored;
            string key=speciesId+"|"+stage;
            if(cache.TryGetValue(key,out var rt) && rt!=null && rt.IsCreated())return rt;
            var manager=Object.FindFirstObjectByType<DragonVisualManager>();
            var entry=manager!=null && manager.catalog!=null?manager.catalog.Resolve(speciesId,stage,out _):null;
            var hero=Resources.Load<GameObject>("V18Heroes/"+speciesId);
            // The approved silhouette geometry stays separate from simulation; static hero art is portrait-only.
            var prefab=hero!=null?hero:entry?.prefab;
            if(prefab==null)return null;
            rt=Render(prefab);
            if(rt!=null)cache[key]=rt;
            return rt;
        }

        static RenderTexture Render(GameObject prefab)
        {
            // Instantiated under an inactive holder so no gameplay script wakes up; scripts and animators are removed first.
            var holder=new GameObject("Portrait studio"){hideFlags=HideFlags.HideAndDontSave};
            holder.SetActive(false);
            holder.transform.position=new Vector3(0f,-2000f,0f);
            GameObject model=null,camGo=null;
            try
            {
                model=Object.Instantiate(prefab,holder.transform,false);
                model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.Euler(0f,155f,0f);
                foreach(var mb in model.GetComponentsInChildren<MonoBehaviour>(true))Object.DestroyImmediate(mb);
                foreach(var an in model.GetComponentsInChildren<Animator>(true))an.enabled=false;
                foreach(var t in model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=Layer;
                holder.SetActive(true);
                // ForceLOD only works on an active LODGroup (Unity warns "SetLODs ... disabled LODGroup" otherwise).
                // The throwaway copy may carry a disabled LODGroup (all LODs would draw on top of each other): enable it first.
                foreach(var lod in model.GetComponentsInChildren<LODGroup>(false)){lod.enabled=true;lod.ForceLOD(0);}

                var renderers=model.GetComponentsInChildren<Renderer>(false);
                if(renderers.Length==0)return null;
                var bounds=renderers[0].bounds;
                foreach(var r in renderers)bounds.Encapsulate(r.bounds);

                camGo=new GameObject("Portrait camera"){hideFlags=HideFlags.HideAndDontSave};
                var cam=camGo.AddComponent<Camera>();
                cam.enabled=false;cam.cullingMask=1<<Layer;
                cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(0f,0f,0f,0f);
                cam.fieldOfView=24f;cam.nearClipPlane=.05f;cam.farClipPlane=200f;
                // Three-quarter front view, a little above the head; distance fits the larger extent in the view.
                float radius=Mathf.Max(bounds.extents.x,bounds.extents.y,bounds.extents.z);
                float dist=radius/Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad)*1.05f;
                var focus=bounds.center+Vector3.up*bounds.extents.y*.15f;
                var dir=(model.transform.forward+Vector3.up*.35f).normalized;
                cam.transform.position=focus+dir*dist;
                cam.transform.LookAt(focus);

                var rt=new RenderTexture(Size,Size,24,RenderTextureFormat.ARGB32){name="Dragon portrait",antiAliasing=4};
                rt.Create();
                cam.targetTexture=rt;
                // Dedicated portrait lighting avoids a white or dark silhouette caused by the world lights.
                var lightGo=new GameObject("Portrait key light");lightGo.transform.SetParent(holder.transform,false);
                lightGo.transform.rotation=Quaternion.Euler(48f,-30f,0f);
                var light=lightGo.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.2f;light.cullingMask=1<<Layer;
                var request=new RenderPipeline.StandardRequest{destination=rt};
                if(RenderPipeline.SupportsRenderRequest(cam,request))RenderPipeline.SubmitRenderRequest(cam,request);
                else cam.Render();
                cam.targetTexture=null;
                return rt;
            }
            catch(System.Exception e)
            {
                Debug.LogWarning("Dravio portrait: "+e.Message);
                return null;
            }
            finally
            {
                if(camGo!=null)Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(holder);
            }
        }
    }
}
