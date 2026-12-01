using System.Collections.Generic;
using UnityEngine;

namespace Dravio
{
    /// <summary>
    /// Standalone diorama VFX. Each prefab in Assets/Dravio/Art/VFX carries only this component and a preset id;
    /// on Awake it builds its own ParticleSystem, sprite texture and material from <see cref="DioramaVfxPresets"/>,
    /// so the prefabs have no texture/material asset dependencies and can be dropped anywhere in the diorama.
    /// Presentation only: no collider, no shadow, no raycast target, no gameplay state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DioramaVfxEmitter : MonoBehaviour
    {
        [SerializeField] string presetId="cherry_petals";
        [Tooltip("Uniform scale applied to emitter shape, sizes and speeds.")]
        [SerializeField] float scale=1f;

        static readonly Dictionary<DioramaVfxSprite,Texture2D> textures=new Dictionary<DioramaVfxSprite,Texture2D>();
        static readonly Dictionary<(DioramaVfxSprite,bool,float),Material> materials=new Dictionary<(DioramaVfxSprite,bool,float),Material>();

        DioramaVfxPreset preset;
        ParticleSystem system;
        ParticleSystem.Particle[] buffer;
        float[] phases;

        public string PresetId=>presetId;
        public ParticleSystem System=>system;

        void Awake()
        {
            if(!DioramaVfxPresets.TryGet(presetId,out preset))
            {
                Debug.LogWarning($"Dravio VFX: unknown preset '{presetId}' on {name}; emitter off.");
                enabled=false;return;
            }
            system=GetComponent<ParticleSystem>();
            if(system==null)system=gameObject.AddComponent<ParticleSystem>();
            Configure();
            system.Play();
            DravioQualityRuntime.Changed+=OnQuality;
        }

        void OnDestroy(){DravioQualityRuntime.Changed-=OnQuality;}

        // Quality tier changed (Low 50% / Medium 75% / High 100% particles): rebuild at the new density.
        void OnQuality(DravioQualityTier _){if(system!=null && preset!=null){Configure();system.Play();}}

        void Configure()
        {
            system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            float k=Mathf.Max(.05f,scale);
            var p=preset;

            var main=system.main;
            main.loop=true;main.playOnAwake=true;main.prewarm=p.Motion!=DioramaVfxMotion.Figure8;
            main.duration=5f;
            float density=DravioQualityRuntime.Density;
            int cap=DravioQualityTiers.Keep(p.MaxParticles,density);
            main.maxParticles=cap;
            main.startLifetime=new ParticleSystem.MinMaxCurve(p.LifeMin,p.LifeMax);
            main.startSize=new ParticleSystem.MinMaxCurve(p.SizeMin*k,p.SizeMax*k);
            main.startSpeed=new ParticleSystem.MinMaxCurve(p.SpeedMin*k,p.SpeedMax*k);
            main.gravityModifier=p.Gravity;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.scalingMode=ParticleSystemScalingMode.Hierarchy;
            main.startRotation=new ParticleSystem.MinMaxCurve(0f,Mathf.PI*2f);
            main.startColor=new ParticleSystem.MinMaxGradient(Col(p.ColourA,1f),Col(p.ColourB,1f));

            var emission=system.emission;
            emission.enabled=true;
            emission.rateOverTime=p.Rate*density;
            if(p.Motion==DioramaVfxMotion.Figure8)
            {
                emission.rateOverTime=0f;
                emission.SetBursts(new[]{new ParticleSystem.Burst(0f,(short)cap)});
                main.loop=false;main.startRotation=0f;
            }

            var shape=system.shape;
            shape.enabled=true;
            switch(p.Shape)
            {
                case DioramaVfxShape.Circle:
                    shape.shapeType=ParticleSystemShapeType.Circle;shape.radius=p.ShapeX*k;shape.radiusThickness=1f;
                    shape.rotation=new Vector3(90f,0f,0f);break; // lie flat on the ground plane
                case DioramaVfxShape.Sphere:
                    shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=p.ShapeX*.5f*k;break;
                case DioramaVfxShape.Cone:
                    shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=18f;shape.radius=p.ShapeX*.5f*k;break;
                default:
                    shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(p.ShapeX,p.ShapeY,p.ShapeZ)*k;break;
            }

            var colour=system.colorOverLifetime;
            colour.enabled=true;
            var g=new Gradient();
            g.SetKeys(new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(Color.white,1f)},
                new[]{new GradientAlphaKey(0f,0f),new GradientAlphaKey(p.AlphaPeak,.18f),new GradientAlphaKey(p.AlphaPeak,.7f),new GradientAlphaKey(0f,1f)});
            colour.color=g;

            var noise=system.noise;
            noise.enabled=p.Noise>0f;
            if(noise.enabled){noise.strength=p.Noise*k;noise.frequency=.35f;noise.scrollSpeed=.2f;noise.quality=ParticleSystemNoiseQuality.Low;}

            var velocity=system.velocityOverLifetime;
            var size=system.sizeOverLifetime;
            var rotation=system.rotationOverLifetime;
            velocity.enabled=false;size.enabled=false;rotation.enabled=false;
            var renderer=GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Billboard;
            renderer.alignment=ParticleSystemRenderSpace.View;

            switch(p.Motion)
            {
                case DioramaVfxMotion.Fall: // petals: slow descent, diagonal drift with the wind, tumbling
                    if(p.Shape==DioramaVfxShape.Box)
                    {
                        // Box emits along local +Z; rotate it to face down and swap Y/Z so the canopy stays wide and thin.
                        shape.rotation=new Vector3(90f,0f,0f);
                        shape.scale=new Vector3(p.ShapeX,p.ShapeZ,p.ShapeY)*k;
                    }
                    // Gravity (spec 0.08) does most of the falling; the wind pushes them diagonally.
                    velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
                    velocity.x=new ParticleSystem.MinMaxCurve(.3f*k,.7f*k);velocity.y=new ParticleSystem.MinMaxCurve(-.2f*k,-.05f*k);velocity.z=new ParticleSystem.MinMaxCurve(-.25f*k,.1f*k);
                    rotation.enabled=true;rotation.z=new ParticleSystem.MinMaxCurve(-1.6f,1.6f);
                    break;
                case DioramaVfxMotion.Rise: // motes drift up and twinkle
                    velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
                    velocity.x=new ParticleSystem.MinMaxCurve(-.05f*k,.05f*k);velocity.y=new ParticleSystem.MinMaxCurve(.08f*k,.25f*k);velocity.z=new ParticleSystem.MinMaxCurve(-.05f*k,.05f*k);
                    size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1f,new AnimationCurve(new Keyframe(0f,.3f),new Keyframe(.5f,1f),new Keyframe(1f,.2f)));
                    break;
                case DioramaVfxMotion.Swirl: // stars orbit the portal axis and drift inward
                    velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.Local;
                    velocity.orbitalX=new ParticleSystem.MinMaxCurve(0f,0f);
                    velocity.orbitalZ=new ParticleSystem.MinMaxCurve(0f,0f);
                    velocity.orbitalY=new ParticleSystem.MinMaxCurve(.9f,1.4f);
                    velocity.radial=new ParticleSystem.MinMaxCurve(-.35f*k,-.15f*k);
                    // x/y/z must share one curve mode (TwoConstants), or Unity logs a mode-mismatch warning.
                    velocity.x=new ParticleSystem.MinMaxCurve(0f,0f);velocity.z=new ParticleSystem.MinMaxCurve(0f,0f);
                    velocity.y=new ParticleSystem.MinMaxCurve(-.1f*k,.25f*k);
                    size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1f,new AnimationCurve(new Keyframe(0f,.4f),new Keyframe(.4f,1f),new Keyframe(1f,0f)));
                    main.simulationSpace=ParticleSystemSimulationSpace.Local;
                    break;
                case DioramaVfxMotion.Ripple: // flat rings that expand and fade on the water
                    renderer.renderMode=ParticleSystemRenderMode.HorizontalBillboard;
                    main.startSpeed=0f;main.startRotation=0f;
                    size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1f,new AnimationCurve(new Keyframe(0f,.15f),new Keyframe(1f,2.4f)));
                    break;
                case DioramaVfxMotion.Ribbon: // long soft streaks that follow the WindPath spline (positions set in LateUpdate)
                    renderer.renderMode=ParticleSystemRenderMode.Stretch;
                    renderer.velocityScale=.9f;renderer.lengthScale=3f;
                    main.startRotation=0f;main.startSpeed=0f;main.prewarm=false;
                    main.simulationSpace=ParticleSystemSimulationSpace.World;
                    buffer=new ParticleSystem.Particle[cap];
                    break;
                case DioramaVfxMotion.Spray: // foam bursts up and out at the waterfall foot
                    shape.rotation=new Vector3(-70f,0f,0f);
                    size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1f,new AnimationCurve(new Keyframe(0f,.5f),new Keyframe(1f,1.6f)));
                    break;
                case DioramaVfxMotion.Figure8:
                    main.gravityModifier=0f;main.startSpeed=0f;
                    main.simulationSpace=ParticleSystemSimulationSpace.Local;
                    main.startSize3D=true;
                    main.startSizeX=main.startSizeY=main.startSizeZ=new ParticleSystem.MinMaxCurve(p.SizeMin*k,p.SizeMax*k);
                    colour.enabled=false;
                    buffer=new ParticleSystem.Particle[cap];
                    phases=new float[cap];
                    for(int i=0;i<phases.Length;i++)phases[i]=i*Mathf.PI*2f/phases.Length;
                    break;
            }

            renderer.sharedMaterial=MaterialFor(p.Sprite,p.Additive,p.Intensity);
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.sortingFudge=p.Motion==DioramaVfxMotion.Ripple?10f:0f;
            if(p.MistParticles>0)ConfigureMist(k);
        }

        /// <summary>Soft alpha-blended mist that swirls with the stars (Astral vortex). Child object "Mist".</summary>
        void ConfigureMist(float k)
        {
            var p=preset;
            var child=transform.Find("Mist");
            if(child==null){child=new GameObject("Mist").transform;child.SetParent(transform,false);}
            var mist=child.GetComponent<ParticleSystem>();
            if(mist==null)mist=child.gameObject.AddComponent<ParticleSystem>();
            mist.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=mist.main;
            main.loop=true;main.prewarm=true;main.duration=5f;main.maxParticles=DravioQualityTiers.Keep(p.MistParticles,DravioQualityRuntime.Density);
            main.startLifetime=new ParticleSystem.MinMaxCurve(5f,7f);
            main.startSize=new ParticleSystem.MinMaxCurve(p.MistSizeMin*k,p.MistSizeMax*k);
            main.startSpeed=0f;main.gravityModifier=0f;
            main.simulationSpace=ParticleSystemSimulationSpace.Local;
            main.startRotation=new ParticleSystem.MinMaxCurve(0f,Mathf.PI*2f);
            main.startColor=new ParticleSystem.MinMaxGradient(Col(p.ColourA,1f),Col(p.ColourB,1f));
            var emission=mist.emission;emission.rateOverTime=main.maxParticles/6f;
            var shape=mist.shape;
            shape.shapeType=ParticleSystemShapeType.Circle;shape.radius=p.ShapeX*.8f*k;shape.radiusThickness=1f;shape.rotation=new Vector3(90f,0f,0f);
            var velocity=mist.velocityOverLifetime;
            velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.Local;
            velocity.orbitalX=new ParticleSystem.MinMaxCurve(0f,0f);
            velocity.orbitalZ=new ParticleSystem.MinMaxCurve(0f,0f);
            velocity.orbitalY=new ParticleSystem.MinMaxCurve(.35f,.6f);
            velocity.x=new ParticleSystem.MinMaxCurve(0f,0f);velocity.y=new ParticleSystem.MinMaxCurve(-.05f,.05f);velocity.z=new ParticleSystem.MinMaxCurve(0f,0f);
            var rotation=mist.rotationOverLifetime;rotation.enabled=true;rotation.z=new ParticleSystem.MinMaxCurve(-.3f,.3f);
            var colour=mist.colorOverLifetime;colour.enabled=true;
            var g=new Gradient();
            g.SetKeys(new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(Color.white,1f)},
                new[]{new GradientAlphaKey(0f,0f),new GradientAlphaKey(p.MistAlpha,.3f),new GradientAlphaKey(p.MistAlpha,.7f),new GradientAlphaKey(0f,1f)});
            colour.color=g;
            var renderer=child.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=MaterialFor(DioramaVfxSprite.Soft,false,1f);
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.sortingFudge=-5f; // behind the stars
            mist.Play();
        }

        void LateUpdate()
        {
            if(preset==null || system==null)return;
            if(preset.Motion==DioramaVfxMotion.Ribbon){FollowWindPath();return;}
            if(preset.Motion!=DioramaVfxMotion.Figure8)return;
            int n=system.GetParticles(buffer);
            float k=Mathf.Max(.05f,scale);
            double t=Time.timeAsDouble;
            for(int i=0;i<n;i++)
            {
                // Each butterfly loops the same 8 at its own phase, with a slight per-index size so they read apart.
                var pt=DioramaVfxPresets.Figure8(t*.45+phases[i],preset.ShapeX*k,preset.ShapeZ*k,preset.ShapeY*k);
                var pos=new Vector3(pt.X,pt.Y+.25f*k*Mathf.Sin((float)(t*1.3)+i),pt.Z);
                var ahead=DioramaVfxPresets.Figure8(t*.45+phases[i]+.05,preset.ShapeX*k,preset.ShapeZ*k,preset.ShapeY*k);
                float heading=Mathf.Atan2(ahead.X-pt.X,ahead.Z-pt.Z)*Mathf.Rad2Deg;
                float baseSize=Mathf.Lerp(preset.SizeMin,preset.SizeMax,(i%3)/2f)*k;
                buffer[i].position=pos;
                buffer[i].velocity=Vector3.zero;
                buffer[i].remainingLifetime=buffer[i].startLifetime;
                buffer[i].startSize3D=new Vector3(baseSize*DioramaVfxPresets.Flap(t,i),baseSize,baseSize);
                buffer[i].rotation=-heading;
                buffer[i].startColor=Color.Lerp(Col(preset.ColourA,1f),Col(preset.ColourB,1f),(i%2)*.6f);
            }
            system.SetParticles(buffer,n);
        }

        /// <summary>Each streak covers a quarter of the wind spline over its life, offset sideways by its seed.</summary>
        void FollowWindPath()
        {
            int n=system.GetParticles(buffer);
            float k=Mathf.Max(.05f,scale);
            const float span=.25f;
            var path=DioramaVfxPresets.WindPath;
            for(int i=0;i<n;i++)
            {
                uint seed=buffer[i].randomSeed;
                float r0=(seed%1009)/1009f,r1=(seed/1009%1013)/1013f,r2=(seed/1022117%997)/997f;
                float life=Mathf.Max(.01f,buffer[i].startLifetime);
                float age=1f-buffer[i].remainingLifetime/life;
                float s=r0*(1f-span)+age*span;
                var a=DioramaVfxPresets.Spline(path,s);
                var b=DioramaVfxPresets.Spline(path,s+.01f);
                var off=new Vector3((r1-.5f)*preset.ShapeX,(r2-.5f)*preset.ShapeY,(r1*r2-.25f)*preset.ShapeZ)*k;
                buffer[i].position=new Vector3(a.X,a.Y,a.Z)+off;
                buffer[i].velocity=new Vector3(b.X-a.X,b.Y-a.Y,b.Z-a.Z)*(span/.01f/life);
            }
            system.SetParticles(buffer,n);
        }

        static Color Col(DravioPalette.Rgb c,float a)=>new Color(c.R/255f,c.G/255f,c.B/255f,a);

        /// <summary>Shared particle material for other effects (dragon auras and bursts) so they batch with the world VFX.</summary>
        public static Material SharedMaterial(DioramaVfxSprite sprite,bool additive,float intensity=1f)=>MaterialFor(sprite,additive,intensity);

        static Material MaterialFor(DioramaVfxSprite sprite,bool additive,float intensity)
        {
            var key=(sprite,additive,intensity);
            if(materials.TryGetValue(key,out var m) && m!=null)return m;
            var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if(shader!=null)
            {
                m=new Material(shader){name=$"DioramaVfx_{sprite}{(additive?"_Add":"")}"};
                m.SetFloat("_Surface",1f);              // transparent
                m.SetFloat("_Blend",additive?2f:0f);    // additive : alpha
                m.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend",(float)(additive?UnityEngine.Rendering.BlendMode.One:UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
                m.SetFloat("_ZWrite",0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                if(additive)m.EnableKeyword("_ALPHABLEND_ON");
                m.SetTexture("_BaseMap",TextureFor(sprite));
                m.SetColor("_BaseColor",Color.white*intensity); // > 1 is HDR (Bloom), e.g. the butterfly at 2.0
            }
            else
            {
                // Fallback (shader stripped or not URP): alpha blending only.
                shader=Shader.Find("Sprites/Default");
                if(shader==null){Debug.LogWarning("Dravio VFX: no particle shader available.");return null;}
                m=new Material(shader){name=$"DioramaVfx_{sprite}_Fallback",mainTexture=TextureFor(sprite)};
            }
            m.renderQueue=3000;
            materials[key]=m;
            return m;
        }

        /// <summary>64x64 procedural sprite (white, alpha-shaped) so prefabs ship without texture assets.</summary>
        static Texture2D TextureFor(DioramaVfxSprite sprite)
        {
            if(textures.TryGetValue(sprite,out var t) && t!=null)return t;
            const int N=64;
            t=new Texture2D(N,N,TextureFormat.RGBA32,false){name="DioramaVfx_"+sprite,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var px=new Color32[N*N];
            for(int y=0;y<N;y++)
            for(int x=0;x<N;x++)
            {
                float u=(x+.5f)/N*2f-1f,v=(y+.5f)/N*2f-1f,r=Mathf.Sqrt(u*u+v*v),a;
                switch(sprite)
                {
                    case DioramaVfxSprite.Petal:
                    {
                        // teardrop petal with a notch at the tip
                        float w=.55f*(1f-v*v)*(v<.75f?1f:Mathf.Clamp01(1f-Mathf.Abs(u)*6f+.2f));
                        a=Mathf.Clamp01((w-Mathf.Abs(u))*14f)*Mathf.Clamp01((1f-Mathf.Abs(v))*10f);break;
                    }
                    case DioramaVfxSprite.Sparkle:
                    {
                        float star=Mathf.Max(0f,1f-Mathf.Abs(u)*8f)*Mathf.Max(0f,1f-Mathf.Abs(v))+Mathf.Max(0f,1f-Mathf.Abs(v)*8f)*Mathf.Max(0f,1f-Mathf.Abs(u));
                        a=Mathf.Clamp01(star+Mathf.Pow(Mathf.Max(0f,1f-r),3f));break;
                    }
                    case DioramaVfxSprite.Ring:
                        a=Mathf.Clamp01(1f-Mathf.Abs(r-.84f)*18f)*(r<1f?1f:0f);break; // very thin ring (spec 8.1 #6)
                    case DioramaVfxSprite.Butterfly:
                    {
                        // two pairs of rounded wings around a thin body
                        float au=Mathf.Abs(u);
                        float upper=1f-((au-.45f)*(au-.45f)/.16f+(v-.22f)*(v-.22f)/.22f);
                        float lower=1f-((au-.33f)*(au-.33f)/.08f+(v+.35f)*(v+.35f)/.09f);
                        float body=au<.06f && Mathf.Abs(v)<.55f?1f:0f;
                        a=Mathf.Clamp01(Mathf.Max(Mathf.Max(upper,lower)*6f,body));break;
                    }
                    case DioramaVfxSprite.Streak:
                        a=Mathf.Pow(Mathf.Max(0f,1f-Mathf.Abs(v)),4f)*Mathf.Pow(Mathf.Max(0f,1f-Mathf.Abs(u)),1.5f);break;
                    default:
                        a=Mathf.Pow(Mathf.Max(0f,1f-r),2f);break;
                }
                px[y*N+x]=new Color32(255,255,255,(byte)(Mathf.Clamp01(a)*255f));
            }
            t.SetPixels32(px);t.Apply(false,true);
            textures[sprite]=t;
            return t;
        }
    }
}
