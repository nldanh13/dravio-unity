using Dravio.Platform.Unity;
using UnityEngine;

namespace Dravio
{
    /// <summary>Opt-in scene marker and serialized art references. No simulation authority.</summary>
    [DisallowMultipleComponent]
    public sealed class Hybrid25DWorld:MonoBehaviour
    {
        public const string SceneName="OriginHybrid25DGameplay";
        public DravioSessionHost host;
        public Sprite greenhouse,market,hall,hall2,hall3,meadow1,meadow3;
        public Sprite HallArt
        {
            get
            {
                int tier=BuildingProgressPolicy.HallAppearance(host?.Session?.State?.SanctuaryProjectsBuilt??0);
                return tier>=3&&hall3!=null?hall3:tier>=2&&hall2!=null?hall2:hall;
            }
        }
        public Shader cutoutShader,nestShader;
        public TextAsset nestSilhouettes;
        public static Hybrid25DWorld Current{get;private set;}
        public static bool Active=>Current!=null;
        void OnEnable()=>Current=this;
        void OnDisable(){if(Current==this)Current=null;}
        public bool ReplaceNest(GameObject model,float width)
        {
            if(model==null||nestSilhouettes==null||nestShader==null)return false;
            var old=model.GetComponentsInChildren<Renderer>(true);
            var art=new GameObject("Save-driven authored nest");art.transform.SetParent(model.transform,false);
            var nest=art.AddComponent<Hybrid25DNest>();
            if(!nest.Configure(host,nestSilhouettes,nestShader,width)){Destroy(art);return false;}
            foreach(var r in old)if(r!=null)r.enabled=false;
            return true;
        }
        public Sprite BuildingArt(string id)=>id switch
        {
            "research"=>greenhouse,"store"=>market,"codex"=>HallArt,_=>null
        };
        public bool Visible(string id)
        {
            var state=host!=null?host.Session?.State:null;
            if(id=="research")return state!=null && CornerHudPolicy.ShowGreenhouse(SanctuaryVisualStage.Effective);
            if(id=="store")return state!=null && SanctuaryVisualStage.Effective>=SanctuaryStage.Act1A_MeadowCompanion;
            return true;
        }
        public string LayoutKey=>"dravio.hybrid25d.layout.v1."+(host!=null?host.Session?.State?.SaveId:null);
        // A small camera-facing cutout with depth writes, rather than a transparent overlay.
        // Ground-contact is the original building pivot. Existing collision footprint is retained.
        public bool ReplaceBuilding(GameObject model,Sprite sprite,float width)
        {
            if(model==null||sprite==null||cutoutShader==null||!cutoutShader.isSupported)return false;
            var old=model.GetComponentsInChildren<Renderer>(true);
            var art=new GameObject("Hybrid painted facade",typeof(MeshFilter),typeof(MeshRenderer),typeof(Hybrid25DFacade));
            art.transform.SetParent(model.transform,false);
            var face=art.GetComponent<Hybrid25DFacade>();
            if(!face.Configure(sprite,cutoutShader,width)){Destroy(art);return false;}
            foreach(var r in old)if(r!=null)r.enabled=false;
            return true;
        }
    }
}
