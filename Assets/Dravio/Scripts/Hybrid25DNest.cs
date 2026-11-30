using System;
using System.Collections.Generic;
using Dravio.Platform.Unity;
using UnityEngine;

namespace Dravio
{
    // Reuses the authored, separated Phase1c stones/eggs rather than baking
    // an arbitrary number of eggs into the visible hatchery.
    internal sealed class Hybrid25DNest:MonoBehaviour
    {
        [Serializable] sealed class SilhouetteData{public Landmark[] landmarks;}
        [Serializable] sealed class Landmark{public string id;public Part[] parts;}
        [Serializable] sealed class Part{public string shape,name,material;public Vector3 position,size;public float rz;}
        readonly List<Renderer> eggs=new List<Renderer>();
        readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
        DravioSessionHost host;
        int count=-1;
        public bool Configure(DravioSessionHost session,TextAsset source,Shader shader,float width)
        {
            if(source==null||shader==null||!shader.isSupported||width<=0)return false;
            var data=JsonUtility.FromJson<SilhouetteData>(source.text);
            var landmark=data?.landmarks==null?null:Array.Find(data.landmarks,x=>x.id=="LM_DragonNest");
            if(landmark?.parts==null || Array.FindAll(landmark.parts,x=>x.name.StartsWith("Egg_",StringComparison.Ordinal)).Length<2)return false;
            foreach(var p in landmark.parts)if(p.shape!="sphere"||p.size.x<=0||p.size.y<=0||p.size.z<=0)return false;
            host=session;transform.localScale=Vector3.one*(width/4.26f);
            foreach(var p in landmark.parts)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name=p.name;
                go.transform.SetParent(transform,false);go.transform.localPosition=p.position;
                go.transform.localScale=p.size;go.transform.localRotation=Quaternion.Euler(0,0,p.rz);
                var collider=go.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
                if(!materials.TryGetValue(p.material,out var mat))
                {
                    mat=new Material(shader){name="Hybrid nest "+p.material};
                    ColorUtility.TryParseHtmlString(p.material=="WarmRock"?"#8F7E70":p.material=="Sand"?"#E4C99C":"#F5EADB",out var tint);
                    mat.SetColor("_BaseColor",tint);mat.SetFloat("_Smoothness",.23f);materials[p.material]=mat;
                }
                var renderer=go.GetComponent<Renderer>();renderer.sharedMaterial=mat;
                if(p.name.StartsWith("Egg_",StringComparison.Ordinal)){renderer.enabled=false;eggs.Add(renderer);}
            }
            eggs.Sort((a,b)=>string.CompareOrdinal(a.name,b.name));Refresh();return true;
        }
        void Update()=>Refresh();
        void Refresh()
        {
            var s=host!=null?host.Session?.State:null;
            int n=(s?.PendingPack!=null?1:0)+(s?.BreedingNest!=null?1:0);
            if(n==count)return;count=n;
            for(int i=0;i<eggs.Count;i++)if(eggs[i]!=null)eggs[i].enabled=i<n;
        }
        void OnDestroy(){foreach(var mat in materials.Values)if(mat!=null)Destroy(mat);}
    }
}
