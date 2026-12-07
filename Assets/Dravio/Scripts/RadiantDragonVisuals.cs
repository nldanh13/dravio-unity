using System.Collections.Generic;
using Dravio.Character;
using Dravio.Domain;
using Dravio.Domain.Biology;
using Dravio.Domain.Catalog;
using Dravio.Domain.Progression;
using UnityEngine;

namespace Dravio
{
    /// <summary>
    /// Cozy extras 1 (Docs/DRAVIO_COZY_EXTRAS_SPEC.md): radiant dragons look special without a new model. A
    /// MaterialPropertyBlock (no material copies) raises the rim of the stylized character shader to star gold #FFF4B8
    /// (astral line: #7CEEFF) on top of the phenotype values already in the block, and 7 small star sparkles circle the
    /// body. Which dragons are radiant comes from the save (playerProgress.radiant).
    /// </summary>
    public sealed class RadiantDragonVisuals : MonoBehaviour
    {
        int rimColor,rimStrength;
        static readonly Color Gold=new Color(1f,.957f,.722f),Astral=new Color(.486f,.933f,1f);
        const int Sparkles=7;

        CozyModeKit kit;
        readonly Dictionary<string,(Transform dragon,Transform ring)> shown=new Dictionary<string,(Transform,Transform)>(System.StringComparer.Ordinal);
        MaterialPropertyBlock block;
        float next;
        Material sparkleGold,sparkleAstral;

        // Unity native objects must be allocated on the main thread after construction.
        void Awake()
        {
            rimColor=Shader.PropertyToID("_RimColor");
            rimStrength=Shader.PropertyToID("_RimStrength");
            block=new MaterialPropertyBlock();
        }

        public void Init(CozyModeKit k){kit=k;}

        void Update()
        {
            if(kit==null || block==null)return;
            foreach(var kv in shown)
                if(kv.Value.ring!=null)kv.Value.ring.Rotate(0f,40f*Time.deltaTime,0f,Space.Self);
            if(Time.unscaledTime<next)return;
            next=Time.unscaledTime+1f;
            Sync(kit!=null?kit.State:null);
        }

        void Sync(GameState s)
        {
            var living=kit.Living;
            var want=new HashSet<string>(System.StringComparer.Ordinal);
            if(s?.PlayerProgress!=null && living!=null)
                foreach(var uid in s.PlayerProgress.Radiant)
                    if(living.TryGetDragonTransform(uid,out var t) && t!=null)
                    {
                        want.Add(uid);
                        bool astral=IsAstral(s,uid);
                        if(!shown.TryGetValue(uid,out var cur) || cur.dragon!=t || cur.ring==null)
                        {
                            if(cur.ring!=null)Destroy(cur.ring.gameObject);
                            shown[uid]=(t,BuildSparkles(t,astral));
                        }
                        // Re-applied every second: a respawned visual starts from its phenotype block again.
                        Rim(t,astral?Astral:Gold);
                    }
            var gone=new List<string>();
            foreach(var kv in shown)if(!want.Contains(kv.Key))gone.Add(kv.Key);
            foreach(var uid in gone){var v=shown[uid];if(v.ring!=null)Destroy(v.ring.gameObject);shown.Remove(uid);}
        }

        static bool IsAstral(GameState s,string uid)
        {
            var d=s.FindDragon(uid);
            return d!=null && SpeciesCatalog.TryGet(d.SpeciesId,out var sp) && DragonStatRules.ProfileOf(sp).Id==DragonStatRules.SkyAstral.Id;
        }

        void Rim(Transform dragon,Color colour)
        {
            foreach(var r in dragon.GetComponentsInChildren<Renderer>(true))
            {
                if(r==null || r is ParticleSystemRenderer || r.sharedMaterial==null || !r.sharedMaterial.HasProperty(rimColor))continue;
                block.Clear();
                r.GetPropertyBlock(block);
                block.SetColor(rimColor,colour);
                block.SetFloat(rimStrength,.8f);
                r.SetPropertyBlock(block);
            }
        }

        Transform BuildSparkles(Transform dragon,bool astral)
        {
            var bounds=new Bounds(dragon.position,Vector3.one);
            var inst=dragon.GetComponent<DragonVisualInstance>();
            if(inst!=null)bounds=inst.WorldBounds();
            var ring=new GameObject("Radiant sparkles"){hideFlags=HideFlags.DontSave}.transform;
            ring.SetParent(dragon,false);
            ring.position=bounds.center;
            float radius=Mathf.Max(.5f,Mathf.Max(bounds.extents.x,bounds.extents.z)*1.1f);
            var mat=Sparkle(astral);
            for(int i=0;i<Sparkles;i++)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(go.GetComponent<Collider>());
                go.name="Star";
                go.transform.SetParent(ring,false);
                float a=i*Mathf.PI*2f/Sparkles;
                go.transform.localPosition=new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a*2f)*bounds.extents.y*.4f,Mathf.Sin(a)*radius);
                float size=.07f+.03f*(i%3);
                go.transform.localScale=new Vector3(size,size,size);
                var r=go.GetComponent<Renderer>();r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return ring;
        }

        Material Sparkle(bool astral)
        {
            ref Material m=ref astral?ref sparkleAstral:ref sparkleGold;
            if(m!=null)return m;
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            if(shader==null)shader=Shader.Find("Sprites/Default");
            m=new Material(shader){name=astral?"Radiant astral":"Radiant gold"};
            var c=astral?Astral:Gold;
            m.color=c;if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);
            return m;
        }

        void OnDestroy()
        {
            foreach(var kv in shown)if(kv.Value.ring!=null)Destroy(kv.Value.ring.gameObject);
            shown.Clear();
            if(sparkleGold!=null)Destroy(sparkleGold);
            if(sparkleAstral!=null)Destroy(sparkleAstral);
            block=null;
        }
    }
}
