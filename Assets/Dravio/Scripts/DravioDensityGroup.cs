using UnityEngine;

namespace Dravio
{
    /// <summary>
    /// Thins a group of decorative children (cloud puffs, small flowers) with the quality tier: Low keeps 50%, Medium 75%,
    /// High all. The kept children are spread evenly, so the group keeps its shape. Presentation only.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class DravioDensityGroup : MonoBehaviour
    {
        void OnEnable(){DravioQualityRuntime.Changed+=OnTier;Apply();}
        void OnDisable(){DravioQualityRuntime.Changed-=OnTier;}
        void OnTier(DravioQualityTier _)=>Apply();

        public void Apply()
        {
            int n=transform.childCount;
            float density=DravioQualityRuntime.Density;
            for(int i=0;i<n;i++)
            {
                var c=transform.GetChild(i).gameObject;
                bool keep=DravioQualityTiers.KeepIndex(i,n,density);
                if(c.activeSelf!=keep)c.SetActive(keep);
            }
        }
    }
}
