using System;
using System.Collections.Generic;
using Dravio.Domain;
using UnityEngine;

namespace Dravio
{
    // The uploaded nest is a combined decorative mesh. The original authored
    // Phase1c proxy is still in Landmarks with separate Stone_ and Egg_ renderers.
    // Use that existing art for the playable scene only; previews keep their imported model.
    internal sealed class GameplayNestDisplay
    {
        readonly List<Renderer> eggs=new List<Renderer>();
        bool ready;
        int shown=-1;
        public void Bind(Transform meadow)
        {
            if(meadow==null)return;
            var proxy=meadow.Find("Landmarks/LM_DragonNest");
            var display=meadow.Find("LM_DragonNest");
            if(proxy==null || display==null || proxy==display)return;
            var stones=new List<Renderer>();
            foreach(var r in proxy.GetComponentsInChildren<Renderer>(true))
            {
                if(r.name.StartsWith("Egg_",StringComparison.Ordinal))eggs.Add(r);
                else if(r.name.StartsWith("Stone_",StringComparison.Ordinal))stones.Add(r);
            }
            if(eggs.Count==0 || stones.Count==0){eggs.Clear();return;}
            var renderers=display.GetComponentsInChildren<Renderer>(true);
            if(renderers.Length==0){eggs.Clear();return;}
            Bounds bounds=renderers[0].bounds;
            foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            // Preserve the installed nest footprint and original art; never add a second nest.
            proxy.position=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            proxy.gameObject.SetActive(true);
            foreach(var r in renderers)r.enabled=false;
            foreach(var r in stones){r.gameObject.SetActive(true);r.enabled=true;}
            eggs.Sort((a,b)=>string.CompareOrdinal(a.name,b.name));
            foreach(var r in eggs){r.gameObject.SetActive(true);r.enabled=false;}
            ready=true;
        }
        public void Refresh(GameState s)
        {
            if(!ready||s==null)return;
            int count=(s.PendingPack!=null?1:0)+(s.BreedingNest!=null?1:0);
            if(count==shown)return;shown=count;
            for(int i=0;i<eggs.Count;i++)if(eggs[i]!=null)eggs[i].enabled=i<count;
        }
    }
}
