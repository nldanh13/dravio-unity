using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Dravio
{
    /// <summary>
    /// A cloud bank that hides a locked zone (Veil_Zone2_Upper, Veil_Zone2_Abyss, Veil_Zone3_Sky, Veil_Zone4_Ruins).
    /// Its opacity follows <see cref="SanctuaryStageEvaluator.VeilCoverage"/> for the shown stage. When the stage clears
    /// it, the puffs slide 8 m outward and fade over 2.2 s (EaseInOutCubic), then switch off to save draw calls. Going
    /// back to an earlier stage (Editor debug jump) restores them at once. Presentation only.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class BiomeCloudVeil : MonoBehaviour
    {
        [Tooltip("Veil_Zone2_Upper | Veil_Zone2_Abyss | Veil_Zone3_Sky | Veil_Zone4_Ruins")]
        public string veilId="Veil_Zone2_Upper";

        struct Puff{public Renderer Renderer;public Vector3 Local;public float Opacity;public bool UsesOpacity;}
        readonly List<Puff> puffs=new List<Puff>();
        MaterialPropertyBlock block;
        Coroutine reveal;
        float shown=-1f;

        public float Coverage=>SanctuaryStageEvaluator.VeilCoverage(veilId,SanctuaryVisualStage.Effective);

        void OnEnable()
        {
            Collect();
            SanctuaryVisualStage.Changed+=OnStage;
            Apply(true);
        }
        void OnDisable(){SanctuaryVisualStage.Changed-=OnStage;}

        void Collect()
        {
            puffs.Clear();
            foreach(var r in GetComponentsInChildren<Renderer>(true))
            {
                var m=r.sharedMaterial;
                bool op=m!=null && m.HasProperty("_Opacity");
                float baseOpacity=m==null?1f:op?m.GetFloat("_Opacity"):m.HasProperty("_BaseColor")?m.GetColor("_BaseColor").a:1f;
                puffs.Add(new Puff{Renderer=r,Local=r.transform.localPosition,Opacity=baseOpacity,UsesOpacity=op});
            }
        }

        void OnStage(SanctuaryStage _)=>Apply(!Application.isPlaying);

        /// <summary>Show the veil for the current stage; animated unless <paramref name="instant"/> (Edit mode, first frame).</summary>
        public void Apply(bool instant)
        {
            float target=Coverage;
            if(Mathf.Approximately(target,shown))return;
            if(reveal!=null){StopCoroutine(reveal);reveal=null;}
            bool clearing=target<=0f && shown!=0f;
            shown=target;
            if(clearing && !instant && isActiveAndEnabled){reveal=StartCoroutine(Reveal());return;}
            Set(target,0f,target>0f);
        }

        IEnumerator Reveal()
        {
            for(float t=0f;t<SanctuaryStageEvaluator.VeilRevealSeconds;t+=Time.unscaledDeltaTime)
            {
                SanctuaryStageEvaluator.VeilReveal(t,out float slide,out float alpha);
                Set(alpha,slide,true);
                yield return null;
            }
            Set(0f,SanctuaryStageEvaluator.VeilSlideMetres,false);
            reveal=null;
        }

        void Set(float opacity,float slide,bool visible)
        {
            if(block==null)block=new MaterialPropertyBlock();
            // Slide outward from the island centre (world origin) along the ground plane.
            var centre=transform.position;
            var outward=new Vector3(centre.x,0f,centre.z);
            outward=outward.sqrMagnitude>.01f?outward.normalized:Vector3.forward;
            var localOut=transform.InverseTransformDirection(outward);
            foreach(var p in puffs)
            {
                if(p.Renderer==null)continue;
                p.Renderer.transform.localPosition=p.Local+localOut*slide;
                if(p.Renderer.gameObject.activeSelf!=visible)p.Renderer.gameObject.SetActive(visible);
                p.Renderer.GetPropertyBlock(block);
                if(p.UsesOpacity)block.SetFloat("_Opacity",p.Opacity*opacity);
                else if(p.Renderer.sharedMaterial!=null && p.Renderer.sharedMaterial.HasProperty("_BaseColor"))
                {
                    var c=p.Renderer.sharedMaterial.GetColor("_BaseColor");c.a=p.Opacity*opacity;block.SetColor("_BaseColor",c);
                }
                p.Renderer.SetPropertyBlock(block);
            }
        }
    }
}
