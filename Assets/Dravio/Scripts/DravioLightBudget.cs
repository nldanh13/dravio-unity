using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio
{
    /// <summary>
    /// Runtime light budget (<see cref="LightBudgetPolicy"/>): on Low only the sun lights the scene, on Medium the two
    /// extra lights nearest to the camera stay on, on High every light the scene enabled. Only lights this component
    /// switched off are switched back on, so lights turned off by other systems stay off. The scene is not modified.
    /// </summary>
    public sealed class DravioLightBudget : MonoBehaviour
    {
        static DravioLightBudget instance;
        readonly List<Light> extra=new List<Light>();
        readonly HashSet<Light> dimmed=new HashSet<Light>();
        readonly List<float> distances=new List<float>();
        float nextScan,nextApply;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if(instance!=null)return;
            var go=new GameObject("Dravio Light Budget"){hideFlags=HideFlags.DontSave};
            DontDestroyOnLoad(go);
            instance=go.AddComponent<DravioLightBudget>();
            SceneManager.sceneLoaded+=(s,m)=>{if(instance!=null){instance.nextScan=0f;instance.nextApply=0f;}};
            DravioQualityRuntime.Changed+=t=>{if(instance!=null)instance.nextApply=0f;};
        }

        void OnDestroy(){Restore();if(instance==this)instance=null;}

        void Update()
        {
            if(Time.unscaledTime>=nextScan){nextScan=Time.unscaledTime+5f;Scan();}
            if(Time.unscaledTime<nextApply)return;
            nextApply=Time.unscaledTime+1f;
            var cam=Camera.main;
            distances.Clear();
            foreach(var l in extra)distances.Add(l==null||cam==null?float.MaxValue:Vector3.Distance(cam.transform.position,l.transform.position));
            var keep=LightBudgetPolicy.Keep(distances,DravioQualityRuntime.Current);
            for(int i=0;i<extra.Count;i++)
            {
                var l=extra[i];if(l==null)continue;
                bool on=keep.Contains(i);
                if(!on && l.enabled){l.enabled=false;dimmed.Add(l);}
                else if(on && !l.enabled && dimmed.Remove(l))l.enabled=true;
            }
        }

        /// <summary>Extra lights = every enabled light except the sun (RenderSettings.sun, else the brightest directional).</summary>
        void Scan()
        {
            var all=Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude);
            Light sun=RenderSettings.sun;
            if(sun==null)foreach(var l in all)if(l.type==LightType.Directional && (sun==null || l.intensity>sun.intensity))sun=l;
            extra.Clear();
            foreach(var l in all)if(l!=sun && (l.enabled || dimmed.Contains(l)))extra.Add(l);
            dimmed.RemoveWhere(l=>l==null);
        }

        void Restore(){foreach(var l in dimmed)if(l!=null)l.enabled=true;dimmed.Clear();}
    }
}
