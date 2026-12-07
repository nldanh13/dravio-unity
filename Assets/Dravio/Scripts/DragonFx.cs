using System.Collections.Generic;
using Dravio.Domain;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;
using Dravio.Platform;
using Dravio.Platform.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio
{
    /// <summary>
    /// Dragon particles (<see cref="DragonFxPolicy"/>): an element aura that follows each nearby dragon, and short
    /// bursts when a dragon is petted, eats or levels up (read from Domain events, never sent from here), plus
    /// take-off / landing dust for <see cref="Burst"/> callers. One particle system per aura and one shared system
    /// per burst sprite, all on the shared VFX materials. Installs itself in scenes with a living sanctuary.
    /// </summary>
    public sealed class DragonFx : MonoBehaviour
    {
        public static DragonFx Instance{get;private set;}

        LivingSanctuaryPresentation sanctuary;
        DravioSessionHost host;
        GameSession session;
        readonly List<KeyValuePair<string,Vector3>> anchors=new List<KeyValuePair<string,Vector3>>();
        readonly Dictionary<string,ParticleSystem> auras=new Dictionary<string,ParticleSystem>();
        readonly Dictionary<(DioramaVfxSprite,bool),ParticleSystem> bursts=new Dictionary<(DioramaVfxSprite,bool),ParticleSystem>();
        readonly List<string> drop=new List<string>();
        float nextAuraPick;
        HashSet<string> holders=new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Register(){SceneManager.sceneLoaded-=OnLoaded;SceneManager.sceneLoaded+=OnLoaded;Install();}
        static void OnLoaded(Scene s,LoadSceneMode m)=>Install();
        static void Install()
        {
            if(Instance!=null || Object.FindAnyObjectByType<LivingSanctuaryPresentation>()==null)return;
            new GameObject("Dragon FX").AddComponent<DragonFx>();
        }

        void Awake(){Instance=this;}
        void OnDestroy()
        {
            if(session!=null)session.DomainEvents-=OnEvents;
            if(Instance==this)Instance=null;
        }

        /// <summary>Emits a moment burst at a world point (used by events here and by flight take-off / landing).</summary>
        public void Burst(DragonFxPolicy.Burst kind,Vector3 at)
        {
            var spec=DragonFxPolicy.BurstFor(kind);
            int count=DragonFxPolicy.BurstCount(kind,DragonFxPolicy.BudgetFor(DravioQualityRuntime.Current));
            if(count<=0)return;
            var ps=BurstSystem(spec.Sprite,spec.Additive);
            if(ps==null)return;
            var p=new ParticleSystem.EmitParams{applyShapeToPosition=false};
            for(int i=0;i<count;i++)
            {
                var dir=Random.insideUnitSphere;dir.y=Mathf.Abs(dir.y)*.5f;
                p.position=at+dir*.08f;
                p.velocity=dir.normalized*spec.Speed+Vector3.up*spec.Rise;
                p.startLifetime=spec.Lifetime*Random.Range(.8f,1.15f);
                p.startSize=spec.Size*Random.Range(.8f,1.2f);
                p.startColor=Col(spec.Colour);
                ps.Emit(p,1);
            }
        }

        void Update()
        {
            if(sanctuary==null)sanctuary=FindAnyObjectByType<LivingSanctuaryPresentation>();
            if(session==null)
            {
                if(host==null)host=FindAnyObjectByType<DravioSessionHost>();
                if(host!=null && host.Session!=null){session=host.Session;session.DomainEvents+=OnEvents;}
            }
            if(sanctuary==null)return;
            sanctuary.ResidentAnchors(anchors);
            var budget=DragonFxPolicy.BudgetFor(DravioQualityRuntime.Current);
            var cam=Camera.main;

            // Re-pick the aura holders twice a second (nearest to the camera, within the budget).
            if(Time.unscaledTime>=nextAuraPick)
            {
                nextAuraPick=Time.unscaledTime+.5f;
                var dist=new List<KeyValuePair<string,float>>();
                foreach(var a in anchors)dist.Add(new KeyValuePair<string,float>(a.Key,cam!=null?Vector3.Distance(cam.transform.position,a.Value):0f));
                holders=DragonFxPolicy.AuraHolders(dist,budget);
            }

            foreach(var a in anchors)
            {
                if(!holders.Contains(a.Key)){if(auras.TryGetValue(a.Key,out var off) && off!=null)Stop(off);continue;}
                if(!auras.TryGetValue(a.Key,out var ps) || ps==null)
                {
                    var d=session?.State?.FindDragon(a.Key);
                    if(d==null || !SpeciesCatalog.TryGet(d.SpeciesId,out var sp))continue;
                    ps=MakeAura(DragonFxPolicy.AuraFor(sp.Elements.Count>0?sp.Elements[0]:ElementType.Nature),budget);
                    auras[a.Key]=ps;
                }
                // Anchors sit just above the head: the aura centres on the body.
                ps.transform.position=a.Value+Vector3.down*.25f;
                var em=ps.emission;em.enabled=true;
                if(!ps.isPlaying)ps.Play();
            }
            // Dragons that left the view lose their aura.
            drop.Clear();
            foreach(var kv in auras){bool seen=false;foreach(var a in anchors)if(a.Key==kv.Key){seen=true;break;}if(!seen)drop.Add(kv.Key);}
            foreach(var id in drop){if(auras[id]!=null)Destroy(auras[id].gameObject);auras.Remove(id);}
        }

        void OnEvents(IReadOnlyList<DomainEvent> events)
        {
            if(sanctuary==null)return;
            sanctuary.ResidentAnchors(anchors);
            foreach(var (uid,burst) in DragonFxPolicy.FromEvents(events))
                foreach(var a in anchors)if(a.Key==uid){Burst(burst,a.Value+Vector3.down*.15f);break;}
        }

        static void Stop(ParticleSystem ps){var em=ps.emission;em.enabled=false;}

        ParticleSystem MakeAura(DragonFxPolicy.Aura spec,DragonFxPolicy.Budget budget)
        {
            var ps=NewSystem("Aura",spec.Sprite,spec.Additive,64);
            var main=ps.main;
            main.startLifetime=new ParticleSystem.MinMaxCurve(spec.Lifetime*.8f,spec.Lifetime*1.2f);
            main.startSize=new ParticleSystem.MinMaxCurve(spec.Size*.7f,spec.Size*1.2f);
            main.startSpeed=0f;
            main.startColor=new ParticleSystem.MinMaxGradient(Col(spec.ColourA),Col(spec.ColourB));
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            var em=ps.emission;em.rateOverTime=spec.Rate*Mathf.Max(0f,budget.AuraRateScale);
            var shape=ps.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=spec.Radius;
            var vel=ps.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.World;
            vel.x=new ParticleSystem.MinMaxCurve(-.05f,.05f);vel.y=new ParticleSystem.MinMaxCurve(spec.Rise*.7f,spec.Rise*1.3f);vel.z=new ParticleSystem.MinMaxCurve(-.05f,.05f);
            var col=ps.colorOverLifetime;col.enabled=true;
            var g=new Gradient();
            g.SetKeys(new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(Color.white,1f)},
                new[]{new GradientAlphaKey(0f,0f),new GradientAlphaKey(1f,.2f),new GradientAlphaKey(1f,.7f),new GradientAlphaKey(0f,1f)});
            col.color=g;
            if(spec.Sprite==DioramaVfxSprite.Petal || spec.Sprite==DioramaVfxSprite.Streak)
            {
                var rot=ps.rotationOverLifetime;rot.enabled=true;rot.z=new ParticleSystem.MinMaxCurve(-1.5f,1.5f);
            }
            ps.Play();
            return ps;
        }

        ParticleSystem BurstSystem(DioramaVfxSprite sprite,bool additive)
        {
            if(bursts.TryGetValue((sprite,additive),out var ps) && ps!=null)return ps;
            ps=NewSystem("Burst "+sprite,sprite,additive,256);
            var main=ps.main;main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=.15f;
            var em=ps.emission;em.enabled=false; // Emit() only
            var col=ps.colorOverLifetime;col.enabled=true;
            var g=new Gradient();
            g.SetKeys(new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(Color.white,1f)},
                new[]{new GradientAlphaKey(1f,0f),new GradientAlphaKey(1f,.5f),new GradientAlphaKey(0f,1f)});
            col.color=g;
            var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1f,AnimationCurve.EaseInOut(0f,1f,1f,.3f));
            ps.Play();
            bursts[(sprite,additive)]=ps;
            return ps;
        }

        ParticleSystem NewSystem(string name,DioramaVfxSprite sprite,bool additive,int max)
        {
            var go=new GameObject(name);go.transform.SetParent(transform,false);
            var ps=go.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.maxParticles=max;main.playOnAwake=false;main.loop=true;main.scalingMode=ParticleSystemScalingMode.Hierarchy;
            var shape=ps.shape;shape.enabled=false;
            var r=go.GetComponent<ParticleSystemRenderer>();
            r.renderMode=ParticleSystemRenderMode.Billboard;
            r.sharedMaterial=DioramaVfxEmitter.SharedMaterial(sprite,additive);
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
            return ps;
        }

        static Color Col(DragonFxPolicy.Rgba c)=>new Color(c.R,c.G,c.B,c.A);
    }
}
