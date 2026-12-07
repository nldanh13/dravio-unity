using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dravio
{
    // Presentation only. Never modify colliders, gameplay, dragon skins or shared assets.
    [DisallowMultipleComponent]
    public sealed class OnlineShadowBudget : MonoBehaviour
    {
        readonly Dictionary<MeshRenderer,ShadowCastingMode> original=new Dictionary<MeshRenderer,ShadowCastingMode>();
        readonly List<MeshRenderer> ranked=new List<MeshRenderer>();
        void Start()
        {
            var scene=gameObject.scene;
            foreach(var name in SectCompoundScene.Zones)
            {
                var zone=SectCompoundScene.Root(scene,name);
                if(zone==null)continue;
                foreach(var r in zone.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if(r==null||r.shadowCastingMode==ShadowCastingMode.Off)continue;
                    original[r]=r.shadowCastingMode;ranked.Add(r);
                }
            }
            var origin=SectCompoundScene.Root(scene,SectCompoundScene.Zones[0]);
            var sorted=ranked.OrderByDescending(r=>origin!=null&&r.transform.IsChildOf(origin))
                .ThenByDescending(r=>r.bounds.size.sqrMagnitude).ToArray();
            ranked.Clear();ranked.AddRange(sorted);
            DravioQualityRuntime.Changed+=Apply;
            Apply(DravioQualityRuntime.Current);
        }
        void Apply(DravioQualityTier tier)
        {
            int limit=tier==DravioQualityTier.Low?36:tier==DravioQualityTier.Medium?72:int.MaxValue;
            int count=0;
            foreach(var r in ranked)
            {
                if(r==null)continue;
                if(tier==DravioQualityTier.High){r.shadowCastingMode=original[r];continue;}
                bool keep=r.enabled&&r.gameObject.activeInHierarchy&&count<limit;
                if(keep)count++;
                r.shadowCastingMode=keep?original[r]:ShadowCastingMode.Off;
            }
        }
        void OnDestroy()
        {
            DravioQualityRuntime.Changed-=Apply;
            foreach(var pair in original)if(pair.Key!=null)pair.Key.shadowCastingMode=pair.Value;
            ranked.Clear();original.Clear();
        }
    }
}
